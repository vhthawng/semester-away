<#
.SYNOPSIS
    Converts clean 2D cel-shaded sprites, 3x4 walk sheets, or seamless tiles into the project's
    32-bit Hi-Bit Pixel Art standard (unified warm color grading, hard alpha, K-means palette
    quantization, and selective tinted 1px dark outline).

.PARAMETER InputPath
    Path to the source transparent PNG (or flat-white background PNG/JPG for automatic exterior cleanup).

.PARAMETER OutputPath
    Destination PNG path (for Mode=Sprite or Mode=Tile) or destination folder (for Mode=Sheet3x4).

.PARAMETER Mode
    Sprite | Tile | Sheet3x4

.PARAMETER Preset
    Building | Character | Tree | Bush | Prop | TileGrass | TilePaver | Custom
#>
param(
    [Parameter(Mandatory = $true)][string]$InputPath,
    [Parameter(Mandatory = $true)][string]$OutputPath,
    [ValidateSet("Sprite", "Tile", "Sheet3x4")][string]$Mode = "Sprite",
    [ValidateSet("Building", "Character", "Tree", "Bush", "Prop", "TileGrass", "TilePaver", "Custom")][string]$Preset = "Custom",
    [int]$TargetHeight = 0,
    [int]$TileSize = 48,
    [int]$Palette = 0,
    [float]$Saturation = -1.0,
    [float]$Warm = -1.0,
    [switch]$NoOutline,
    [switch]$CleanWhiteBg,
    [string]$PreviewOut = "",
    [int]$PreviewZoom = 3
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

# Resolve preset defaults
$defaults = @{
    Building  = @{ H = 230; P = 48; S = 1.15; W = 1.0; Outline = $true  }
    Character = @{ H = 72;  P = 32; S = 1.14; W = 0.7; Outline = $true  }
    Tree      = @{ H = 108; P = 28; S = 1.16; W = 1.0; Outline = $true  }
    Bush      = @{ H = 30;  P = 20; S = 1.16; W = 1.0; Outline = $true  }
    Prop      = @{ H = 40;  P = 22; S = 1.12; W = 1.0; Outline = $true  }
    TileGrass = @{ H = 48;  P = 18; S = 1.18; W = 1.0; Outline = $false }
    TilePaver = @{ H = 48;  P = 20; S = 1.12; W = 1.2; Outline = $false }
    Custom    = @{ H = 72;  P = 32; S = 1.14; W = 0.8; Outline = $true  }
}

$cfg = $defaults[$Preset]
if ($TargetHeight -le 0) { $TargetHeight = $cfg.H }
if ($Palette -le 0)      { $Palette = $cfg.P }
if ($Saturation -lt 0)   { $Saturation = [float]$cfg.S }
if ($Warm -lt 0)         { $Warm = [float]$cfg.W }
$addOutline = if ($NoOutline.IsPresent -or $Mode -eq "Tile") { $false } else { [bool]$cfg.Outline }

if (-not ("HiBit32AssetPipeline" -as [type])) {
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class HiBit32AssetPipeline {
    public static Bitmap LoadSource(string path, bool cleanWhiteBg) {
        using (var raw = new Bitmap(path)) {
            int w = raw.Width, h = raw.Height;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(raw, 0, 0, w, h);
            if (!cleanWhiteBg) return bmp;

            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[w * h * 4];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            bool[] visited = new bool[w * h];
            var q = new Queue<int>();
            Func<int, bool> isWhite = (idx) => {
                int p = idx * 4;
                int b = buf[p], gVal = buf[p + 1], r = buf[p + 2];
                int minC = Math.Min(r, Math.Min(gVal, b));
                int maxC = Math.Max(r, Math.Max(gVal, b));
                return minC >= 232 && (maxC - minC) <= 20;
            };
            for (int x = 0; x < w; x++) {
                if (isWhite(x)) { visited[x] = true; q.Enqueue(x); }
                int bot = (h - 1) * w + x;
                if (!visited[bot] && isWhite(bot)) { visited[bot] = true; q.Enqueue(bot); }
            }
            for (int y = 0; y < h; y++) {
                int l = y * w, r = y * w + w - 1;
                if (!visited[l] && isWhite(l)) { visited[l] = true; q.Enqueue(l); }
                if (!visited[r] && isWhite(r)) { visited[r] = true; q.Enqueue(r); }
            }
            int[] dx = { -1, 1, 0, 0 }, dy = { 0, 0, -1, 1 };
            while (q.Count > 0) {
                int cur = q.Dequeue();
                buf[cur * 4 + 3] = 0;
                int cx = cur % w, cy = cur / w;
                for (int k = 0; k < 4; k++) {
                    int nx = cx + dx[k], ny = cy + dy[k];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    int ni = ny * w + nx;
                    if (!visited[ni] && isWhite(ni)) { visited[ni] = true; q.Enqueue(ni); }
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            return bmp;
        }
    }

    static Rectangle GetOpaqueBounds(Bitmap bmp) {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[w * h * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        bmp.UnlockBits(data);
        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (buf[(y * w + x) * 4 + 3] >= 120) {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
        return maxX < minX ? new Rectangle(0, 0, w, h) : new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    static Color[] BuildPalette(byte[] buf, int w, int h, int k) {
        var samples = new List<float[]>();
        for (int i = 0; i < w * h; i++) {
            int p = i * 4;
            if (buf[p + 3] < 180) continue;
            samples.Add(new float[] { buf[p + 2], buf[p + 1], buf[p] });
        }
        if (samples.Count == 0) return new[] { Color.Black };
        k = Math.Min(k, samples.Count);
        var centroids = new float[k][];
        samples.Sort((a, b) => (a[0] * 0.299f + a[1] * 0.587f + a[2] * 0.114f).CompareTo(b[0] * 0.299f + b[1] * 0.587f + b[2] * 0.114f));
        for (int c = 0; c < k; c++) {
            int idx = (int)((long)c * (samples.Count - 1) / Math.Max(1, k - 1));
            centroids[c] = new float[] { samples[idx][0], samples[idx][1], samples[idx][2] };
        }
        for (int iter = 0; iter < 12; iter++) {
            var sumR = new double[k]; var sumG = new double[k]; var sumB = new double[k];
            var cnt = new int[k];
            foreach (var s in samples) {
                int best = 0; float bestD = float.MaxValue;
                for (int c = 0; c < k; c++) {
                    float dr = s[0] - centroids[c][0], dg = s[1] - centroids[c][1], db = s[2] - centroids[c][2];
                    float d = dr * dr + dg * dg + db * db;
                    if (d < bestD) { bestD = d; best = c; }
                }
                sumR[best] += s[0]; sumG[best] += s[1]; sumB[best] += s[2]; cnt[best]++;
            }
            for (int c = 0; c < k; c++) {
                if (cnt[c] > 0) {
                    centroids[c][0] = (float)(sumR[c] / cnt[c]);
                    centroids[c][1] = (float)(sumG[c] / cnt[c]);
                    centroids[c][2] = (float)(sumB[c] / cnt[c]);
                }
            }
        }
        var pal = new Color[k];
        for (int c = 0; c < k; c++)
            pal[c] = Color.FromArgb(255,
                Math.Max(0, Math.Min(255, (int)Math.Round(centroids[c][0]))),
                Math.Max(0, Math.Min(255, (int)Math.Round(centroids[c][1]))),
                Math.Max(0, Math.Min(255, (int)Math.Round(centroids[c][2]))));
        return pal;
    }

    static void ApplyHiBitProcessing(Bitmap bmp, int paletteColors, float satBoost, float warmShift, bool addOutline, bool opaqueAll) {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[w * h * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);

        for (int i = 0; i < w * h; i++) {
            int p = i * 4;
            if (opaqueAll) {
                buf[p + 3] = 255;
            } else if (buf[p + 3] < 135) {
                buf[p] = buf[p + 1] = buf[p + 2] = buf[p + 3] = 0;
            } else {
                buf[p + 3] = 255;
            }
        }

        // Unified warm golden-sunlit grading
        for (int i = 0; i < w * h; i++) {
            int p = i * 4;
            if (buf[p + 3] == 0) continue;
            float r = buf[p + 2] / 255f, g = buf[p + 1] / 255f, b = buf[p] / 255f;
            float avg = (r + g + b) / 3f;
            r = avg + (r - avg) * satBoost;
            g = avg + (g - avg) * satBoost;
            b = avg + (b - avg) * satBoost;
            r = r * (1f + 0.055f * warmShift) + 0.015f * warmShift;
            g = g * (1f + 0.025f * warmShift) + 0.008f * warmShift;
            b = b * (1f - 0.055f * warmShift);
            buf[p + 2] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, r)) * 255f);
            buf[p + 1] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, g)) * 255f);
            buf[p + 0] = (byte)Math.Round(Math.Max(0f, Math.Min(1f, b)) * 255f);
        }

        var palette = BuildPalette(buf, w, h, paletteColors);
        for (int i = 0; i < w * h; i++) {
            int p = i * 4;
            if (buf[p + 3] == 0) continue;
            int r = buf[p + 2], g = buf[p + 1], b = buf[p];
            Color best = palette[0]; int bestD = int.MaxValue;
            for (int c = 0; c < palette.Length; c++) {
                int dr = r - palette[c].R, dg = g - palette[c].G, db = b - palette[c].B;
                int d = dr * dr + dg * dg + db * db;
                if (d < bestD) { bestD = d; best = palette[c]; }
            }
            buf[p + 2] = best.R; buf[p + 1] = best.G; buf[p] = best.B;
        }

        // Selective Tinted 1px Outline (no harsh #000000)
        if (addOutline && !opaqueAll) {
            byte[] orig = (byte[])buf.Clone();
            int[] dx = { -1, 1, 0, 0 }, dy = { 0, 0, -1, 1 };
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    int idx = (y * w + x) * 4;
                    if (orig[idx + 3] > 0) continue;
                    int sumR = 0, sumG = 0, sumB = 0, cnt = 0;
                    for (int k = 0; k < 4; k++) {
                        int nx = x + dx[k], ny = y + dy[k];
                        if (nx >= 0 && nx < w && ny >= 0 && ny < h) {
                            int np = (ny * w + nx) * 4;
                            if (orig[np + 3] > 0) {
                                sumR += orig[np + 2]; sumG += orig[np + 1]; sumB += orig[np]; cnt++;
                            }
                        }
                    }
                    if (cnt > 0) {
                        int ar = sumR / cnt, ag = sumG / cnt, ab = sumB / cnt;
                        buf[idx + 2] = (byte)Math.Max(28, Math.Min(86, (int)Math.Round(ar * 0.36)));
                        buf[idx + 1] = (byte)Math.Max(26, Math.Min(82, (int)Math.Round(ag * 0.35)));
                        buf[idx + 0] = (byte)Math.Max(24, Math.Min(84, (int)Math.Round(ab * 0.36)));
                        buf[idx + 3] = 255;
                    }
                }
            }
        }

        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
    }

    public static Bitmap ConvertSingleSprite(Bitmap src, int targetHeight, int paletteColors, float satBoost, float warmShift, bool addOutline) {
        var b = GetOpaqueBounds(src);
        int targetWidth = Math.Max(1, (int)Math.Round(b.Width * ((float)targetHeight / Math.Max(1, b.Height))));
        int pad = addOutline ? 2 : 0;
        var dst = new Bitmap(targetWidth + pad * 2, targetHeight + pad * 2, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst)) {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(src, new Rectangle(pad, pad, targetWidth, targetHeight), b, GraphicsUnit.Pixel);
        }
        ApplyHiBitProcessing(dst, paletteColors, satBoost, warmShift, addOutline, false);
        return dst;
    }

    public static Bitmap ConvertTile(Bitmap src, int size, int paletteColors, float satBoost, float warmShift) {
        var dst = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst)) {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, size, size));
        }
        ApplyHiBitProcessing(dst, paletteColors, satBoost, warmShift, false, true);
        return dst;
    }

    public static Bitmap ConvertSheet3x4(Bitmap sheet, string outDir, int targetHeight, int paletteColors, float satBoost, float warmShift, bool addOutline) {
        string[] dirs = { "down", "up", "side" };
        int cw = sheet.Width / 4, ch = sheet.Height / 3;
        int frameSize = Math.Max(80, targetHeight + 8);
        Directory.CreateDirectory(outDir);
        var preview = new Bitmap(frameSize * 4, frameSize * 3, PixelFormat.Format32bppArgb);
        using (var pg = Graphics.FromImage(preview)) {
            pg.Clear(Color.Transparent);
            pg.InterpolationMode = InterpolationMode.NearestNeighbor;
            for (int d = 0; d < 3; d++) {
                for (int i = 0; i < 4; i++) {
                    using (var cell = new Bitmap(cw, ch, PixelFormat.Format32bppArgb)) {
                        using (var cg = Graphics.FromImage(cell))
                            cg.DrawImage(sheet, new Rectangle(0, 0, cw, ch), new Rectangle(i * cw, d * ch, cw, ch), GraphicsUnit.Pixel);
                        using (var converted = ConvertSingleSprite(cell, targetHeight, paletteColors, satBoost, warmShift, addOutline))
                        using (var frame = new Bitmap(frameSize, frameSize, PixelFormat.Format32bppArgb)) {
                            using (var fg = Graphics.FromImage(frame)) {
                                fg.Clear(Color.Transparent);
                                fg.InterpolationMode = InterpolationMode.NearestNeighbor;
                                int fx = (frameSize - converted.Width) / 2;
                                int fy = frameSize - 4 - converted.Height;
                                fg.DrawImage(converted, fx, fy);
                            }
                            frame.Save(Path.Combine(outDir, string.Format("{0}-{1}.png", dirs[d], i)), ImageFormat.Png);
                            pg.DrawImage(frame, i * frameSize, d * frameSize);
                        }
                    }
                }
            }
        }
        return preview;
    }

    public static void SaveZoomedPreview(Bitmap nativeBmp, int zoom, string label, string outPath) {
        int sw = nativeBmp.Width * zoom, sh = nativeBmp.Height * zoom;
        int pad = 20, hdr = 38;
        int w = Math.Max(360, sw + pad * 2), h = sh + pad * 2 + hdr;
        using (var card = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(card)) {
                int sq = 16;
                var c1 = Color.FromArgb(255, 232, 228, 218);
                var c2 = Color.FromArgb(255, 218, 214, 204);
                for (int y = hdr; y < h; y += sq)
                    for (int x = 0; x < w; x += sq)
                        using (var br = new SolidBrush(((x / sq + y / sq) % 2 == 0) ? c1 : c2))
                            g.FillRectangle(br, x, y, sq, sq);
                using (var hb = new SolidBrush(Color.FromArgb(255, 38, 32, 26)))
                    g.FillRectangle(hb, 0, 0, w, hdr);
                using (var f = new Font("Segoe UI", 11, FontStyle.Bold))
                using (var br = new SolidBrush(Color.FromArgb(255, 248, 238, 210)))
                    g.DrawString(string.Format("{0} ({1}x{2} px, zoom {3}x)", label, nativeBmp.Width, nativeBmp.Height, zoom), f, br, 12, 9);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(nativeBmp, new Rectangle((w - sw) / 2, hdr + pad, sw, sh));
            }
            card.Save(outPath, ImageFormat.Png);
        }
    }
}
'@
}

$srcBmp = [HiBit32AssetPipeline]::LoadSource($InputPath, $CleanWhiteBg.IsPresent)
try {
    if ($Mode -eq "Sprite") {
        $parent = Split-Path -Parent $OutputPath
        if ($parent) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
        $res = [HiBit32AssetPipeline]::ConvertSingleSprite($srcBmp, $TargetHeight, $Palette, $Saturation, $Warm, $addOutline)
        $res.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
        if ($PreviewOut) {
            $pp = Split-Path -Parent $PreviewOut
            if ($pp) { New-Item -ItemType Directory -Path $pp -Force | Out-Null }
            [HiBit32AssetPipeline]::SaveZoomedPreview($res, $PreviewZoom, (Split-Path -Leaf $OutputPath), $PreviewOut)
        }
        Write-Output "HIBIT32_SPRITE_OK: $OutputPath ($($res.Width)x$($res.Height) px)"
        $res.Dispose()
    }
    elseif ($Mode -eq "Tile") {
        $parent = Split-Path -Parent $OutputPath
        if ($parent) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
        $res = [HiBit32AssetPipeline]::ConvertTile($srcBmp, $TileSize, $Palette, $Saturation, $Warm)
        $res.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
        if ($PreviewOut) {
            $pp = Split-Path -Parent $PreviewOut
            if ($pp) { New-Item -ItemType Directory -Path $pp -Force | Out-Null }
            [HiBit32AssetPipeline]::SaveZoomedPreview($res, $PreviewZoom, (Split-Path -Leaf $OutputPath), $PreviewOut)
        }
        Write-Output "HIBIT32_TILE_OK: $OutputPath ($($res.Width)x$($res.Height) px)"
        $res.Dispose()
    }
    elseif ($Mode -eq "Sheet3x4") {
        $res = [HiBit32AssetPipeline]::ConvertSheet3x4($srcBmp, $OutputPath, $TargetHeight, $Palette, $Saturation, $Warm, $addOutline)
        if ($PreviewOut) {
            $pp = Split-Path -Parent $PreviewOut
            if ($pp) { New-Item -ItemType Directory -Path $pp -Force | Out-Null }
            [HiBit32AssetPipeline]::SaveZoomedPreview($res, $PreviewZoom, (Split-Path -Leaf $OutputPath), $PreviewOut)
        }
        Write-Output "HIBIT32_SHEET3X4_OK: $OutputPath (12 frames, preview=$($res.Width)x$($res.Height) px)"
        $res.Dispose()
    }
}
finally {
    $srcBmp.Dispose()
}
