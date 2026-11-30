using UnityEngine;

namespace ChanhDien
{
    /// <summary>Nen huong chay ngan dan, dau do lap loe va toa khoi.</summary>
    public class IncenseStick : MonoBehaviour
    {
        ChanhDienController owner;
        Transform stick, ember;
        SpriteRenderer stickSr, emberSr;
        float fullLen, burnTime, t, smokeTimer, seed;
        Vector3 stickScale, emberScale;

        public void Setup(ChanhDienController owner, Transform stick, Transform ember, float length, float burnTime)
        {
            this.owner = owner;
            this.stick = stick;
            this.ember = ember;
            fullLen = length;
            this.burnTime = burnTime;
            stickScale = stick.localScale;
            emberScale = ember.localScale;
            stickSr = stick.GetComponent<SpriteRenderer>();
            emberSr = ember.GetComponent<SpriteRenderer>();
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (owner == null) return;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / burnTime);
            float len = fullLen * (1f - 0.85f * k);
            stick.localScale = new Vector3(stickScale.x, stickScale.y * len / fullLen, 1f);
            ember.localPosition = new Vector3(0, len, 0);

            float n = Mathf.PerlinNoise(Time.time * 3f, seed);
            ember.localScale = emberScale * (0.8f + n * 0.5f);

            smokeTimer -= Time.deltaTime;
            if (smokeTimer <= 0f && k < 1f)
            {
                smokeTimer = Random.Range(0.18f, 0.32f);
                owner.SpawnSmoke(ember.position);
            }

            if (k >= 1f)
            {
                // tat dan roi bien mat
                float f = Mathf.Clamp01(1f - (t - burnTime) / 2f);
                SetAlpha(emberSr, f);
                SetAlpha(stickSr, f);
                if (f <= 0f)
                {
                    owner.RemoveIncense(this);
                    Destroy(gameObject);
                }
            }
        }

        static void SetAlpha(SpriteRenderer sr, float a)
        {
            var c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }
}
