using UnityEngine;

namespace ChanhDien
{
    /// <summary>Hat hieu ung don gian (khoi huong, canh hoa, tia sang, chu bay) - khong can ParticleSystem/material.</summary>
    public class FxMover : MonoBehaviour
    {
        public Vector2 velocity;
        public Vector2 accel;
        public float life = 2f;
        public float spin;
        public float swayAmp;
        public float swayFreq = 1f;
        public float startScale = 1f;
        public float endScale = 1f;
        public float fadeIn = 0.15f;
        public float fadeOutStart = 0.6f;

        float t;
        float phase;
        SpriteRenderer sr;
        TextMesh tm;
        Color baseColor;
        bool inited;

        /// <summary>Goi ngay sau khi dat thong so de frame dau tien khong bi nhay.</summary>
        public void Begin()
        {
            if (!inited) Init();
            Apply(0f);
        }

        void Init()
        {
            inited = true;
            phase = Random.value * 10f;
            sr = GetComponent<SpriteRenderer>();
            tm = GetComponent<TextMesh>();
            baseColor = sr != null ? sr.color : tm != null ? tm.color : Color.white;
            transform.localScale = Vector3.one * startScale;
        }

        void Update()
        {
            if (!inited) Init();
            float dt = Time.deltaTime;
            t += dt;
            if (t >= life) { Destroy(gameObject); return; }

            velocity += accel * dt;
            Vector3 pos = transform.position;
            pos += (Vector3)(velocity * dt);
            pos.x += Mathf.Cos(t * swayFreq * 2f * Mathf.PI + phase) * swayAmp * swayFreq * 2f * Mathf.PI * dt;
            transform.position = pos;
            if (spin != 0f) transform.Rotate(0, 0, spin * dt);

            Apply(t / life);
        }

        void Apply(float k)
        {
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, k);
            float a = Mathf.Min(1f, fadeIn > 0 ? t / fadeIn : 1f) * (1f - Mathf.Clamp01((k - fadeOutStart) / (1f - fadeOutStart)));
            Color c = baseColor;
            c.a *= a;
            if (sr != null) sr.color = c;
            else if (tm != null) tm.color = c;
        }
    }
}
