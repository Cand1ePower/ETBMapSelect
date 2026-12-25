using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Illustrated margins, drawn in the same paper, ink and flat silhouettes as the
// level cards. The map owns the scroll transform. No timer or independent offset.
internal sealed class Scenery : IDisposable {
    readonly Bitmap[] sheets = new Bitmap[5];
    static readonly Color Paper = Color.FromArgb(238, 231, 206);
    static readonly Color Ink = Color.FromArgb(35, 29, 22);
    static readonly Color White = Color.FromArgb(255, 250, 209);
    static Color Tint(int value) { return Color.FromArgb(value | unchecked((int)0xff000000)); }
    static void Box(Graphics g, Color c, float x, float y, float w, float h) {
        using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h);
    }
    static void Dot(Graphics g, Color c, float x, float y, float w, float h) {
        using (var b = new SolidBrush(c)) g.FillEllipse(b, x, y, w, h);
    }
    static void Poly(Graphics g, Color c, params int[] xy) {
        var points = new Point[xy.Length / 2];
        for (int i = 0; i < points.Length; i++)
            points[i] = new Point(xy[i * 2], xy[i * 2 + 1]);
        using (var b = new SolidBrush(c)) g.FillPolygon(b, points);
    }
    static void Line(Graphics g, Color c, float w, float x, float y, float u, float v) {
        using (var p = new Pen(c, w)) g.DrawLine(p, x, y, u, v);
    }
    static void Sky(Graphics g, int top, int bottom) {
        using (var b = new LinearGradientBrush(new Rectangle(0, -1, 360, 482), Tint(top), Tint(bottom), 90f))
            g.FillRectangle(b, 0, 0, 360, 480);
    }
    static void Floor(Graphics g, Color c, int y) {
        for (int i = -7; i <= 7; i++)
            Line(g, c, 1, 180 + i * 12, y, 180 + i * 85, 485);
        for (int n = 1; n <= 9; n++) {
            float v = y + (480 - y) * n * n / 81f;
            Line(g, c, 1, 0, v, 360, v);
        }
    }
    static void Corridor(Graphics g, bool right) {
        Sky(g, 0x846221, 0xe2ac37);
        var shadow = Tint(0x644216);
        Poly(g, Tint(0x8d601a), 0, 0, 360, 0, 360, 100, 193, 234, 0, 97);
        for (int i = -4; i <= 4; i++)
            Line(g, shadow, 1, 188, 238, i * 115 + 180, 0);
        foreach (int y in new[] { 48, 104, 146, 178, 201, 216 }) {
            int w = (240 - y) / 3;
            Line(g, shadow, 1, 0, y, 360, y);
            Poly(g, White, 186 - w, y, 186 + w, y, 186 + w * 3 / 4, y + w / 3, 186 - w * 3 / 4, y + w / 3);
        }
        Box(g, shadow, 0, 314, 360, 166);
        Floor(g, Color.FromArgb(100, Ink), 315);
        Poly(g, Tint(0xffc43b), 0, 71, 157, 222, 157, 308, 0, 438);
        Poly(g, Tint(0xcd8a17), 360, 24, 225, 213, 225, 308, 360, 403);
        Poly(g, Ink, 0, 418, 158, 303, 158, 314, 0, 449);
        Poly(g, Ink, 225, 302, 360, 385, 360, 404, 225, 314);
        Box(g, Ink, 157, 224, 69, 91);
        Box(g, Tint(0xebb543), 161, 227, 47, 85);
        Box(g, Ink, 194, 250, 6, 9);
        int x = right ? 47 : 62;
        Poly(g, shadow, 0, 86, x, 111, x, 392, 0, 430);
        Poly(g, Tint(0xffcf47), x, 111, x + 45, 105, x + 45, 402, x, 392);
        Poly(g, Ink, 265, 213, 326, 151, 326, 380, 265, 336);
        Poly(g, Tint(0xf9ca57), 272, 220, 305, 187, 305, 363, 272, 333);
        for (int i = 0; i < 15; i++)
            Line(g, Color.FromArgb(42, shadow), 1, 110 + i * 3, 199 + i * 2, 110 + i * 3, 345 - i * 2);
    }
    static void Party(Graphics g, bool right) {
        Sky(g, 0xeac882, 0xffe09e);
        for (int i = 0; i < 13; i++) {
            int y = 68 + (int)(53 * Math.Sin(i * 0.26));
            Line(g, Ink, 2, i * 30, y, (i + 1) * 30, 68 + (int)(53 * Math.Sin((i + 1) * 0.26)));
            Poly(g, Tint(new[] { 0xc83d37, 0x387e99, 0xcd8a11 }[i % 3]), i * 30, y + 2, i * 30 + 23, y + 3,
                 i * 30 + 10, y + 36);
        }
        for (int i = 0; i < 5; i++) {
            int x = 48 + i * 54, y = new[] { 184, 228, 151, 204, 170 }[i];
            var color = Tint(new[] { 0xc94432, 0xd88a14, 0x3b819d, 0x9c445a, 0x99631a }[i]);
            Line(g, Ink, 1.5f, x, y + 32, 170, 375);
            Dot(g, color, x - 32, y - 44, 64, 82);
            Dot(g, Color.FromArgb(143, White), x - 19, y - 29, 12, 21);
            Poly(g, color, x, y + 31, x - 6, y + 44, x + 6, y + 44);
        }
        Box(g, Tint(0xc39753), 0, 359, 360, 121);
        Floor(g, Ink, 359);
        Box(g, Ink, 30, 344, 299, 13);
        Box(g, Ink, 51, 357, 13, 79);
        Box(g, Ink, 292, 357, 13, 79);
        Box(g, Tint(0xad4a39), 113, 311, 108, 33);
        Box(g, White, 113, 309, 108, 10);
        for (int i = 0; i < 4; i++) {
            Box(g, Ink, 132 + i * 23, 286, 4, 23);
            Dot(g, White, 130 + i * 23, 273, 8, 14);
        }
    }
    static void Pool(Graphics g) {
        Sky(g, 0xffdc88, 0x4d9995);
        Box(g, Tint(0x337e81), 0, 280, 360, 200);
        foreach (int x in new[] { 0, 137, 281 }) {
            Box(g, Tint(0x377474), x, 120, 89, 215);
            Box(g, Tint(0xffedba), x + 35, 120, 55, 215);
            for (int j = 0; j < 10; j++)
                Line(g, Tint(0x537b70), 1, x, 120 + j * 22, x + 89, 120 + j * 22);
            Line(g, Tint(0x537b70), 1, x + 62, 120, x + 62, 335);
        }
        Poly(g, White, 0, 20, 360, 20, 360, 122, 0, 122);
        var rng = new Random(19);
        for (int i = 0; i < 115; i++)
            Box(g, i % 3 == 0 ? Ink : White, rng.Next(357), rng.Next(341, 478), rng.Next(7, 49), 2);
    }
    static void Coast(Graphics g, bool right) {
        Sky(g, 0x273a48, 0xafd4c5);
        if (right)
            Dot(g, White, 197, 91, 91, 91);
        Poly(g, Tint(0x43575b), 0, 260, 69, 217, 151, 269, 224, 232, 360, 255, 360, 340, 0, 340);
        Box(g, Tint(0x225568), 0, 288, 360, 192);
        var rng = new Random(8);
        for (int i = 0; i < 155; i++)
            Box(g, i % 4 == 0 ? Ink : White, rng.Next(359), rng.Next(292, 480), rng.Next(3, 57), rng.Next(1, 4));
        if (!right) {
            Poly(g, Color.FromArgb(178, White), 117, 141, 360, 86, 360, 191, 117, 153);
            Poly(g, Ink, 0, 315, 48, 289, 92, 286, 126, 273, 170, 289, 211, 327, 0, 362);
            Poly(g, White, 82, 280, 99, 171, 126, 171, 145, 280);
            Poly(g, Ink, 113, 171, 126, 171, 145, 280, 127, 280);
            Box(g, Ink, 84, 161, 58, 12);
            Box(g, Ink, 93, 131, 39, 35);
            Box(g, White, 101, 139, 23, 16);
            Poly(g, Ink, 84, 132, 113, 104, 142, 132);
            Box(g, Ink, 107, 199, 7, 18);
            Box(g, Ink, 104, 234, 8, 19);
        } else {
            Box(g, Ink, 105, 209, 144, 95);
            Poly(g, Ink, 83, 217, 173, 155, 273, 217);
            for (int i = 0; i < 5; i++)
                Box(g, Ink, 108 + i * 33, 301, 7, 58);
            Box(g, White, 127, 237, 22, 32);
            Box(g, White, 183, 237, 39, 32);
            Box(g, Ink, 204, 237, 3, 32);
            Box(g, Ink, 0, 299, 301, 8);
            Line(g, Ink, 5, 68, 128, 68, 320);
            Line(g, Ink, 4, 36, 155, 99, 155);
            using (var cable = new Pen(Ink, 2)) g.DrawBezier(cable, 0, 131, 11, 152, 33, 181, 68, 153);
        }
    }
    static void Arcade(Graphics g, bool right) {
        Sky(g, 0x3a2755, 0xa44760);
        for (int i = 0; i < 5; i++) {
            int inset = i * 24;
            Box(g, Tint(0xffcf70), inset, 74 + i * 36, 360 - inset * 2, 6);
            Box(g, Ink, inset, 80 + i * 36, 360 - inset * 2, 11);
        }
        Box(g, Ink, 0, 310, 360, 170);
        Floor(g, Tint(0xdd9899), 310);
        for (int i = 0; i < 3; i++) {
            var state = g.Save();
            g.TranslateTransform(223 - i * 111, 202 - i * 26);
            g.ScaleTransform(0.68f + i * 0.22f, 0.68f + i * 0.22f);
            Poly(g, Ink, 1, 0, 109, 0, 101, 42, 99, 103, 121, 120, 115, 225, 0, 225, 0, 119, 15, 90);
            Box(g, Tint(0xe54f8b), 7, 8, 94, 22);
            Box(g, Tint(0x35bada), 20, 45, 71, 52);
            Box(g, Ink, 50, 66, 9, 11);
            Box(g, Tint(0xf7904d), 9, 121, 100, 8);
            Dot(g, White, 24, 141, 12, 12);
            Dot(g, White, 43, 141, 12, 12);
            g.Restore(state);
        }
    }
    static void Meadow(Graphics g, bool right) {
        Sky(g, 0x839463, 0xf5dc79);
        Dot(g, White, 210, 124, 85, 85);
        Poly(g, Tint(0x71813a), 0, 220, 70, 240, 193, 188, 360, 249, 360, 480, 0, 480);
        Poly(g, Tint(0x566433), 0, 381, 130, 277, 266, 229, 360, 217, 360, 480, 0, 480);
        Poly(g, Tint(0x343d1c), 0, 296, 123, 314, 360, 404, 360, 480, 0, 480);
        if (!right) {
            Box(g, Ink, 112, 173, 12, 155);
            for (int i = 0; i < 4; i++) {
                var state = g.Save();
                g.TranslateTransform(118, 172);
                g.RotateTransform(26 + i * 90);
                Box(g, Ink, -4, 0, 8, 110);
                Box(g, Ink, 0, 25, 18, 88);
                g.Restore(state);
            }
        } else {
            Box(g, Ink, 136, 149, 95, 158);
            Box(g, White, 143, 158, 81, 148);
            Poly(g, Ink, 143, 158, 184, 179, 184, 294, 143, 306);
            Dot(g, White, 173, 229, 6, 6);
            Poly(g, White, 184, 305, 223, 305, 360, 480, 8, 480);
        }
    }
    static void Stairwell(Graphics g) {
        Sky(g, 0xb88729, 0xe0b867);
        Poly(g, Tint(0x796033), 0, 0, 101, 63, 101, 353, 0, 448);
        Box(g, Tint(0x51422b), 101, 143, 165, 135);
        Box(g, Ink, 163, 185, 52, 93);
        Box(g, White, 150, 153, 77, 12);
        for (int i = 0; i < 11; i++) {
            int width = 76 + i * 11, y = 258 + i * 12 + i * i, h = 13 + i * 2;
            Box(g, Tint(0x725228), 184 - width, y, width * 2, h);
            Box(g, Tint(0xf4c977), 184 - width, y, width * 2, h / 3);
            if (i % 2 == 0)
                for (int sign = -1; sign <= 1; sign += 2)
                    Line(g, Ink, 4, 184 + sign * width, y, 184 + sign * width, y - 38 - i * 9);
        }
        Line(g, Ink, 7, 109, 219, 0, 348);
        Line(g, Ink, 7, 260, 219, 360, 335);
    }
    static void Hotel(Graphics g) {
        Sky(g, 0x413348, 0xc78a71);
        Dot(g, White, 100, 96, 110, 110);
        var random = new Random(188);
        foreach (var tower in new[] { new Rectangle(12, 125, 95, 390), new Rectangle(190, 92, 155, 390),
                                      new Rectangle(62, 218, 174, 300), new Rectangle(205, 280, 170, 210) }) {
            Box(g, Ink, tower.X, tower.Y, tower.Width, tower.Height);
            for (int x = tower.Left + 10; x < tower.Right - 16; x += 22)
                for (int y = tower.Top + 13; y < 480; y += 27)
                    Box(g, random.Next(4) == 0 ? White : Tint(0x6b5255), x, y, 12, 16);
        }
    }
    static Bitmap Print(int index, bool right) {
        var sheet = new Bitmap(360, 480, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(sheet)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (right) {
                g.TranslateTransform(360, 0);
                g.ScaleTransform(-1, 1);
            }
            switch (index) {
            case 0:
                if (right)
                    Stairwell(g);
                else
                    Corridor(g, false);
                break;
            case 1:
                if (right)
                    Pool(g);
                else
                    Party(g, false);
                break;
            case 2:
                Coast(g, right);
                break;
            case 3:
                if (right)
                    Hotel(g);
                else
                    Arcade(g, false);
                break;
            default:
                Meadow(g, right);
                break;
            }
            g.ResetTransform();
            // Print the silhouettes as a watermark, fading into the labels and the spine.
            using (var wash = new LinearGradientBrush(new Rectangle(0, 0, 360, 480), Paper, Paper, 90f)) {
                int alpha = right ? 203 : 185;
                wash.InterpolationColors = new ColorBlend { Colors = new[] { Paper, Color.FromArgb(245, Paper),
                                                                             Color.FromArgb(alpha, Paper),
                                                                             Color.FromArgb(alpha, Paper), Paper },
                                                            Positions = new[] { 0f, .105f, .31f, .71f, 1f } };
                g.FillRectangle(wash, 0, 0, 360, 480);
            }
            using (var fade = new LinearGradientBrush(new Rectangle(0, 0, 360, 480), Color.FromArgb(0, Paper),
                                                      Paper, right ? 180f : 0f)) {
                fade.Blend =
                    new Blend { Factors = new[] { 0f, 0f, .14f, 1f }, Positions = new[] { 0f, .44f, .72f, 1f } };
                g.FillRectangle(fade, 0, 0, 360, 480);
            }
            Box(g, Paper, 0, 0, 360, 2);
            Box(g, Paper, 0, 478, 360, 2);
        }
        return sheet;
    }
    readonly Bitmap[] rightSheets = new Bitmap[5];
    public void Draw(Graphics g, int chapter, int y, int height, Rectangle board, Rectangle spine) {
        var left = sheets[chapter] ?? (sheets[chapter] = Print(chapter, false));
        var right = rightSheets[chapter] ?? (rightSheets[chapter] = Print(chapter, true));
        g.DrawImage(left, new Rectangle(board.Left, y, spine.Left - board.Left, height));
        g.DrawImage(right, new Rectangle(spine.Right, y, board.Right - spine.Right, height));
    }
    public void Dispose() {
        foreach (var b in sheets)
            if (b != null)
                b.Dispose();
        foreach (var b in rightSheets)
            if (b != null)
                b.Dispose();
    }
}
