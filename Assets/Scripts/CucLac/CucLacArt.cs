// Vẽ toàn bộ hình pixel bằng code (không cần file ảnh).
// Sau này có hình vẽ tay, chỉ cần thay các hàm ở đây bằng Sprite thật.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CucLac
{
    public class Painter
    {
        public readonly int W, H;
        public readonly Color32[] buf;

        public Painter(int w, int h) { W = w; H = h; buf = new Color32[w * h]; }

        // Toạ độ (x, y) tính từ góc trên bên trái, giống khi vẽ trên giấy.
        public void Px(int x, int y, int w, int h, Color32 c)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                if (yy < 0 || yy >= H) continue;
                for (int xx = x; xx < x + w; xx++)
                {
                    if (xx < 0 || xx >= W) continue;
                    Blend(xx, yy, c);
                }
            }
        }

        public void PxF(float x, float y, float w, float h, Color32 c)
        {
            Px(Mathf.RoundToInt(x), Mathf.RoundToInt(y), Mathf.RoundToInt(w), Mathf.RoundToInt(h), c);
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            buf[(H - 1 - y) * W + x] = c;
        }

        void Blend(int x, int y, Color32 c)
        {
            int i = (H - 1 - y) * W + x;
            if (c.a == 255) { buf[i] = c; return; }
            if (c.a == 0) return;
            Color32 d = buf[i];
            float a = c.a / 255f, da = d.a / 255f, oa = a + da * (1f - a);
            if (oa <= 0f) return;
            buf[i] = new Color32(
                (byte)((c.r * a + d.r * da * (1f - a)) / oa),
                (byte)((c.g * a + d.g * da * (1f - a)) / oa),
                (byte)((c.b * a + d.b * da * (1f - a)) / oa),
                (byte)(oa * 255f));
        }

        // Hình elip tô theo từng hàng pixel (nét pixel sắc, không nhoè)
        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
            {
                float dy = (y + 0.5f - cy) / ry;
                if (Mathf.Abs(dy) > 1f) continue;
                float hw = rx * Mathf.Sqrt(1f - dy * dy);
                int x0 = Mathf.RoundToInt(cx - hw), x1 = Mathf.RoundToInt(cx + hw);
                if (x1 > x0) Px(x0, y, x1 - x0, 1, c);
            }
        }

        // Tô nền chuyển màu toả tròn (ghi đè)
        public void Radial(float cx, float cy, float r, Color32[] cols, float[] stops)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float t = Mathf.Clamp01(Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy)) / r);
                    Set(x, y, Sample(cols, stops, t));
                }
        }

        public void Vertical(Color32[] cols, float[] stops, int y0, int y1)
        {
            for (int y = y0; y < y1; y++)
            {
                var c = Sample(cols, stops, (y - y0) / (float)Mathf.Max(1, y1 - y0 - 1));
                for (int x = 0; x < W; x++) Set(x, y, c);
            }
        }

        static Color32 Sample(Color32[] cols, float[] stops, float t)
        {
            for (int i = 1; i < stops.Length; i++)
                if (t <= stops[i]) return Color32.Lerp(cols[i - 1], cols[i], (t - stops[i - 1]) / Mathf.Max(0.0001f, stops[i] - stops[i - 1]));
            return cols[cols.Length - 1];
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(buf);
            t.Apply();
            return t;
        }

        public void ApplyTo(Texture2D t) { t.SetPixels32(buf); t.Apply(); }
    }

    public static class Art
    {
        public const int T = 16;

        public static Color32 Hex(string hex, byte a = 255)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            Color32 k = c;
            k.a = a;
            return k;
        }

        static Color32 A(int r, int g, int b, float a) { return new Color32((byte)r, (byte)g, (byte)b, (byte)(a * 255f)); }

        static readonly Color32 Ink = Hex("#2b1d2e"), Gold = Hex("#e8b84a"), GoldL = Hex("#f7dc8a"), GoldD = Hex("#b8862b"),
            GoldEdge = Hex("#d9a63c"), Jade = Hex("#5fae7a"), JadeD = Hex("#3f8a5c"), JadeL = Hex("#86c995"),
            Water = Hex("#5cc6c9"), WaterD = Hex("#3a9fae"), WaterL = Hex("#b4f0ea"), Red = Hex("#b8423a"), RedD = Hex("#7d2a28"),
            Brick = Hex("#5a1d1c"), Wood = Hex("#8a5a3b"), WoodD = Hex("#5e3b26"), Stone = Hex("#e3d8bf"), StoneD = Hex("#bfae8c"),
            Roof = Hex("#3d6b6e"), RoofL = Hex("#5d8f8f"), Paper = Hex("#fff7ea"), Pink = Hex("#f2a2b8"), FloorC = Hex("#f0c25a");

        static readonly Color32[] Jewels = { Hex("#e8b84a"), Hex("#d7e2f0"), Hex("#7fd0c8"), Hex("#e07a8a"), Hex("#a58ae6"), Hex("#f4f4f4"), Hex("#6fc28a") };
        public static readonly Color32[] LotusColors = { Hex("#7fb2f0"), Hex("#f3d36b"), Hex("#e8706a"), Hex("#fff7ea") };

        public static int Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (int)(h & 0x7fffffff);
            }
        }

        // ---------- Tiles ----------
        static void Grass(Painter p, int X, int Y, int h)
        {
            p.Px(X, Y, T, T, Jade);
            for (int i = 0; i < 5; i++) { int r = Hash(h, i); p.Px(X + r % 15, Y + (r >> 4) % 15, 1, 2, JadeD); }
            for (int i = 0; i < 3; i++) { int r = Hash(i, h); p.Px(X + r % 15, Y + (r >> 5) % 15, 1, 1, JadeL); }
            if (h % 9 == 0)
            {
                int fx = X + 4 + (h >> 3) % 8, fy = Y + 4 + (h >> 6) % 8;
                Color32 fc = h % 2 == 1 ? Pink : Paper;
                p.Px(fx - 1, fy, 3, 1, fc); p.Px(fx, fy - 1, 1, 3, fc); p.Px(fx, fy, 1, 1, GoldL);
            }
        }

        static void GoldGround(Painter p, int X, int Y, int h)
        {
            p.Px(X, Y, T, T, Gold);
            p.Px(X, Y + 15, T, 1, GoldEdge); p.Px(X + 15, Y, 1, T, GoldEdge);
            for (int i = 0; i < 4; i++) { int r = Hash(h, i + 9); p.Px(X + r % 14, Y + (r >> 4) % 14, 2, 1, GoldL); }
        }

        static void Floor(Painter p, int X, int Y)
        {
            p.Px(X, Y, T, T, FloorC);
            p.Px(X, Y, T, 1, GoldEdge); p.Px(X, Y, 1, T, GoldEdge);
            p.Px(X + 7, Y + 4, 2, 2, GoldL); p.Px(X + 5, Y + 6, 2, 2, GoldL); p.Px(X + 9, Y + 6, 2, 2, GoldL); p.Px(X + 7, Y + 8, 2, 2, GoldL);
            p.Px(X + 7, Y + 6, 2, 2, Hex("#e07a8a"));
        }

        static void PathTile(Painter p, int X, int Y, int h)
        {
            Grass(p, X, Y, h);
            p.Px(X + 1, Y + 1, 14, 14, Stone);
            p.Px(X + 1, Y + 14, 14, 1, StoneD); p.Px(X + 14, Y + 1, 1, 14, StoneD); p.Px(X + 1, Y + 7, 14, 1, StoneD);
            p.Px(X + 4 + h % 6, Y + 3, 2, 2, Jewels[h % Jewels.Length]);
            p.Px(X + 4 + (h >> 3) % 6, Y + 10, 2, 2, Jewels[(h >> 5) % Jewels.Length]);
        }

        static void WaterTile(Painter p, int X, int Y, int h)
        {
            p.Px(X, Y, T, T, Water);
            for (int i = 0; i < 3; i++) { int r = Hash(h, i + 3); p.Px(X + r % 10, Y + 2 + i * 5, 4 + (r >> 6) % 4, 1, WaterL); }
            p.Px(X, Y + 15, T, 1, WaterD);
        }

        static void LotusPad(Painter p, int X, int Y, int h)
        {
            WaterTile(p, X, Y, h);
            p.Ellipse(X + 8, Y + 10, 6, 4, JadeD);
            p.Px(X + 8, Y + 7, 1, 4, Water);
        }

        static void Tree(Painter p, int X, int Y, int h)
        {
            Grass(p, X, Y, h);
            p.Ellipse(X + 8, Y + 15, 6, 2, A(0, 0, 0, .18f));
            p.Px(X + 7, Y + 10, 3, 5, WoodD);
            p.Ellipse(X + 8, Y + 7, 6.5f, 6.5f, Jewels[h % Jewels.Length]);
            p.Ellipse(X + 9, Y + 10, 4.5f, 2.5f, A(0, 0, 0, .14f));
            p.Px(X + 5, Y + 3, 2, 2, A(255, 255, 255, .55f)); p.Px(X + 9, Y + 6, 1, 1, A(255, 255, 255, .55f));
            p.Px(X + 4, Y + 8, 1, 1, Jewels[(h >> 4) % 7]); p.Px(X + 11, Y + 5, 1, 1, Jewels[(h >> 7) % 7]);
        }

        static void OuterWall(Painter p, int X, int Y)
        {
            p.Px(X, Y, T, T, RedD);
            p.Px(X, Y, T, 3, Gold); p.Px(X, Y + 3, T, 1, GoldD);
            for (int r = 0; r < 3; r++)
            {
                int off = r % 2 == 1 ? 4 : 0;
                for (int k = 0; k < 2; k++) p.Px(X + off + k * 8, Y + 6 + r * 4, 1, 3, Brick);
                p.Px(X, Y + 9 + r * 4, T, 1, Brick);
            }
        }

        static void PalaceWall(Painter p, int X, int Y)
        {
            p.Px(X, Y, T, T, Red);
            p.Px(X, Y, T, 4, Roof); p.Px(X, Y + 1, T, 1, RoofL); p.Px(X, Y + 4, T, 1, Gold);
            p.Px(X + 2, Y + 5, 3, 11, RedD); p.Px(X + 11, Y + 5, 3, 11, RedD);
            p.Px(X + 6, Y + 8, 4, 4, GoldL); p.Px(X + 7, Y + 9, 2, 2, Red);
        }

        static void Gate(Painter p, int X, int Y, bool open)
        {
            if (open) { Floor(p, X, Y); return; }
            p.Px(X, Y, T, T, RedD); p.Px(X, Y, T, 4, Roof); p.Px(X, Y + 1, T, 1, RoofL);
            p.Px(X + 1, Y + 4, 14, 12, Red); p.Px(X + 7, Y + 4, 2, 12, RedD);
            for (int r = 0; r < 3; r++)
            {
                p.Px(X + 3, Y + 6 + r * 3, 1, 1, GoldL); p.Px(X + 5, Y + 6 + r * 3, 1, 1, GoldL);
                p.Px(X + 10, Y + 6 + r * 3, 1, 1, GoldL); p.Px(X + 12, Y + 6 + r * 3, 1, 1, GoldL);
            }
            p.Px(X + 6, Y + 10, 1, 2, Gold); p.Px(X + 9, Y + 10, 1, 2, Gold);
        }

        static void HallWall(Painter p, int X, int Y)
        {
            p.Px(X, Y, T, T, Wood);
            p.Px(X, Y, T, 5, Roof); p.Px(X, Y + 1, T, 1, RoofL); p.Px(X, Y + 4, T, 1, Ink);
            for (int k = 0; k < 4; k++) p.Px(X + k * 4, Y + 5, 1, 11, WoodD);
            p.Px(X + 5, Y + 8, 6, 4, Hex("#f6e3b8")); p.Px(X + 8, Y + 8, 1, 4, WoodD); p.Px(X + 5, Y + 10, 6, 1, WoodD);
        }

        static void Cushion(Painter p, int X, int Y, int h)
        {
            GoldGround(p, X, Y, h);
            p.Ellipse(X + 8, Y + 11, 7, 3.5f, A(0, 0, 0, .2f));
            p.Ellipse(X + 8, Y + 9, 7, 4.5f, Hex("#c0582f"));
            p.Ellipse(X + 8, Y + 8, 5, 2.5f, Hex("#e07a4a"));
            p.Px(X + 7, Y + 8, 2, 1, GoldL);
        }

        static void Altar(Painter p, int X, int Y, int h)
        {
            GoldGround(p, X, Y, h);
            p.Ellipse(X + 8, Y + 14, 7, 2, A(0, 0, 0, .2f));
            p.Px(X + 1, Y + 8, 14, 3, Red); p.Px(X + 1, Y + 8, 14, 1, Hex("#d0584e")); p.Px(X + 2, Y + 11, 2, 4, RedD); p.Px(X + 12, Y + 11, 2, 4, RedD);
            p.Ellipse(X + 8, Y + 7, 3, 2, Hex("#8a6a3a")); p.Px(X + 5, Y + 5, 6, 2, Hex("#a07a40"));
            p.Px(X + 7, Y + 1, 1, 5, Hex("#c0582f")); p.Px(X + 9, Y + 2, 1, 4, Hex("#c0582f"));
            p.Px(X + 2, Y + 5, 2, 3, Paper); p.Px(X + 12, Y + 5, 2, 3, Paper);
        }

        static void Shelf(Painter p, int X, int Y, int h)
        {
            p.Px(X, Y, T, T, WoodD); p.Px(X + 1, Y + 1, 14, 14, Wood);
            Color32[] cols = { Hex("#f6e3b8"), Gold, Hex("#c0582f"), Hex("#7fb2f0") };
            for (int r = 0; r < 3; r++)
            {
                p.Px(X + 1, Y + 5 + r * 5, 14, 1, WoodD);
                for (int k = 0; k < 4; k++) p.Px(X + 2 + k * 3, Y + 2 + r * 5, 2, 3, cols[(h + k + r) % 4]);
            }
        }

        static void Pillar(Painter p, int X, int Y, int h)
        {
            Grass(p, X, Y, h);
            p.Ellipse(X + 8, Y + 15, 5, 1.5f, A(0, 0, 0, .2f));
            p.Px(X + 5, Y + 2, 6, 13, Red); p.Px(X + 5, Y + 2, 2, 13, Hex("#d0584e"));
            p.Px(X + 4, Y + 1, 8, 2, Gold); p.Px(X + 4, Y + 13, 8, 2, GoldD);
            Color32[] rc = { Hex("#e8706a"), Hex("#f3d36b"), Hex("#86c995"), Hex("#7fb2f0"), Hex("#a58ae6") };
            p.Px(X, Y + 6, 5, 1, rc[h % 5]); p.Px(X + 11, Y + 6, 5, 1, rc[h % 5]);
        }

        static void Lantern(Painter p, int X, int Y, int h)
        {
            PathTile(p, X, Y, h);
            p.Px(X + 5, Y + 12, 6, 3, StoneD); p.Px(X + 6, Y + 7, 4, 5, Hex("#d0c4a8"));
            p.Px(X + 4, Y + 4, 8, 3, StoneD); p.Px(X + 6, Y + 8, 4, 2, GoldL); p.Px(X + 7, Y + 2, 2, 2, StoneD);
        }

        public static void PaintTile(Painter p, int x, int y, bool gateOpen)
        {
            char ch = MapData.At(x, y);
            int X = x * T, Y = y * T, h = Hash(x, y);
            switch (ch)
            {
                case ',': Grass(p, X, Y, h); break;
                case '.': GoldGround(p, X, Y, h); break;
                case '=': PathTile(p, X, Y, h); break;
                case '~': WaterTile(p, X, Y, h); break;
                case 'o': LotusPad(p, X, Y, h); break;
                case 'T': Tree(p, X, Y, h); break;
                case '#': OuterWall(p, X, Y); break;
                case 'W': PalaceWall(p, X, Y); break;
                case 'F': case 'A': Floor(p, X, Y); break;
                case 'g': Gate(p, X, Y, gateOpen); break;
                case 'P': HallWall(p, X, Y); break;
                case 'C': Cushion(p, X, Y, h); break;
                case 'I': Altar(p, X, Y, h); break;
                case 'L': Shelf(p, X, Y, h); break;
                case 'H': Pillar(p, X, Y, h); break;
                case 's': Lantern(p, X, Y, h); break;
                default: GoldGround(p, X, Y, h); break;
            }
        }

        public static Painter PaintMap(bool gateOpen)
        {
            var p = new Painter(MapData.W * T, MapData.H * T);
            for (int y = 0; y < MapData.H; y++)
                for (int x = 0; x < MapData.W; x++)
                    PaintTile(p, x, y, gateOpen);
            return p;
        }

        // Bông sen nổi trên mặt nước (vẽ riêng để đung đưa được)
        public static Texture2D LotusFlower(int colorIndex)
        {
            var p = new Painter(16, 16);
            var col = LotusColors[colorIndex % 4];
            p.Px(6, 4, 4, 5, col); p.Px(4, 6, 2, 3, col); p.Px(10, 6, 2, 3, col); p.Px(7, 3, 2, 1, col);
            p.Px(7, 6, 2, 2, GoldL);
            return p.ToTexture();
        }

        public static Texture2D Fish(bool orange)
        {
            var p = new Painter(3, 2);
            var c = orange ? Hex("#f08a3c") : Hex("#fff1e0");
            p.Px(1, 0, 2, 1, c); p.Px(0, 1, 1, 1, c);
            return p.ToTexture();
        }

        // ---------- Nhân vật 16 x 24 ----------
        static readonly string[] Base =
        {
            "................",
            "......kkkk......",
            "....kkhhhhkk....",
            "...khhhhhhhhk...",
            "..khhhhhhhhhhk..",
            "..khhhhhhhhhhk..",
            "..khsssssssshk..",
            "..kssssssssssk..",
            "..kssessssessk..",
            "..kssessssessk..",
            "..ksbssmmssbsk..",
            "...kssssssssk...",
            "...krrrssrrrk...",
            "..krrrrRRrrrrk..",
            ".krrrrrRRrrrrrk.",
            ".ksrrrrRRrrrrsk.",
            ".ksrrrrRRrrrrsk.",
            "..krrrrRRrrrrk..",
            "..krrrrRRrrrrk..",
            "..kRrrrRRrrrRk..",
            "..kRRrrRRrrRRk..",
            "...kkkkkkkkkk...",
            "....kk....kk....",
            "................",
        };

        static readonly string[] Seat =
        {
            "...krrrssrrrk...",
            "..krrrrRRrrrrk..",
            ".krrrrrRRrrrrrk.",
            ".krrrssRRssrrrk.",
            "krrrrrrrrrrrrrrk",
            "kRRrrrrrrrrrrRRk",
            ".kkkkkkkkkkkkkk.",
        };

        static readonly string[] Bird =
        {
            "................", "................", "................", "................", "................", "................",
            "..........kkk...",
            ".........kwwbk..",
            "..kkk...kwwwwko.",
            "..kwwkkkwwwwwk..",
            "...kwwwwwwwwk...",
            "....kwwwwwwk....",
            ".....kkkkkk.....",
            ".......o..o.....",
            "................", "................",
        };

        // dir: 0 xuống, 1 lên, 2 trái, 3 phải
        static string[] Variant(int dir, int frame)
        {
            var r = (string[])Base.Clone();
            if (dir == 1) { for (int i = 6; i <= 10; i++) r[i] = "..khhhhhhhhhhk.."; r[11] = "...khhhhhhhhk..."; }
            if (dir == 2) { r[8] = r[9] = "..ksessssssssk.."; r[10] = "..ksbmsssssssk.."; }
            if (dir == 3) { r[8] = r[9] = "..kssssssssesk.."; r[10] = "..ksssssssmbsk.."; }
            if (frame == 1) r[22] = "...kk.....kk....";
            if (frame == 2) r[22] = ".....kk..kk.....";
            return r;
        }

        static string[] Seated()
        {
            var r = new string[24];
            for (int i = 0; i < 24; i++) r[i] = i < 12 ? Base[i] : (i - 12 < Seat.Length ? Seat[i - 12] : "................");
            return r;
        }

        static Texture2D MakeSprite(string[] rows, Dictionary<char, Color32> pal, Action<Painter> extra)
        {
            var p = new Painter(16, rows.Length);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 16; x++)
                {
                    char ch = rows[y][x];
                    Color32 c;
                    if (ch != '.' && pal.TryGetValue(ch, out c)) p.Px(x, y, 1, 1, c);
                }
            if (extra != null) extra(p);
            return p.ToTexture();
        }

        static Dictionary<char, Color32> Pal(string skin, string hair, string robe, string robeShade)
        {
            return new Dictionary<char, Color32>
            {
                { 'k', Ink }, { 'e', Ink }, { 'b', Hex("#f0a8a0") }, { 'm', Hex("#c0605a") },
                { 's', Hex(skin) }, { 'h', Hex(hair) }, { 'r', Hex(robe) }, { 'R', Hex(robeShade) },
            };
        }

        static Dictionary<char, Color32> PalFor(string id)
        {
            switch (id)
            {
                case "diatang": return Pal("#efc49a", "#e2b48a", "#b8423a", "#8e2f2a");
                case "quanam": return Pal("#f6d6b6", "#fff7ea", "#fff7ea", "#d9d2c4");
                case "thechi": return Pal("#efc49a", "#ece6da", "#e8b84a", "#b8862b");
                case "vanthu": return Pal("#f1c9a0", "#e8bd94", "#c98a4a", "#9a6634");
                case "dilac": return Pal("#f0c29a", "#e8b890", "#f0a640", "#c47a22");
                case "phohien": return Pal("#efc49a", "#3a2a2a", "#8a9d78", "#647654");
                default: return Pal("#f1c9a0", "#3a2a2a", "#6a8fc7", "#4c6ea3");
            }
        }

        static Action<Painter> ExtraFor(string id)
        {
            switch (id)
            {
                case "diatang": return p => { p.Px(14, 4, 1, 19, GoldD); p.Px(13, 2, 3, 3, Gold); p.Px(14, 3, 1, 1, GoldL); };
                case "quanam": return p => { p.Px(12, 15, 2, 3, Paper); p.Px(12, 18, 2, 1, Hex("#d9d2c4")); p.Px(12, 12, 1, 3, JadeD); p.Px(11, 12, 1, 1, JadeL); };
                case "thechi": return p => { p.Px(6, 11, 4, 2, Hex("#ece6da")); p.Px(7, 13, 2, 2, Hex("#ece6da")); p.Px(12, 13, 3, 2, Pink); p.Px(13, 15, 1, 4, JadeD); };
                case "vanthu": return p => { p.Px(11, 15, 4, 2, Hex("#f6e3b8")); p.Px(11, 15, 1, 2, GoldD); };
                case "dilac": return p => { p.Ellipse(8, 17, 4, 3, Hex("#f6c070")); for (int x = 4; x <= 11; x += 2) p.Px(x, 12 + (x == 4 ? 0 : 1), 1, 1, Hex("#6b3a1f")); };
                case "phohien": return p => { p.Px(14, 8, 1, 12, WoodD); p.Px(13, 19, 3, 4, Hex("#d9b46a")); };
                default: return null;
            }
        }

        // Trả về [hướng][khung hình], mỗi hình 16 x 24
        public static Texture2D[][] Character(string id)
        {
            var pal = PalFor(id);
            var extra = ExtraFor(id);
            var result = new Texture2D[4][];
            for (int d = 0; d < 4; d++)
            {
                result[d] = new Texture2D[3];
                for (int f = 0; f < 3; f++) result[d][f] = MakeSprite(Variant(d, f), pal, d == 1 ? null : extra);
            }
            return result;
        }

        public static Texture2D SeatedPlayer() { return MakeSprite(Seated(), PalFor("player"), null); }

        static Dictionary<char, Color32> BirdPal(int kind)
        {
            string[] body = { "#fff7ea", "#5fc4b4", "#f3d36b" };
            string[] beak = { "#f0a640", "#f0a640", "#e8706a" };
            return new Dictionary<char, Color32> { { 'k', Ink }, { 'b', Ink }, { 'w', Hex(body[kind % 3]) }, { 'o', Hex(beak[kind % 3]) } };
        }

        public static Texture2D BirdSprite(int kind) { return MakeSprite(Bird, BirdPal(kind), null); }

        // ---------- Chân dung 48 x 48 ----------
        class PDef
        {
            public string skin, hair, hc, robe, robeD, eyes, bg;
            public bool sash, young, round;
        }

        static readonly Dictionary<string, PDef> PDefs = new Dictionary<string, PDef>
        {
            { "player", new PDef { skin = "#f1c9a0", hair = "cap", hc = "#3a2a2a", robe = "#6a8fc7", robeD = "#4c6ea3", eyes = "open", bg = "#3a5d7a" } },
            { "diatang", new PDef { skin = "#efc49a", hair = "bald", hc = "#e2b48a", robe = "#b8423a", robeD = "#8e2f2a", eyes = "calm", bg = "#5a2d3a", sash = true } },
            { "quanam", new PDef { skin = "#f6d6b6", hair = "hood", hc = "#fff7ea", robe = "#fff7ea", robeD = "#d9d2c4", eyes = "calm", bg = "#3d6b6e" } },
            { "thechi", new PDef { skin = "#efc49a", hair = "elder", hc = "#ece6da", robe = "#e8b84a", robeD = "#b8862b", eyes = "calm", bg = "#2f5a6a" } },
            { "vanthu", new PDef { skin = "#f1c9a0", hair = "bald", hc = "#e8bd94", robe = "#c98a4a", robeD = "#9a6634", eyes = "open", bg = "#4a3a5e", young = true } },
            { "dilac", new PDef { skin = "#f0c29a", hair = "bald", hc = "#e8b890", robe = "#f0a640", robeD = "#c47a22", eyes = "smile", bg = "#3f6a4a", round = true } },
            { "phohien", new PDef { skin = "#efc49a", hair = "bun", hc = "#3a2a2a", robe = "#8a9d78", robeD = "#647654", eyes = "calm", bg = "#4a4a3a" } },
            { "amida", new PDef { skin = "#f0c674", hair = "curls", hc = "#2f3f73", robe = "#c9563c", robeD = "#a8432f", eyes = "calm", bg = "#a8792a", sash = true } },
        };

        static readonly Dictionary<string, Texture2D> portraitCache = new Dictionary<string, Texture2D>();

        public static Texture2D Portrait(string id, bool rev)
        {
            string key = id + (rev ? "*" : "");
            Texture2D cached;
            if (portraitCache.TryGetValue(key, out cached)) return cached;
            var p = new Painter(48, 48);

            if (id.StartsWith("bird"))
            {
                int kind = id[4] - '0';
                p.Radial(24, 24, 34, new[] { Hex("#d8f2e6"), Hex("#3d6b6e") }, new[] { 0f, 1f });
                var pal = BirdPal(kind);
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        Color32 c;
                        char ch = Bird[y][x];
                        if (ch != '.' && pal.TryGetValue(ch, out c)) p.Px(x * 3, y * 3 - 6, 3, 3, c);
                    }
                return portraitCache[key] = p.ToTexture();
            }

            var P = PDefs[id];
            bool shine = rev || id == "diatang" || id == "amida";
            Color32 skin = Hex(P.skin), hc = Hex(P.hc), robe = Hex(P.robe), robeD = Hex(P.robeD);

            if (shine) p.Radial(24, 18, 36, new[] { Hex("#fff4d6"), Hex("#f0c25a"), Hex("#a8792a") }, new[] { 0f, .55f, 1f });
            else p.Radial(24, 18, 36, new[] { Hex("#f6e3b8"), Hex(P.bg) }, new[] { 0f, 1f });
            if (shine) { p.Ellipse(24, 20, 20, 20, A(255, 244, 214, .75f)); p.Ellipse(24, 20, 17.5f, 17.5f, A(247, 220, 138, .85f)); }

            // áo và vai
            p.Ellipse(24, 52, 23, 17, robe);
            p.Ellipse(31, 54, 14, 12, robeD);
            for (int y = 36; y <= 45; y++) { float w = Mathf.Max(0, (45 - y) / 2f); p.PxF(24 - w, y, w * 2, 1, skin); }
            if (P.sash) for (int i = 0; i < 18; i++) p.Px(12 + i, 39 + Mathf.FloorToInt(i * 0.6f), 3, 1, robeD);
            p.Px(20, 30, 8, 8, skin);
            p.Px(20, 35, 8, 1, A(0, 0, 0, .12f));

            if (P.hair == "hood") p.Ellipse(24, 25, 15, 18, hc);
            if (P.hair == "elder") { p.Px(12, 16, 4, 18, hc); p.Px(32, 16, 4, 18, hc); }
            if (P.hair != "hood")
            {
                int el = id == "amida" || id == "dilac" ? 7 : 4;
                p.Px(13, 22, 2, el, skin); p.Px(33, 22, 2, el, skin);
                p.Px(13, 23, 1, 2, A(0, 0, 0, .12f)); p.Px(34, 23, 1, 2, A(0, 0, 0, .12f));
            }

            float rx = P.round ? 12 : 10, ry = 12;
            p.Ellipse(24, 23, rx, ry, skin);
            p.Ellipse(28, 26, rx - 4, ry - 4, A(0, 0, 0, .05f));

            if (P.hair == "bald") { p.Ellipse(24, 16, 10, 6, hc); p.Px(19, 13, 4, 2, A(255, 255, 255, .35f)); }
            if (P.hair == "cap" || P.hair == "bun") { p.Ellipse(24, 15, 11, 7, hc); p.Px(14, 15, 20, 4, hc); p.Px(13, 17, 3, 7, hc); p.Px(32, 17, 3, 7, hc); p.Px(20, 19, 3, 1, hc); }
            if (P.hair == "bun") p.Ellipse(24, 7, 4.5f, 4, hc);
            if (P.hair == "elder") { p.Ellipse(24, 15, 11, 7, hc); p.Px(14, 15, 20, 3, hc); }
            if (P.hair == "hood") { p.Ellipse(24, 13, 12, 6, hc); p.Px(13, 14, 22, 4, hc); p.Px(14, 18, 2, 6, hc); p.Px(32, 18, 2, 6, hc); }
            if (P.hair == "curls")
            {
                p.Ellipse(24, 15, 11, 7, hc); p.Px(14, 15, 20, 3, hc); p.Ellipse(24, 7, 5, 4.5f, hc);
                for (int y = 9; y <= 17; y += 3) for (int x = 15 + (y % 2); x <= 32; x += 3) p.Px(x, y, 1, 1, Hex("#4a5c96"));
                p.Px(23, 2, 2, 2, Hex("#e8706a"));
            }

            Color32 bc = P.hair == "elder" ? Hex("#ffffff") : (P.hair == "hood" || P.hair == "bald" || P.hair == "curls" ? Hex("#6b4a2a") : hc);
            p.Px(18, 21, 4, 1, bc); p.Px(26, 21, 4, 1, bc);

            if (P.eyes == "calm") { p.Px(18, 24, 4, 1, Ink); p.Px(26, 24, 4, 1, Ink); p.Px(19, 25, 2, 1, A(43, 29, 46, .35f)); p.Px(27, 25, 2, 1, A(43, 29, 46, .35f)); }
            if (P.eyes == "open") { p.Px(19, 23, 3, 3, Ink); p.Px(27, 23, 3, 3, Ink); p.Px(20, 23, 1, 1, Hex("#ffffff")); p.Px(28, 23, 1, 1, Hex("#ffffff")); }
            if (P.eyes == "smile") foreach (int ox in new[] { 17, 26 }) { p.Px(ox, 25, 1, 1, Ink); p.Px(ox + 1, 24, 3, 1, Ink); p.Px(ox + 4, 25, 1, 1, Ink); }

            p.Px(24, 27, 1, 2, A(120, 70, 40, .35f));
            Color32 lip = Hex("#c0605a"), lipD = Hex("#9a4a40");
            if (P.eyes == "smile") { p.Px(19, 30, 1, 1, lipD); p.Px(20, 31, 1, 1, lipD); p.Px(21, 32, 6, 1, lipD); p.Px(27, 31, 1, 1, lipD); p.Px(28, 30, 1, 1, lipD); p.Px(21, 31, 6, 1, Hex("#e8706a")); }
            else if (P.young || id == "player") p.Px(23, 31, 3, 1, lip);
            else p.Px(22, 31, 4, 1, lip);
            p.Px(16, 28, 3, 1, A(240, 140, 140, .55f)); p.Px(29, 28, 3, 1, A(240, 140, 140, .55f));
            if (P.hair == "elder") { p.Ellipse(24, 36, 6, 7, hc); p.Px(20, 30, 8, 1, hc); p.Px(22, 31, 4, 1, lip); }

            if (shine) p.Px(24, 19, 1, 1, Hex("#e8706a"));
            if (rev && (id == "quanam" || id == "thechi" || id == "vanthu" || id == "phohien"))
            {
                p.Px(14, 11, 20, 3, Gold); p.Px(14, 11, 20, 1, GoldL);
                p.Px(23, 7, 2, 4, Gold); p.Px(17, 8, 2, 3, Gold); p.Px(29, 8, 2, 3, Gold);
                p.Px(18, 12, 1, 1, Hex("#7fb2f0")); p.Px(24, 12, 1, 1, Hex("#e8706a")); p.Px(30, 12, 1, 1, Hex("#7fd0c8"));
                for (int x = 15; x <= 33; x += 3) p.Px(x, 41 + Mathf.RoundToInt(Mathf.Abs(24 - x) / -6f), 1, 1, GoldL);
            }
            if (rev && id == "dilac") for (int x = 13; x <= 35; x += 2) p.Px(x, 38 + Mathf.RoundToInt(Mathf.Pow((x - 24) / 11f, 2) * -3f), 2, 2, Hex("#6b3a1f"));
            if (id == "diatang") { p.Px(39, 8, 1, 40, GoldD); p.Ellipse(39, 7, 3.5f, 3.5f, Gold); p.Ellipse(39, 7, 1.5f, 1.5f, GoldD); }
            if (id == "quanam") { p.Px(6, 38, 5, 8, Paper); p.Px(7, 36, 3, 2, Paper); p.Px(8, 31, 1, 5, JadeD); p.Px(6, 32, 2, 1, JadeL); p.Px(9, 31, 2, 1, JadeL); }
            if (id == "thechi") { p.Ellipse(8, 40, 4, 3, Pink); p.Px(8, 37, 1, 2, Pink); p.Px(8, 43, 1, 5, JadeD); }
            if (id == "vanthu") { p.Px(5, 38, 9, 4, Hex("#f6e3b8")); p.Px(5, 38, 2, 4, GoldD); p.Px(12, 38, 2, 4, GoldD); }
            if (id == "phohien" && !rev) { for (int i = 0; i < 16; i++) p.Px(34 + i / 3, 30 + i, 1, 1, WoodD); p.Px(37, 44, 5, 4, Hex("#d9b46a")); }

            return portraitCache[key] = p.ToTexture();
        }

        public static Texture2D Silhouette()
        {
            var p = new Painter(48, 48);
            p.Px(0, 0, 48, 48, Hex("#2a1d33"));
            p.Ellipse(24, 22, 10, 12, Hex("#4a3656"));
            p.Ellipse(24, 50, 22, 16, Hex("#4a3656"));
            return p.ToTexture();
        }

        // ---------- Sen nở trong lúc thiền (open = 0..8 cánh) ----------
        public static Texture2D Bloom(int open)
        {
            var p = new Painter(48, 48);
            float prog = open / 8f;
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - 24) * (x + 0.5f - 24) + (y + 0.5f - 26) * (y + 0.5f - 26)) / 24f;
                    if (d < 1f) p.Px(x, y, 1, 1, A(247, 220, 138, (0.25f + prog * 0.5f) * (1f - d)));
                }
            p.Ellipse(24, 38, 16, 4, JadeD); p.Ellipse(24, 37, 14, 3, Jade);
            for (int i = 0; i < 8; i++)
            {
                int side = i % 2 == 1 ? 1 : -1, k = i / 2;
                bool opened = i < open;
                float ang = opened ? (0.35f + k * 0.33f) : 0.12f;
                float x = 24 + side * Mathf.Sin(ang) * 9, y = 31 - Mathf.Cos(ang) * 8 + k * 0.5f;
                p.Ellipse(x, y, opened ? 3.5f : 2.5f, 6, opened ? (k == 3 ? Hex("#e07a8a") : Pink) : Hex("#e895a8"));
            }
            p.Ellipse(24, 26, 3, 6, open >= 8 ? Hex("#fff0f4") : Pink);
            if (open >= 6) p.Ellipse(24, 31, 2.5f, 1.5f, GoldL);
            return p.ToTexture();
        }

        // ---------- Cảnh mở đầu 240 x 160 ----------
        public static Texture2D TitleBackground()
        {
            var p = new Painter(240, 160);
            p.Vertical(new[] { Hex("#f7d9a8"), Hex("#f6c49a"), Hex("#e9a0a0") }, new[] { 0f, .55f, 1f }, 0, 160);
            for (int y = 0; y < 160; y++)
                for (int x = 0; x < 240; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - 120) * (x + 0.5f - 120) + (y + 0.5f - 70) * (y + 0.5f - 70)) / 70f;
                    if (d < 1f) p.Px(x, y, 1, 1, A(255, 246, 220, d < .3f ? 1f - d * 1.0f : .7f * (1f - d) / .7f));
                }
            for (int x = 0; x < 240; x++) { float h = 22 + Mathf.Sin(x / 19f) * 7 + Mathf.Sin(x / 7f) * 2; p.PxF(x, 100 - h, 1, h, A(214, 150, 160, .55f)); }

            int gx = 120, gy = 98;
            Action<float, float, float> roof = (cx, y, w) =>
            {
                p.PxF(cx - w / 2, y, w, 4, Roof); p.PxF(cx - w / 2 - 3, y + 3, w + 6, 2, RoofL);
                p.PxF(cx - w / 2 - 4, y + 2, 2, 2, Gold); p.PxF(cx + w / 2 + 2, y + 2, 2, 2, Gold); p.PxF(cx - w / 2, y + 5, w, 1, Gold);
            };
            p.Px(gx - 52, gy - 16, 104, 2, GoldD);
            int[][] parts = { new[] { -36, 24, 26 }, new[] { 0, 34, 40 }, new[] { 36, 24, 26 } };
            foreach (var part in parts)
            {
                float cx = gx + part[0], w = part[1], hgt = part[2], top = gy + 18 - hgt;
                p.PxF(cx - w / 2, top + 6, w, hgt - 6, Red); p.PxF(cx - w / 2, top + 6, 3, hgt - 6, RedD); p.PxF(cx + w / 2 - 3, top + 6, 3, hgt - 6, RedD);
                float ar = (hgt - 6) * 0.42f;
                p.Ellipse(cx, gy + 18 - ar, w / 2 - 5, ar, Hex("#3a1d22")); p.PxF(cx - w / 2 + 5, gy + 18 - ar, w - 10, ar, Hex("#3a1d22"));
                roof(cx, top, w + 4);
                if (part[0] == 0) { roof(cx, top - 8, w - 8); p.PxF(cx - 6, top + 8, 12, 5, GoldL); p.PxF(cx - 5, top + 9, 10, 3, Red); }
            }
            for (int y = gy - 10; y < gy + 22; y++)
                for (int x = gx - 16; x < gx + 16; x++)
                {
                    float d = Mathf.Sqrt((x + .5f - gx) * (x + .5f - gx) + (y + .5f - gy - 6) * (y + .5f - gy - 6)) / 16f;
                    if (d < 1f) p.Px(x, y, 1, 1, A(255, 244, 214, .9f * (1f - d)));
                }
            p.Px(0, 116, 240, 44, Water);
            for (int i = 0; i < 18; i++) p.Px((i * 37) % 250 - 5, 120 + (i * 7) % 36, 6, 1, WaterL);
            p.Px(0, 116, 240, 2, WaterD); p.Px(104, 116, 32, 44, A(255, 244, 214, .35f));
            for (int i = 0; i < 9; i++)
            {
                int x = 12 + i * 27 + (i % 2) * 6, y = 128 + (i % 3) * 9;
                if (x > 100 && x < 140) continue;
                p.Ellipse(x, y + 3, 7, 3, JadeD);
                var col = LotusColors[i % 4];
                p.Px(x - 2, y - 4, 4, 5, col); p.Px(x - 4, y - 2, 2, 3, col); p.Px(x + 2, y - 2, 2, 3, col); p.Px(x - 1, y - 5, 2, 1, col);
            }
            return p.ToTexture();
        }

        public static Texture2D Cloud()
        {
            var p = new Painter(40, 12);
            var c = A(255, 250, 240, .9f);
            p.Ellipse(20, 7, 18, 4, c); p.Ellipse(27, 4, 9, 4, c); p.Ellipse(11, 6, 7, 3, c);
            return p.ToTexture();
        }

        // ---------- Hiệu ứng ánh sáng ----------
        public static Texture2D Glow(int size, Color32 inner)
        {
            var p = new Painter(size, size);
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                    if (d > 1f) continue;
                    var k = inner;
                    k.a = (byte)(inner.a * (1f - d) * (1f - d));
                    p.Set(x, y, k);
                }
            var t = p.ToTexture();
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        // Tối dần ra rìa (dùng cho viền màn hình và lúc ngồi thiền)
        public static Texture2D Vignette(int size, Color32 col, float inner, float outer)
        {
            var p = new Painter(size, size);
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                    float t = Mathf.Clamp01((d - inner) / Mathf.Max(0.001f, outer - inner));
                    var k = col; k.a = (byte)(col.a * t);
                    p.Set(x, y, k);
                }
            var tex = p.ToTexture();
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        public static Texture2D Ray(bool brightAtBottom)
        {
            var p = new Painter(8, 64);
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                float a = brightAtBottom ? t : 1f - t;
                for (int x = 0; x < 8; x++) p.Set(x, y, A(255, 236, 190, a));
            }
            var tex = p.ToTexture();
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        public static Texture2D Solid(Color32 c, int w = 2, int h = 2)
        {
            var p = new Painter(w, h);
            p.Px(0, 0, w, h, c);
            return p.ToTexture();
        }

        public static Texture2D Bubble()
        {
            var p = new Painter(8, 8);
            p.Px(0, 0, 7, 6, Paper);
            p.Px(1, 2, 1, 1, Ink); p.Px(3, 2, 1, 1, Ink); p.Px(5, 2, 1, 1, Ink);
            p.Px(1, 6, 2, 1, Paper);
            return p.ToTexture();
        }

        public static Texture2D Shadow()
        {
            var p = new Painter(16, 4);
            p.Ellipse(8, 2, 5, 1.5f, A(0, 0, 0, .18f));
            return p.ToTexture();
        }

        // Đức Phật A Di Đà trên bệ sen (40 x 44, tâm ở (20, 24))
        public static Texture2D Amitabha()
        {
            var p = new Painter(40, 44);
            int cx = 20, cy = 24;
            p.Ellipse(cx, cy - 6, 11, 11, Hex("#f7dc8a", 200));
            p.Ellipse(cx, cy + 10, 11, 13, Hex("#c9563c"));
            p.Px(cx - 1, cy, 2, 12, Hex("#a8432f"));
            p.Px(cx - 3, cy + 6, 6, 3, Hex("#f0c674"));
            p.Ellipse(cx, cy + 15, 13, 4, Pink);
            for (int i = -2; i <= 2; i++) p.Ellipse(cx + i * 5, cy + 13, 3, 4, Hex("#e07a8a"));
            p.Ellipse(cx, cy - 7, 5, 5, Hex("#f0c674"));
            p.Ellipse(cx, cy - 10, 5, 3, Hex("#2f3f73"));
            p.Px(cx - 5, cy - 10, 10, 1, Hex("#2f3f73"));
            p.Ellipse(cx, cy - 13, 2.5f, 2.5f, Hex("#2f3f73"));
            p.Px(cx - 3, cy - 7, 2, 1, Hex("#6b4a2a")); p.Px(cx + 1, cy - 7, 2, 1, Hex("#6b4a2a"));
            p.Px(cx, cy - 9, 1, 1, Hex("#e8706a"));
            return p.ToTexture();
        }
    }
}
