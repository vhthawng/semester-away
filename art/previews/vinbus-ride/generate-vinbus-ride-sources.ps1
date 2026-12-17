<#
.SYNOPSIS
    Vẽ ảnh nguồn HD phẳng (cel-shaded, x4) cho cutscene VinBus 08 qua Làng Đại học
    và sprite trạm xe buýt nhìn từ phía sau. Kết quả lưu cạnh script này, sau đó chạy
    convert_to_hibit32.ps1 để xuất asset 32-bit Hi-Bit vào src/Assets.

.NOTES
    NGOẠI LỆ — KHÔNG DÙNG LÀM MẪU: script vẽ ảnh nguồn bằng hình khối tô phẳng nên asset
    lệch phong cách so với phần còn lại của game. Giữ tạm theo quyết định của người dùng;
    asset mới phải đi từ ảnh nguồn minh họa (xem README.md cùng thư mục và Bước 1 của skill
    hibit-32bit-pixel-art). Không sao chép cách vẽ bằng code này.

    Tọa độ trong từng hàm Draw* tính theo pixel native (đã nhân K = 4 khi vẽ).
#>
param([string]$OutDir = $PSScriptRoot)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class VinBusRideArt
{
    const int K = 4;
    static Bitmap B;
    static Graphics G;

    static Color C(string hex) { return ColorTranslator.FromHtml("#" + hex); }

    static void Begin(int w, int h)
    {
        B = new Bitmap(w * K, h * K, PixelFormat.Format32bppArgb);
        G = Graphics.FromImage(B);
        G.Clear(Color.Transparent);
        G.SmoothingMode = SmoothingMode.None;
        G.PixelOffsetMode = PixelOffsetMode.Half;
    }

    static void End(string path)
    {
        G.Dispose();
        B.Save(path, ImageFormat.Png);
        B.Dispose();
    }

    static void R(float x, float y, float w, float h, string c)
    {
        using (var br = new SolidBrush(C(c))) G.FillRectangle(br, x * K, y * K, w * K, h * K);
    }

    static void E(float x, float y, float w, float h, string c)
    {
        G.SmoothingMode = SmoothingMode.AntiAlias;
        using (var br = new SolidBrush(C(c))) G.FillEllipse(br, x * K, y * K, w * K, h * K);
        G.SmoothingMode = SmoothingMode.None;
    }

    static void RR(float x, float y, float w, float h, float r, string c, bool tl = true, bool tr = true, bool br = true, bool bl = true)
    {
        G.SmoothingMode = SmoothingMode.AntiAlias;
        float X = x * K, Y = y * K, W = w * K, H = h * K, D = r * 2 * K;
        using (var path = new GraphicsPath())
        {
            if (tl) path.AddArc(X, Y, D, D, 180, 90); else path.AddLine(X, Y, X, Y);
            if (tr) path.AddArc(X + W - D, Y, D, D, 270, 90); else path.AddLine(X + W, Y, X + W, Y);
            if (br) path.AddArc(X + W - D, Y + H - D, D, D, 0, 90); else path.AddLine(X + W, Y + H, X + W, Y + H);
            if (bl) path.AddArc(X, Y + H - D, D, D, 90, 90); else path.AddLine(X, Y + H, X, Y + H);
            path.CloseFigure();
            using (var b = new SolidBrush(C(c))) G.FillPath(b, path);
        }
        G.SmoothingMode = SmoothingMode.None;
    }

    static void Poly(string c, params float[] xy)
    {
        var pts = new PointF[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2] * K, xy[i * 2 + 1] * K);
        G.SmoothingMode = SmoothingMode.AntiAlias;
        using (var b = new SolidBrush(C(c))) G.FillPolygon(b, pts);
        G.SmoothingMode = SmoothingMode.None;
    }

    // Letter-like blocks to suggest a sign without legible text at pixel scale.
    static void SignBlocks(float x, float y, float w, float h, string c, int seed)
    {
        var rnd = new Random(seed);
        float cx = x;
        while (cx < x + w - 3)
        {
            int word = rnd.Next(2, 6);
            for (int i = 0; i < word && cx < x + w - 3; i++)
            {
                R(cx, y, 3, h, c);
                cx += 4;
            }
            cx += 3;
        }
    }

    static void Tree(float cx, float baseY, float size, string dark, string mid, string light)
    {
        R(cx - size * 0.07f, baseY - size * 0.45f, size * 0.14f, size * 0.45f, "6B4A2E");
        E(cx - size * 0.5f, baseY - size * 1.05f, size, size * 0.7f, dark);
        E(cx - size * 0.42f, baseY - size * 1.12f, size * 0.78f, size * 0.58f, mid);
        E(cx - size * 0.25f, baseY - size * 1.08f, size * 0.4f, size * 0.3f, light);
    }

    // 1. Nhà Văn hóa Sinh viên — mặt tiền trắng bo cong, lam dọc, băng biển xanh trên đỉnh.
    public static void DrawNvh(string path)
    {
        Begin(300, 150);
        RR(6, 24, 288, 116, 36, "F3F3EF");
        R(10, 24, 280, 4, "D3D7DA");
        for (float x = 16; x < 284; x += 6)
        {
            R(x, 34, 2, 80, "DADFE2");
            for (float y = 38; y < 112; y += 10) R(x + 3, y, 2, 5, "A8B5BE");
        }
        R(96, 12, 108, 16, "1F6FB2");
        R(96, 12, 108, 2, "3E8BCB");
        SignBlocks(101, 17, 98, 6, "F2F7FB", 11);
        R(16, 116, 268, 22, "3B5466");
        for (float x = 16; x < 284; x += 12) R(x, 116, 1.5f, 22, "7E95A5");
        R(166, 108, 86, 6, "B8BEC2");
        R(172, 114, 3, 24, "ECECE8");
        R(244, 114, 3, 24, "ECECE8");
        R(0, 138, 300, 12, "4E8C3A");
        for (float x = 4; x < 296; x += 18) E(x, 132, 20, 12, "5DA046");
        R(150, 132, 7, 6, "C8463C");
        R(258, 132, 7, 6, "C8463C");
        End(path);
    }

    // 2. ĐH KHXH&NV — tháp kem với dải kính xanh lá ở giữa, chân tường gạch đỏ, hai khối thấp xanh nhạt hai bên.
    public static void DrawNhanVan(string path)
    {
        Begin(280, 230);
        foreach (float bx in new float[] { 0, 188 })
        {
            R(bx, 152, 92, 72, "DCE8F1");
            R(bx, 146, 92, 6, "C98A6E");
            for (float y = 160; y < 216; y += 18) R(bx + 6, y, 80, 9, "4F86A8");
            R(bx == 0 ? bx : bx + 82, 152, 10, 72, "3E6F8F");
        }
        R(92, 18, 96, 206, "F0E3C6");
        R(92, 18, 5, 206, "FAF1DC");
        R(92, 14, 96, 6, "D8CBAE");
        R(94, 4, 10, 10, "C24A3A");
        R(176, 4, 10, 10, "C24A3A");
        R(122, 0, 1.5f, 14, "7A7A7A");
        SignBlocks(108, 6, 64, 6, "2B48B5", 23);
        for (float x = 98; x < 182; x += 14)
        {
            if (x > 126 && x < 150) continue;
            for (float y = 30; y < 166; y += 11) R(x, y, 8, 6, "4FA79D");
        }
        R(132, 28, 16, 196, "2F9A6C");
        for (float y = 30; y < 222; y += 8) R(132, y, 16, 1.5f, "5CC28F");
        R(92, 168, 96, 56, "B65A40");
        R(92, 168, 96, 3, "9C4A34");
        for (float x = 98; x < 182; x += 14)
        {
            if (x > 126 && x < 150) continue;
            for (float y = 176; y < 214; y += 14) R(x, y, 8, 8, "3F7F86");
        }
        R(128, 204, 24, 20, "2F9A6C");
        R(0, 222, 280, 8, "4E8C3A");
        for (float x = 0; x < 276; x += 16) E(x, 217, 18, 10, "5DA046");
        End(path);
    }

    // 3. ĐH Bách khoa — tháp xanh dương ở giữa, hai cánh trắng sọc xanh bo tròn, bậc thềm đỏ.
    public static void DrawBachKhoa(string path)
    {
        Begin(320, 210);
        RR(0, 58, 136, 142, 28, "F1F4F8", true, false, false, true);
        RR(184, 58, 136, 142, 28, "F1F4F8", false, true, true, false);
        for (float y = 70; y < 196; y += 14)
        {
            R(6, y, 128, 7, "3F78C6");
            R(186, y, 128, 7, "3F78C6");
        }
        R(10, 48, 112, 9, "2D6FD1");
        SignBlocks(14, 50, 104, 5, "FFFFFF", 37);
        R(198, 48, 112, 9, "2D6FD1");
        SignBlocks(202, 50, 104, 5, "FFFFFF", 41);
        R(110, 12, 100, 188, "2D6FD1");
        R(110, 12, 9, 188, "4C8BE0");
        R(104, 6, 112, 10, "EEF2F8");
        for (float x = 124; x < 198; x += 13)
            for (float y = 22; y < 164; y += 12)
            {
                if (y > 112 && y < 136) continue;
                R(x, y, 8, 8, "183F86");
            }
        R(112, 118, 96, 14, "1F4FA0");
        SignBlocks(116, 122, 88, 6, "FFFFFF", 53);
        R(138, 168, 44, 26, "2A3E5C");
        R(128, 192, 64, 8, "C2553C");
        R(120, 198, 80, 8, "B04A34");
        Tree(30, 206, 44, "2F6E2E", "3E8B3B", "5AA850");
        Tree(80, 206, 36, "2F6E2E", "3E8B3B", "5AA850");
        Tree(250, 206, 40, "2F6E2E", "3E8B3B", "5AA850");
        Tree(296, 206, 44, "2F6E2E", "3E8B3B", "5AA850");
        End(path);
    }

    // 4. ĐH Công nghệ Thông tin — tháp kính xanh ngọc, khối kính xanh nhạt bên trái, tháp cầu thang xoắn trắng bên phải.
    public static void DrawUit(string path)
    {
        Begin(240, 250);
        R(0, 92, 52, 152, "8FC9E0");
        for (float y = 96; y < 240; y += 10) R(0, y, 52, 1.5f, "BFE3F0");
        for (float x = 4; x < 52; x += 12) R(x, 92, 1.5f, 152, "6FAFC8");
        R(40, 16, 140, 228, "3FAE9A");
        for (float x = 40; x < 180; x += 10) R(x, 16, 1.5f, 228, "2E8C7C");
        for (float y = 16; y < 244; y += 12) R(40, y, 140, 1.5f, "6FD0BE");
        var rnd = new Random(7);
        for (int i = 0; i < 46; i++)
        {
            float px = 42 + rnd.Next(0, 14) * 10;
            float py = 18 + rnd.Next(0, 19) * 12;
            R(px, py, 8, 10, "8FE0D0");
        }
        SignBlocks(48, 6, 124, 6, "1D5BB8", 61);
        R(180, 30, 30, 214, "F4F6F6");
        R(178, 24, 34, 8, "E2E6E7");
        for (float y = 34; y < 236; y += 16)
        {
            Poly("C9D3D6", 180, y + 12, 210, y, 210, y + 4, 180, y + 16);
            R(184, y + 6, 4, 4, "8E9AA0");
        }
        R(92, 220, 40, 24, "2A5E58");
        Tree(18, 250, 52, "2F6E2E", "3D8B3B", "5AA850");
        Tree(216, 250, 50, "2F6E2E", "3D8B3B", "5AA850");
        R(0, 244, 240, 6, "F2F2F2");
        for (float x = 0; x < 240; x += 8) R(x, 240, 2, 10, "E0E0E0");
        End(path);
    }

    // Dải phố xa mờ (lặp ngang liền mạch): các khối nhà cao tầng xanh xám nhạt.
    public static void DrawSkyline(string path)
    {
        Begin(720, 120);
        var rnd = new Random(3);
        float x = 8;
        while (x < 700)
        {
            float w = rnd.Next(26, 58);
            if (x + w > 712) w = 712 - x;
            float h = rnd.Next(40, 112);
            string col = rnd.Next(0, 2) == 0 ? "A9C4D8" : "9DB8CE";
            R(x, 120 - h, w, h, col);
            for (float wy = 120 - h + 6; wy < 116; wy += 8)
                for (float wx = x + 4; wx < x + w - 4; wx += 7)
                    R(wx, wy, 3, 3, "C3D7E6");
            x += w + rnd.Next(2, 10);
        }
        End(path);
    }

    // Mây (lặp ngang liền mạch).
    public static void DrawClouds(string path)
    {
        Begin(720, 90);
        float[][] clouds = {
            new float[] { 40, 30, 90 }, new float[] { 210, 12, 70 }, new float[] { 360, 40, 110 },
            new float[] { 540, 18, 80 }, new float[] { 640, 52, 60 } };
        foreach (var c in clouds)
        {
            float cx = c[0], cy = c[1], w = c[2];
            E(cx, cy + w * 0.12f, w, w * 0.3f, "E6EFF6");
            E(cx + w * 0.15f, cy, w * 0.45f, w * 0.32f, "FFFFFF");
            E(cx + w * 0.45f, cy + w * 0.05f, w * 0.4f, w * 0.28f, "FFFFFF");
        }
        End(path);
    }

    // Hàng cây và đèn đường ven lộ (lặp ngang liền mạch, có khoảng trống ở hai mép).
    public static void DrawRoadsideTrees(string path)
    {
        Begin(720, 130);
        float[] xs = { 60, 190, 300, 430, 560, 660 };
        for (int i = 0; i < xs.Length; i++)
        {
            if (i % 2 == 1)
            {
                R(xs[i] - 1.5f, 40, 3, 90, "5D6670");
                R(xs[i] - 1.5f, 40, 18, 3, "5D6670");
                R(xs[i] + 12, 42, 8, 4, "F4E3A1");
            }
            else
            {
                Tree(xs[i], 130, 70 + (i % 3) * 8, "2F6E2E", "3E8B3B", "5AA850");
            }
        }
        End(path);
    }

    // Vỉa hè gạch (lặp ngang 48 px).
    public static void DrawSidewalk(string path)
    {
        Begin(240, 24);
        R(0, 0, 240, 24, "D9C49A");
        for (float x = 0; x < 240; x += 24) R(x, 0, 1.5f, 20, "BFA77C");
        R(0, 10, 240, 1.5f, "BFA77C");
        R(0, 20, 240, 4, "C9C3B5");
        End(path);
    }

    // Mặt đường nhựa có vạch vàng đứt (lặp ngang 240 px).
    public static void DrawRoad(string path)
    {
        Begin(240, 90);
        R(0, 0, 240, 90, "4A4D55");
        var rnd = new Random(5);
        for (int i = 0; i < 160; i++) R(rnd.Next(0, 239), rnd.Next(2, 86), 1, 1, rnd.Next(0, 2) == 0 ? "555861" : "42454D");
        R(0, 4, 240, 2, "D8D8D2");
        R(20, 44, 60, 4, "F2C230");
        R(140, 44, 60, 4, "F2C230");
        R(0, 84, 240, 6, "BDB7A8");
        End(path);
    }

    // Trạm VinBus 08 nhìn từ phía sau (mặt mở hướng lên phía trường).
    public static void DrawShelterBack(string path)
    {
        Begin(155, 108);
        R(4, 100, 147, 8, "9A9690");
        R(8, 98, 139, 2, "B5B1AA");
        R(16, 22, 124, 70, "BFDCE6");
        for (float x = 20; x < 136; x += 22) Poly("E3F2F7", x, 26, x + 6, 26, x - 4, 88, x - 10, 88);
        R(22, 74, 112, 6, "8E6A52");
        R(26, 80, 3, 10, "6E5242");
        R(126, 80, 3, 10, "6E5242");
        R(22, 30, 46, 32, "F2F2EA");
        R(22, 30, 46, 2, "D7D7CE");
        R(26, 38, 38, 2, "D94A3A");
        R(30, 46, 30, 2, "3A7BD5");
        R(34, 54, 24, 2, "4CAF50");
        R(44, 34, 2, 24, "D94A3A");
        R(86, 30, 48, 40, "8BC53F");
        R(86, 30, 48, 3, "A4D861");
        R(92, 38, 36, 8, "F7FBEF");
        R(92, 52, 22, 4, "2F6B2A");
        R(10, 18, 6, 82, "3A3F44");
        R(139, 18, 6, 82, "3A3F44");
        R(75, 18, 5, 74, "3A3F44");
        R(16, 90, 124, 3, "3A3F44");
        R(16, 22, 124, 2, "3A3F44");
        RR(2, 4, 151, 16, 6, "4A4F55");
        R(6, 16, 143, 3, "6C737A");
        R(10, 6, 135, 2, "626970");
        End(path);
    }
}
'@

New-Item -ItemType Directory -Force $OutDir | Out-Null
[VinBusRideArt]::DrawNvh((Join-Path $OutDir "nvh-sinh-vien-v1.png"))
[VinBusRideArt]::DrawNhanVan((Join-Path $OutDir "dh-nhan-van-v1.png"))
[VinBusRideArt]::DrawBachKhoa((Join-Path $OutDir "dh-bach-khoa-v1.png"))
[VinBusRideArt]::DrawUit((Join-Path $OutDir "dh-uit-v1.png"))
[VinBusRideArt]::DrawSkyline((Join-Path $OutDir "skyline-far-v1.png"))
[VinBusRideArt]::DrawClouds((Join-Path $OutDir "clouds-v1.png"))
[VinBusRideArt]::DrawRoadsideTrees((Join-Path $OutDir "roadside-trees-v1.png"))
[VinBusRideArt]::DrawSidewalk((Join-Path $OutDir "sidewalk-v1.png"))
[VinBusRideArt]::DrawRoad((Join-Path $OutDir "road-v1.png"))
[VinBusRideArt]::DrawShelterBack((Join-Path $OutDir "bus-shelter-back-v1.png"))
Write-Output "VINBUS_RIDE_SOURCES_OK"
