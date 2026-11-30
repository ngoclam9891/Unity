using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChanhDien
{
    /// <summary>
    /// Ve sprite bang code (khong can file anh): tuong Phat, canh sen, ngon lua, hao quang...
    /// Tat ca tu ve, khong dung tai nguyen cua nguoi khac.
    /// </summary>
    public static class SpriteFactory
    {
        public const float PPU = 100f;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static float SS(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static Sprite Make(string key, int w, int h, Vector2 pivot, Func<float, float, Color> f)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = key
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PPU);
            s.name = key;
            cache[key] = s;
            return s;
        }

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);

        public static Sprite White => Make("white", 8, 8, Center, (u, v) => Color.white);
        public static Sprite WhiteBottom => Make("white_bottom", 8, 8, Bottom, (u, v) => Color.white);
        public static Sprite WhiteTop => Make("white_top", 8, 8, Top, (u, v) => Color.white);

        public static Sprite SoftCircle => Make("soft_circle", 128, 128, Center, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), Center) * 2f;
            float a = 1f - SS(0f, 1f, d);
            return new Color(1, 1, 1, a * a);
        });

        public static Sprite Disc => Make("disc", 128, 128, Center, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), Center) * 2f;
            return new Color(1, 1, 1, 1f - SS(0.97f, 1f, d));
        });

        public static Sprite Rays => Make("rays", 256, 256, Center, (u, v) =>
        {
            Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
            float d = p.magnitude;
            float ang = Mathf.Atan2(p.y, p.x);
            float r = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(ang * 18f), 5f);
            float a = r * (1f - SS(0.15f, 1f, d)) * SS(0.05f, 0.25f, d);
            return new Color(1, 1, 1, a);
        });

        /// <summary>Ngon lua hinh giot nuoc, pivot o day.</summary>
        public static Sprite Flame => Make("flame", 64, 128, Bottom, (u, v) =>
        {
            const float cy = 0.24f, r = 0.22f;
            float hw;
            if (v < cy)
            {
                float dy = v - cy;
                float k = r * r - dy * dy;
                hw = k > 0 ? Mathf.Sqrt(k) : 0f;
            }
            else
            {
                float t = Mathf.Clamp01((v - cy) / 0.68f);
                hw = r * Mathf.Pow(1f - t, 1.4f);
            }
            if (hw <= 0.002f) return Color.clear;
            // u theo chieu ngang [0..1], ty le khung 1:2 -> doi sang cung don vi voi v
            float q = Mathf.Abs(u - 0.5f) * 0.5f / hw;
            float a = 1f - SS(0.7f, 1f, q);
            Color core = new Color(1f, 0.97f, 0.8f);
            Color edge = new Color(1f, 0.55f, 0.1f);
            Color c = Color.Lerp(core, edge, SS(0.1f, 0.9f, Mathf.Max(q, v * 0.9f)));
            c.a = a;
            return c;
        });

        /// <summary>Canh sen mau trang-xam (to mau bang SpriteRenderer.color), pivot o day.</summary>
        public static Sprite Petal => Make("petal", 64, 128, Bottom, (u, v) =>
        {
            float hw = 0.46f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.75f))), 0.85f);
            if (hw <= 0.002f) return Color.clear;
            float q = Mathf.Abs(u - 0.5f) / hw;
            float a = 1f - SS(0.85f, 1f, q);
            float val = Mathf.Lerp(0.78f, 1f, v);
            val *= Mathf.Lerp(1f, 0.72f, SS(0.55f, 1f, q));
            val += (1f - SS(0f, 0.07f, Mathf.Abs(u - 0.5f))) * 0.12f * (1f - v);
            val = Mathf.Clamp01(val);
            return new Color(val, val, val, a);
        });

        /// <summary>Lu huong (nua duoi elip), pivot o mep tren.</summary>
        public static Sprite Bowl => Make("bowl", 256, 128, Top, (u, v) =>
        {
            Vector2 p = new Vector2((u - 0.5f) * 2f, v - 1f); // y in [-1,0]
            float k = p.magnitude;
            float a = 1f - SS(0.985f, 1f, k);
            float shade = Mathf.Lerp(0.55f, 1f, 1f - Mathf.Abs(p.x)) * Mathf.Lerp(0.7f, 1f, 1f + p.y);
            // hoa van 2 dai vang
            float band = (Mathf.Abs(p.y + 0.35f) < 0.04f || Mathf.Abs(p.y + 0.12f) < 0.025f) ? 1.25f : 1f;
            Color bronze = new Color(0.72f, 0.48f, 0.2f) * shade * band;
            bronze.a = a;
            return bronze;
        });

        /// <summary>Gradient doc tu mau duoi len mau tren.</summary>
        public static Sprite Gradient(Color bottom, Color top)
        {
            string key = "grad_" + ColorUtility.ToHtmlStringRGBA(bottom) + ColorUtility.ToHtmlStringRGBA(top);
            return Make(key, 2, 256, Center, (u, v) => Color.Lerp(bottom, top, v));
        }

        // ---------------- Tuong Phat ngoi thien ----------------

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Ellipse(Vector2 p, Vector2 c, float rx, float ry)
        {
            Vector2 q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            return (q.magnitude - 1f) * Mathf.Min(rx, ry);
        }

        static float Box(Vector2 p, Vector2 c, float hx, float hy)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - c.x) - hx, Mathf.Abs(p.y - c.y) - hy);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        /// <summary>Tuong Phat ngoi kiet gia (silhouette vang), 512x640, pivot o day.</summary>
        public static Sprite Buddha => Make("buddha", 512, 640, Bottom, (u, v) =>
        {
            Vector2 p = new Vector2((u - 0.5f) * 2f, v * 1.25f);
            const float pix = 2f / 512f;

            float dHead = Circle(p, new Vector2(0, 0.98f), 0.165f);
            float dUsh = Circle(p, new Vector2(0, 1.13f), 0.065f);
            float dEarL = Ellipse(p, new Vector2(-0.165f, 0.94f), 0.04f, 0.11f);
            float dEarR = Ellipse(p, new Vector2(0.165f, 0.94f), 0.04f, 0.11f);
            float dNeck = Box(p, new Vector2(0, 0.8f), 0.075f, 0.06f);
            float dTorso = Ellipse(p, new Vector2(0, 0.52f), 0.32f, 0.28f);
            float dShoulder = Ellipse(p, new Vector2(0, 0.71f), 0.38f, 0.11f);
            float dArmL = Ellipse(p, new Vector2(-0.33f, 0.5f), 0.1f, 0.23f);
            float dArmR = Ellipse(p, new Vector2(0.33f, 0.5f), 0.1f, 0.23f);
            float dLegs = Ellipse(p, new Vector2(0, 0.2f), 0.7f, 0.17f);

            float dUpper = Mathf.Min(Mathf.Min(dTorso, dShoulder), Mathf.Min(dArmL, dArmR));
            float d = Mathf.Min(Mathf.Min(dHead, dUsh), Mathf.Min(Mathf.Min(dEarL, dEarR), dNeck));
            d = Mathf.Min(d, Mathf.Min(dUpper, dLegs));
            d = Mathf.Max(d, 0.04f - p.y); // day phang

            float a = Mathf.Clamp01(0.5f - d / pix);
            if (a <= 0f) return Color.clear;

            Color gold = new Color(1f, 0.8f, 0.36f);
            float shade = 0.78f + 0.3f * (p.y / 1.25f) - 0.12f * p.x;
            float rim = SS(0f, 0.05f, -d);
            Color c = gold * shade * Mathf.Lerp(0.6f, 1f, rim);

            // toc (nhuc ke + vung tren dau) mau dong dam
            bool hair = dUsh < 0f || (dHead < 0f && p.y > 1.05f + 0.02f * Mathf.Cos(p.x * 30f));
            if (hair)
            {
                float curl = Mathf.Sin(p.x * 90f) * Mathf.Sin(p.y * 90f) > 0.5f ? 0.8f : 1f;
                c = new Color(0.55f, 0.37f, 0.14f) * ((0.8f + 0.3f * (p.y - 1f)) * curl);
            }

            float line = 0f;
            const float lw = 0.0065f;
            // nep chan xep bang
            if (Mathf.Abs(dLegs) < lw && dUpper < 0f) line = 1f;
            // ban tay kiet an
            float dHands = Ellipse(p, new Vector2(0, 0.3f), 0.15f, 0.055f);
            if (Mathf.Abs(dHands) < lw) line = 1f;
            if (dHands < 0f) c *= 1.08f;
            // vat ao ca sa cheo
            if (Segment(p, new Vector2(-0.28f, 0.82f), new Vector2(0.24f, 0.34f)) < lw && dUpper < 0f) line = 1f;
            // mat nham (cung duoi)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 e = new Vector2(0.065f * s, 1.0f);
                if (Mathf.Abs((p - e).magnitude - 0.038f) < 0.006f && p.y < e.y - 0.012f) line = 1f;
            }
            // mieng
            Vector2 m = new Vector2(0, 0.925f);
            if (Mathf.Abs((p - m).magnitude - 0.03f) < 0.005f && p.y < m.y - 0.012f) line = 0.8f;
            // bach hao
            if (Circle(p, new Vector2(0, 1.045f), 0.012f) < 0f) line = 0.6f;

            c = Color.Lerp(c, new Color(0.45f, 0.26f, 0.06f), line * 0.75f);
            c.a = a;
            return c;
        });
    }
}
