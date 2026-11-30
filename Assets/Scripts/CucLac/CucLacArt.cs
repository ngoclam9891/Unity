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
                    Set(xx, yy, c);
                }
            }
        }

        void Set(int x, int y, Color32 c)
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

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            int x0 = Mathf.FloorToInt(cx - rx), x1 = Mathf.CeilToInt(cx + rx);
            int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Px(x, y, 1, 1, c);
                }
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

        static readonly Color32 Ink = Hex("#2b1d2e"), Gold = Hex("#e8b84a"), GoldL = Hex("#f7dc8a"), GoldD = Hex("#b8862b"),
            GoldEdge = Hex("#d9a63c"), Jade = Hex("#5fae7a"), JadeD = Hex("#3f8a5c"), JadeL = Hex("#86c995"),
            Water = Hex("#5cc6c9"), WaterD = Hex("#3a9fae"), WaterL = Hex("#b4f0ea"), Red = Hex("#b8423a"), RedD = Hex("#7d2a28"),
            Brick = Hex("#5a1d1c"), Wood = Hex("#8a5a3b"), WoodD = Hex("#5e3b26"), Stone = Hex("#e3d8bf"), StoneD = Hex("#bfae8c"),
            Roof = Hex("#3d6b6e"), RoofL = Hex("#5d8f8f"), Paper = Hex("#fff7ea"), Pink = Hex("#f2a2b8"), FloorC = Hex("#f0c25a");

        static readonly Color32[] Jewels = { Hex("#e8b84a"), Hex("#d7e2f0"), Hex("#7fd0c8"), Hex("#e07a8a"), Hex("#a58ae6"), Hex("#f4f4f4"), Hex("#6fc28a") };
        static readonly Color32[] LotusColors = { Hex("#7fb2f0"), Hex("#f3d36b"), Hex("#e8706a"), Hex("#fff7ea") };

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

        static void LotusTile(Painter p, int X, int Y, int h)
        {
            WaterTile(p, X, Y, h);
            p.Ellipse(X + 8, Y + 10, 6, 4, JadeD);
            p.Px(X + 8, Y + 7, 1, 4, Water);
            Color32 col = LotusColors[h % 4];
            p.Px(X + 6, Y + 4, 4, 5, col); p.Px(X + 4, Y + 6, 2, 3, col); p.Px(X + 10, Y + 6, 2, 3, col); p.Px(X + 7, Y + 3, 2, 1, col);
            p.Px(X + 7, Y + 6, 2, 2, GoldL);
        }

        static void Tree(Painter p, int X, int Y, int h)
        {
            Grass(p, X, Y, h);
            p.Ellipse(X + 8, Y + 15, 6, 2, new Color32(0, 0, 0, 46));
            p.Px(X + 7, Y + 10, 3, 5, WoodD);
            p.Ellipse(X + 8, Y + 7, 6.5f, 6.5f, Jewels[h % Jewels.Length]);
            p.Px(X + 5, Y + 3, 2, 2, new Color32(255, 255, 255, 140)); p.Px(X + 9, Y + 6, 1, 1, new Color32(255, 255, 255, 140));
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
            p.Ellipse(X + 8, Y + 11, 7, 3.5f, new Color32(0, 0, 0, 50));
            p.Ellipse(X + 8, Y + 9, 7, 4.5f, Hex("#c0582f"));
            p.Ellipse(X + 8, Y + 8, 5, 2.5f, Hex("#e07a4a"));
            p.Px(X + 7, Y + 8, 2, 1, GoldL);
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
            p.Ellipse(X + 8, Y + 15, 5, 1.5f, new Color32(0, 0, 0, 50));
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
                case 'o': LotusTile(p, X, Y, h); break;
                case 'T': Tree(p, X, Y, h); break;
                case '#': OuterWall(p, X, Y); break;
                case 'W': PalaceWall(p, X, Y); break;
                case 'F': case 'A': Floor(p, X, Y); break;
                case 'g': Gate(p, X, Y, gateOpen); break;
                case 'P': HallWall(p, X, Y); break;
                case 'C': Cushion(p, X, Y, h); break;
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

        // ---------- Characters ----------
        static readonly string[] Base =
        {
            "................",
            "......kkkk......",
            ".....khhhhk.....",
            "....khhhhhhk....",
            "....kssssssk....",
            "....ksessesk....",
            "....kssssssk....",
            ".....kssssk.....",
            "....krrrrrrk....",
            "...krrrrrrrrk...",
            "...ksrrrrrrsk...",
            "...krrRRRRrrk...",
            "....krrrrrrk....",
            "....krRrrRrk....",
            ".....kk..kk.....",
            "................",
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
            if (dir == 1) { r[4] = r[5] = r[6] = "....khhhhhhk...."; }
            if (dir == 2) { r[5] = "....kesssssk...."; r[10] = "...ksrrrrrrrk..."; }
            if (dir == 3) { r[5] = "....ksssssek...."; r[10] = "...krrrrrrrsk..."; }
            if (frame == 1) r[14] = "....kk...kk.....";
            if (frame == 2) r[14] = ".....kk...kk....";
            return r;
        }

        static Texture2D MakeSprite(string[] rows, Dictionary<char, Color32> pal, bool halo, Action<Painter> extra)
        {
            var p = new Painter(16, 16);
            if (halo) p.Ellipse(8, 5, 6, 6, Hex("#f7dc8a", 153));
            for (int y = 0; y < 16; y++)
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
                { 'k', Ink }, { 'e', Ink }, { 's', Hex(skin) }, { 'h', Hex(hair) }, { 'r', Hex(robe) }, { 'R', Hex(robeShade) },
            };
        }

        static void Staff(Painter p) { p.Px(13, 3, 1, 12, GoldD); p.Px(12, 2, 3, 2, Gold); }
        static void Broom(Painter p) { p.Px(13, 4, 1, 9, WoodD); p.Px(12, 12, 3, 3, Hex("#d9b46a")); }
        static void Vase(Painter p) { p.Px(12, 9, 2, 3, Paper); p.Px(12, 7, 1, 2, JadeD); }
        static void LotusHand(Painter p) { p.Px(12, 8, 3, 2, Pink); p.Px(13, 10, 1, 3, JadeD); }
        static void Scroll(Painter p) { p.Px(11, 9, 4, 2, Hex("#f6e3b8")); p.Px(11, 9, 1, 2, GoldD); }

        // Trả về [hướng][khung hình]
        public static Texture2D[][] Character(string id)
        {
            Dictionary<char, Color32> pal;
            bool halo = true;
            Action<Painter> extra = null;
            switch (id)
            {
                case "diatang": pal = Pal("#efc49a", "#e2b48a", "#b8423a", "#8e2f2a"); extra = Staff; break;
                case "quanam": pal = Pal("#f6d6b6", "#fff7ea", "#fff7ea", "#d9d2c4"); extra = Vase; break;
                case "thechi": pal = Pal("#efc49a", "#ece6da", "#e8b84a", "#b8862b"); extra = LotusHand; break;
                case "vanthu": pal = Pal("#f1c9a0", "#e8bd94", "#c98a4a", "#9a6634"); extra = Scroll; break;
                case "dilac": pal = Pal("#f0c29a", "#e8b890", "#f0a640", "#c47a22"); break;
                case "phohien": pal = Pal("#efc49a", "#3a2a2a", "#8a9d78", "#647654"); extra = Broom; break;
                default: pal = Pal("#f1c9a0", "#3a2a2a", "#6a8fc7", "#4c6ea3"); halo = false; break;
            }
            var result = new Texture2D[4][];
            for (int d = 0; d < 4; d++)
            {
                result[d] = new Texture2D[3];
                for (int f = 0; f < 3; f++)
                    result[d][f] = MakeSprite(Variant(d, f), pal, halo && d != 1, d == 1 ? null : extra);
            }
            return result;
        }

        public static Texture2D BirdSprite(int kind)
        {
            string[] body = { "#fff7ea", "#5fc4b4", "#f3d36b" };
            string[] beak = { "#f0a640", "#f0a640", "#e8706a" };
            var pal = new Dictionary<char, Color32> { { 'k', Ink }, { 'b', Ink }, { 'w', Hex(body[kind % 3]) }, { 'o', Hex(beak[kind % 3]) } };
            return MakeSprite(Bird, pal, false, null);
        }

        // Đức Phật A Di Đà trên bệ sen (40 x 44, tâm ở (20, 24))
        public static Texture2D Amitabha()
        {
            var p = new Painter(40, 44);
            int cx = 20, cy = 24;
            p.Ellipse(cx, cy - 6, 11, 11, Hex("#f7dc8a", 190));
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
                    p.Px(x, y, 1, 1, k);
                }
            return p.ToTexture();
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
            p.Ellipse(8, 2, 5, 1.5f, new Color32(0, 0, 0, 46));
            return p.ToTexture();
        }
    }
}
