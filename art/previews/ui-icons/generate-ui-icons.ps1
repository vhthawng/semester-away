<#
.SYNOPSIS
    Tạo icon UI phẳng cho HUD và điện thoại (change refactor-hud-phone-jobs):
    icon-hamburger (từ ảnh người dùng cung cấp hamburger-source.png), icon-journal,
    app-messages, app-jobs, app-schedule, ui-circle (hình tròn trắng cho minimap/avatar). Xuất PNG 128×128 vào src/Assets/Game/UI/Common/Sprites/HudIcons/.

.NOTES
    Đây là icon giao diện phẳng (glyph UI), người dùng đã đồng ý cho tạo trực tiếp.
    Không áp dụng cách này cho asset thế giới/nhân vật: các asset đó phải đi từ ảnh nguồn
    minh họa theo Bước 1 của skill hibit-32bit-pixel-art.

    Chạy: powershell -ExecutionPolicy Bypass -File art/previews/ui-icons/generate-ui-icons.ps1
#>
param(
    [string]$OutDir = (Join-Path $PSScriptRoot "..\..\..\src\Assets\Game\UI\Common\Sprites\HudIcons")
)

Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

public static class UiIconPainter
{
    const int S = 512;   // supersampled canvas, downscaled to 128
    const int Out = 128;

    static GraphicsPath Round(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2f;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static Bitmap NewCanvas(out Graphics g)
    {
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);
        return bmp;
    }

    static void Save(Bitmap big, string path)
    {
        using (var small = new Bitmap(Out, Out, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.Clear(Color.Transparent);
            g.DrawImage(big, new Rectangle(0, 0, Out, Out));
            small.Save(path, ImageFormat.Png);
        }
    }

    static void AppBase(Graphics g, Color top, Color bottom)
    {
        using (var path = Round(16, 16, S - 32, S - 32, 112))
        using (var br = new LinearGradientBrush(new PointF(0, 16), new PointF(0, S - 16), top, bottom))
            g.FillPath(br, path);
    }

    public static void Messages(string path)
    {
        Graphics g; var bmp = NewCanvas(out g);
        AppBase(g, Color.FromArgb(255, 92, 196, 110), Color.FromArgb(255, 46, 150, 76));
        using (var white = new SolidBrush(Color.White))
        {
            g.FillEllipse(white, 104, 120, 304, 236);
            var tail = new PointF[] { new PointF(150, 300), new PointF(118, 396), new PointF(222, 336) };
            g.FillPolygon(white, tail);
        }
        g.Dispose(); Save(bmp, path); bmp.Dispose();
    }

    public static void Jobs(string path)
    {
        Graphics g; var bmp = NewCanvas(out g);
        AppBase(g, Color.FromArgb(255, 247, 184, 72), Color.FromArgb(255, 222, 128, 34));
        using (var white = new SolidBrush(Color.White))
        using (var clip = Round(132, 112, 248, 300, 28))
            g.FillPath(white, clip);
        using (var clamp = new SolidBrush(Color.FromArgb(255, 120, 72, 30)))
        using (var cp = Round(198, 92, 116, 48, 16))
            g.FillPath(clamp, cp);
        using (var check = new Pen(Color.FromArgb(255, 46, 150, 76), 18f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var line = new Pen(Color.FromArgb(255, 150, 120, 96), 16f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            for (int i = 0; i < 3; i++)
            {
                float y = 186 + i * 70;
                g.DrawLines(check, new PointF[] { new PointF(166, y), new PointF(182, y + 16), new PointF(208, y - 14) });
                g.DrawLine(line, 236, y, 344, y);
            }
        }
        g.Dispose(); Save(bmp, path); bmp.Dispose();
    }

    public static void Schedule(string path)
    {
        Graphics g; var bmp = NewCanvas(out g);
        AppBase(g, Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 236, 232, 226));
        using (var red = new SolidBrush(Color.FromArgb(255, 214, 70, 58)))
        using (var band = new GraphicsPath())
        {
            g.SetClip(Round(16, 16, S - 32, S - 32, 112));
            g.FillRectangle(red, 16, 16, S - 32, 132);
            g.ResetClip();
        }
        using (var ring = new SolidBrush(Color.FromArgb(255, 120, 40, 34)))
        {
            g.FillEllipse(ring, 150, 70, 36, 36);
            g.FillEllipse(ring, 326, 70, 36, 36);
        }
        using (var ink = new SolidBrush(Color.FromArgb(255, 60, 52, 48)))
        using (var font = new Font("Arial", 190f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("1", font, ink, new RectangleF(16, 150, S - 32, S - 190), fmt);
        }
        g.Dispose(); Save(bmp, path); bmp.Dispose();
    }

    public static void XanhSm(string path)
    {
        Graphics g; var bmp = NewCanvas(out g);
        AppBase(g, Color.FromArgb(255, 20, 214, 212), Color.FromArgb(255, 0, 146, 156));
        using (var white = new SolidBrush(Color.White))
        using (var cyanDark = new SolidBrush(Color.FromArgb(255, 0, 132, 144)))
        using (var pen = new Pen(Color.White, 22f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            // Clean minimalist electric scooter silhouette facing right
            // Rear & front wheels
            g.FillEllipse(white, 118, 294, 88, 88);
            g.FillEllipse(cyanDark, 140, 316, 44, 44);
            g.FillEllipse(white, 304, 294, 88, 88);
            g.FillEllipse(cyanDark, 326, 316, 44, 44);
            // Rear body + floor deck + front fairing
            using (var body = Round(128, 240, 146, 56, 26))
                g.FillPath(white, body);
            g.FillRectangle(white, 198, 286, 126, 28);
            g.DrawLines(pen, new PointF[] { new PointF(302, 294), new PointF(336, 174), new PointF(378, 174) });
            // Seat
            using (var seat = Round(142, 210, 108, 30, 14))
                g.FillPath(white, seat);
            // Electric lightning bolt badge above deck
            var bolt = new PointF[]
            {
                new PointF(266, 114), new PointF(224, 184), new PointF(258, 184),
                new PointF(240, 232), new PointF(296, 162), new PointF(262, 162)
            };
            g.FillPolygon(white, bolt);
        }
        g.Dispose(); Save(bmp, path); bmp.Dispose();
    }

    public static void Journal(string path)
    {
        Graphics g; var bmp = NewCanvas(out g);
        var outline = Color.FromArgb(255, 58, 34, 18);
        using (var pages = Round(148, 72, 270, 380, 30))
        using (var pageBr = new SolidBrush(Color.FromArgb(255, 250, 240, 214)))
        using (var pen = new Pen(outline, 14f))
        { g.FillPath(pageBr, pages); g.DrawPath(pen, pages); }
        using (var cover = Round(104, 56, 270, 396, 30))
        using (var coverBr = new LinearGradientBrush(new PointF(104, 0), new PointF(374, 0),
                   Color.FromArgb(255, 150, 92, 48), Color.FromArgb(255, 116, 68, 34)))
        using (var pen = new Pen(outline, 14f))
        { g.FillPath(coverBr, cover); g.DrawPath(pen, cover); }
        using (var spine = new SolidBrush(Color.FromArgb(255, 86, 48, 24)))
            g.FillRectangle(spine, 112, 64, 46, 380);
        using (var label = Round(196, 130, 136, 76, 14))
        using (var lb = new SolidBrush(Color.FromArgb(255, 250, 236, 196)))
            g.FillPath(lb, label);
        using (var ribbon = new SolidBrush(Color.FromArgb(255, 222, 66, 52)))
            g.FillPolygon(ribbon, new PointF[] { new PointF(300, 440), new PointF(336, 440), new PointF(336, 492), new PointF(318, 474), new PointF(300, 492) });
        g.Dispose(); Save(bmp, path); bmp.Dispose();
    }

    // Plain white disc: mask and tintable ring for the round minimap and the HUD avatar.
    public static void Circle(string path)
    {
        Graphics g; var bmp = NewCanvas(out g);
        using (var white = new SolidBrush(Color.White))
            g.FillEllipse(white, 4, 4, S - 8, S - 8);
        g.Dispose(); Save(bmp, path); bmp.Dispose();
    }

    // Black-on-white source -> ink colour with alpha from darkness, cropped and centred.
    public static void HamburgerFromSource(string src, string path)
    {
        using (var source = new Bitmap(src))
        {
            int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
            var alpha = new byte[source.Width, source.Height];
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                {
                    var c = source.GetPixel(x, y);
                    float lum = (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f;
                    float a = Math.Max(0f, Math.Min(1f, (0.92f - lum) / 0.8f)) * (c.A / 255f);
                    byte ab = (byte)Math.Round(a * 255f);
                    alpha[x, y] = ab;
                    if (ab > 24) { if (x < minX) minX = x; if (y < minY) minY = y; if (x > maxX) maxX = x; if (y > maxY) maxY = y; }
                }
            if (maxX < 0) throw new Exception("No dark pixels in hamburger source");
            int w = maxX - minX + 1, h = maxY - minY + 1;
            using (var crop = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        crop.SetPixel(x, y, Color.FromArgb(alpha[minX + x, minY + y], 43, 33, 28));
                Graphics g; var bmp = NewCanvas(out g);
                float scale = Math.Min((S - 96f) / w, (S - 96f) / h);
                float dw = w * scale, dh = h * scale;
                g.DrawImage(crop, new RectangleF((S - dw) / 2f, (S - dh) / 2f, dw, dh));
                g.Dispose(); Save(bmp, path); bmp.Dispose();
            }
        }
    }
}
"@

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path
$src = Join-Path $PSScriptRoot "hamburger-source.png"
if (-not (Test-Path $src)) { throw "Missing $src" }

[UiIconPainter]::HamburgerFromSource($src, (Join-Path $OutDir "icon-hamburger.png"))
[UiIconPainter]::Journal((Join-Path $OutDir "icon-journal.png"))
[UiIconPainter]::Messages((Join-Path $OutDir "app-messages.png"))
[UiIconPainter]::Jobs((Join-Path $OutDir "app-jobs.png"))
[UiIconPainter]::Schedule((Join-Path $OutDir "app-schedule.png"))
[UiIconPainter]::XanhSm((Join-Path $OutDir "app-xanhsm.png"))
[UiIconPainter]::Circle((Join-Path $OutDir "ui-circle.png"))
Write-Output "UI_ICONS_OK: $OutDir"
