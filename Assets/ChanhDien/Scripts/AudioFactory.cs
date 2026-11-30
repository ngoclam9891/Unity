using UnityEngine;

namespace ChanhDien
{
    /// <summary>Tong hop am thanh bang code: chuong chua va mo go.</summary>
    public static class AudioFactory
    {
        const int Rate = 44100;
        static AudioClip bell, mo;

        public static AudioClip Bell
        {
            get
            {
                if (bell != null) return bell;
                float len = 5f;
                int n = (int)(Rate * len);
                var data = new float[n];
                // cac hoa am khong dieu hoa cua chuong dong
                float f0 = 196f;
                float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.74f, 3.76f, 5.1f };
                float[] amp = { 0.35f, 0.5f, 0.25f, 0.2f, 0.18f, 0.12f, 0.08f, 0.05f };
                float[] decay = { 0.35f, 0.6f, 0.9f, 1.1f, 1.4f, 2.2f, 3f, 4.5f };
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate;
                    float s = 0f;
                    for (int h = 0; h < ratio.Length; h++)
                    {
                        float beat = 1f + 0.15f * Mathf.Sin(2f * Mathf.PI * (0.8f + h * 0.3f) * t);
                        s += amp[h] * beat * Mathf.Exp(-decay[h] * t) * Mathf.Sin(2f * Mathf.PI * f0 * ratio[h] * t);
                    }
                    float attack = Mathf.Clamp01(t / 0.004f);
                    data[i] = s * attack * 0.6f;
                }
                bell = AudioClip.Create("bell", n, 1, Rate, false);
                bell.SetData(data, 0);
                return bell;
            }
        }

        public static AudioClip Mo
        {
            get
            {
                if (mo != null) return mo;
                int n = (int)(Rate * 0.25f);
                var data = new float[n];
                var rng = new System.Random(7);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate;
                    float body = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-28f * t)
                               + 0.5f * Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-45f * t);
                    float click = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-400f * t);
                    data[i] = (body * 0.7f + click * 0.4f) * 0.6f;
                }
                mo = AudioClip.Create("mo", n, 1, Rate, false);
                mo.SetData(data, 0);
                return mo;
            }
        }
    }
}
