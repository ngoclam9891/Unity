using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ChanhDien
{
    /// <summary>
    /// Dung toan bo canh chanh dien luc Play (khung doc 9:16 cho TikTok Live) va phan ung voi su kien:
    ///   gift    -> thap huong (qua lon: dai le, hao quang + mua hoa + chuong)
    ///   like    -> canh sen bay len + tieng mo
    ///   follow  -> chuong chua
    ///   share   -> mua hoa sen
    ///   comment -> cau niem Phat bay len truoc tuong
    /// </summary>
    public class ChanhDienController : MonoBehaviour
    {
        [Header("Cau hinh")]
        public int bigGiftDiamonds = 99;
        public int maxIncense = 18;
        public float incenseBurnSeconds = 90f;
        public string plaqueText = "NAM MÔ BỔN SƯ\nTHÍCH CA MÂU NI PHẬT";

        static readonly Color Gold = new Color(1f, 0.82f, 0.38f);
        static readonly Color DeepRed = new Color(0.45f, 0.05f, 0.04f);

        Transform world;
        Transform haloRays, haloGlow, bodyGlow;
        readonly List<Transform> lanterns = new List<Transform>();
        readonly List<(Transform flame, SpriteRenderer glow, float seed)> candles = new List<(Transform, SpriteRenderer, float)>();
        readonly List<IncenseStick> incense = new List<IncenseStick>();
        Vector2 headPos;
        float haloBoost;
        float dustTimer;
        float lastMo;
        AudioSource audioSrc;
        Font font;

        // UI
        Text bannerText, statsText, statusText;
        CanvasGroup bannerGroup;
        readonly Queue<string> bannerQueue = new Queue<string>();
        int totalIncense, totalLikes, totalFollows;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            SetupCamera();
            world = new GameObject("World").transform;
            world.SetParent(transform, false);
            BuildHall();
            BuildUI();
            StartCoroutine(BannerLoop());
        }

        void OnEnable() => TikTokEvents.OnEvent += HandleEvent;
        void OnDisable() => TikTokEvents.OnEvent -= HandleEvent;

        // ------------------------------------------------------------------ dung canh

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.transform.position = new Vector3(0, 0, -10);
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.02f, 0.02f);
        }

        SpriteRenderer Spr(string name, Sprite s, Vector2 pos, Vector2 size, Color c, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.color = c;
            sr.sortingOrder = order;
            Vector2 b = s.bounds.size;
            go.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
            return sr;
        }

        TextMesh WorldText(string name, string text, Vector2 pos, float charSize, Color c, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = order;
            return tm;
        }

        void BuildHall()
        {
            // Nen: tuong go do sam + san
            Spr("Wall", SpriteFactory.Gradient(new Color(0.32f, 0.06f, 0.04f), new Color(0.13f, 0.02f, 0.02f)),
                new Vector2(0, 0.5f), new Vector2(24f, 11f), Color.white, -100);
            Spr("Floor", SpriteFactory.Gradient(new Color(0.08f, 0.03f, 0.02f), new Color(0.22f, 0.08f, 0.04f)),
                new Vector2(0, -4.4f), new Vector2(24f, 2.4f), Color.white, -99);

            // Vom sang vang phia sau tuong
            Spr("WallGlow", SpriteFactory.SoftCircle, new Vector2(0, 1.6f), new Vector2(9f, 9f), new Color(1f, 0.65f, 0.25f, 0.35f), -90);

            // Hoa van ô cua tren tuong
            for (int i = -3; i <= 3; i++)
            for (int j = 0; j < 3; j++)
            {
                if (Mathf.Abs(i) <= 1) continue;
                var p = new Vector2(i * 1.15f, -0.4f + j * 1.3f);
                Spr("Panel", SpriteFactory.White, p, new Vector2(0.9f, 1.1f), new Color(0.24f, 0.04f, 0.03f), -95);
                Spr("PanelIn", SpriteFactory.White, p, new Vector2(0.72f, 0.92f), new Color(0.36f, 0.07f, 0.04f), -94);
                Spr("PanelDot", SpriteFactory.Disc, p, new Vector2(0.28f, 0.28f), new Color(0.75f, 0.5f, 0.2f, 0.5f), -93);
            }

            // Cot do son son thep vang
            foreach (float x in new[] { -2.45f, 2.45f })
            {
                Spr("Pillar", SpriteFactory.White, new Vector2(x, 0), new Vector2(0.5f, 12f), new Color(0.6f, 0.07f, 0.05f), -50);
                Spr("PillarShade", SpriteFactory.White, new Vector2(x + 0.12f, 0), new Vector2(0.14f, 12f), new Color(0.4f, 0.03f, 0.03f), -49);
                Spr("PillarHi", SpriteFactory.White, new Vector2(x - 0.12f, 0), new Vector2(0.06f, 12f), new Color(0.85f, 0.2f, 0.12f), -49);
                for (int k = 0; k < 3; k++)
                    Spr("PillarBand", SpriteFactory.White, new Vector2(x, -3.1f + k * 3.4f), new Vector2(0.58f, 0.12f), Gold, -48);
            }

            // Hoanh phi
            Spr("PlaqueBorder", SpriteFactory.White, new Vector2(0, 4.35f), new Vector2(4.3f, 1.0f), Gold, -47);
            Spr("Plaque", SpriteFactory.White, new Vector2(0, 4.35f), new Vector2(4.1f, 0.84f), DeepRed, -46);
            WorldText("PlaqueText", plaqueText, new Vector2(0, 4.35f), 0.035f, Gold, -45);

            // Long den treo
            foreach (float x in new[] { -1.85f, 1.85f })
                lanterns.Add(BuildLantern(new Vector2(x, 3.85f)));

            // Hao quang
            headPos = new Vector2(0, 2.25f);
            bodyGlow = Spr("BodyGlow", SpriteFactory.SoftCircle, new Vector2(0, 0.9f), new Vector2(5.2f, 5.2f), new Color(1f, 0.75f, 0.3f, 0.55f), -32).transform;
            haloGlow = Spr("HaloGlow", SpriteFactory.SoftCircle, headPos, new Vector2(2.4f, 2.4f), new Color(1f, 0.85f, 0.45f, 0.8f), -31).transform;
            haloRays = Spr("HaloRays", SpriteFactory.Rays, headPos, new Vector2(3.6f, 3.6f), new Color(1f, 0.85f, 0.4f, 0.55f), -30).transform;
            Spr("HaloRing", SpriteFactory.Disc, headPos, new Vector2(1.25f, 1.25f), new Color(1f, 0.9f, 0.55f, 0.35f), -29);

            // Dai sen (hang sau)
            BuildLotusThrone();

            // Tuong Phat: sprite 512x640 => cao 4.4 don vi; dau o 78.4% chieu cao
            float bh = 4.0f, bw = bh * 512f / 640f;
            float baseY = headPos.y - 0.784f * bh;
            Spr("Buddha", SpriteFactory.Buddha, new Vector2(0, baseY), new Vector2(bw, bh), Color.white, -20);

            // Ban tho
            float top = -1.75f;
            Spr("AltarTop", SpriteFactory.White, new Vector2(0, top - 0.06f), new Vector2(4.6f, 0.14f), new Color(0.5f, 0.2f, 0.06f), 0);
            Spr("AltarTrim", SpriteFactory.White, new Vector2(0, top - 0.16f), new Vector2(4.5f, 0.06f), Gold, 1);
            Spr("AltarBody", SpriteFactory.WhiteTop, new Vector2(0, top - 0.19f), new Vector2(4.3f, 2.2f), new Color(0.3f, 0.07f, 0.03f), 0);
            Spr("AltarCloth", SpriteFactory.WhiteTop, new Vector2(0, top - 0.19f), new Vector2(2.6f, 1.6f), new Color(0.95f, 0.7f, 0.15f), 1);
            Spr("AltarClothHem", SpriteFactory.White, new Vector2(0, top - 1.79f), new Vector2(2.6f, 0.08f), new Color(0.75f, 0.12f, 0.06f), 2);
            BuildLotusFlower(new Vector2(0, top - 0.95f), 0.55f, new Color(0.85f, 0.18f, 0.12f), 2);
            Spr("ClothMedal", SpriteFactory.Disc, new Vector2(0, top - 1.05f), new Vector2(0.28f, 0.28f), Gold, 4);

            // Lu huong
            var burner = new GameObject("Burner").transform;
            burner.SetParent(world, false);
            burner.localPosition = new Vector2(0, top + 0.72f);
            Spr("BurnerBowl", SpriteFactory.Bowl, Vector2.zero, new Vector2(1.3f, 0.6f), Color.white, 12, burner);
            Spr("BurnerRim", SpriteFactory.White, new Vector2(0, 0.02f), new Vector2(1.4f, 0.08f), new Color(0.85f, 0.6f, 0.25f), 13, burner);
            Spr("BurnerAsh", SpriteFactory.White, new Vector2(0, 0.07f), new Vector2(1.2f, 0.05f), new Color(0.6f, 0.58f, 0.55f), 8, burner);
            foreach (float fx in new[] { -0.42f, 0f, 0.42f })
                Spr("BurnerFoot", SpriteFactory.WhiteTop, new Vector2(fx, -0.52f), new Vector2(0.1f, 0.2f), new Color(0.55f, 0.36f, 0.14f), 11, burner);
            incenseOrigin = (Vector2)burner.localPosition + new Vector2(0, 0.06f);

            // Den nen
            foreach (float x in new[] { -1.6f, 1.6f }) BuildCandle(new Vector2(x, top));

            // Binh hoa sen
            foreach (float x in new[] { -0.95f, 0.95f }) BuildVase(new Vector2(x, top));

            // Dia trai cay
            foreach (float x in new[] { -2.05f, 2.05f })
            {
                Spr("Plate", SpriteFactory.White, new Vector2(x, top + 0.03f), new Vector2(0.5f, 0.06f), Gold, 4);
                Color[] fruit = { new Color(1f, 0.55f, 0.1f), new Color(0.95f, 0.8f, 0.2f), new Color(0.4f, 0.65f, 0.2f) };
                for (int i = 0; i < 3; i++)
                    Spr("Fruit", SpriteFactory.Disc, new Vector2(x - 0.13f + i * 0.13f, top + 0.15f), new Vector2(0.17f, 0.17f), fruit[i], 5);
                Spr("Fruit", SpriteFactory.Disc, new Vector2(x, top + 0.28f), new Vector2(0.17f, 0.17f), fruit[0], 5);
            }

            // Bo doan (2 tam ngang mo phia truoc)
            Spr("CushionL", SpriteFactory.Disc, new Vector2(-1.2f, -4.3f), new Vector2(1.1f, 0.35f), new Color(0.85f, 0.55f, 0.12f), 20);
            Spr("CushionR", SpriteFactory.Disc, new Vector2(1.2f, -4.3f), new Vector2(1.1f, 0.35f), new Color(0.85f, 0.55f, 0.12f), 20);

            // Lop toi o canh de don sang vao giua
            Spr("VignetteL", SpriteFactory.SoftCircle, new Vector2(-4.5f, 0), new Vector2(5f, 14f), new Color(0, 0, 0, 0.55f), 50);
            Spr("VignetteR", SpriteFactory.SoftCircle, new Vector2(4.5f, 0), new Vector2(5f, 14f), new Color(0, 0, 0, 0.55f), 50);
        }

        Vector2 incenseOrigin;

        Transform BuildLantern(Vector2 hang)
        {
            var root = new GameObject("Lantern").transform;
            root.SetParent(world, false);
            root.localPosition = hang;
            Spr("Cord", SpriteFactory.WhiteTop, Vector2.zero, new Vector2(0.02f, 0.35f), new Color(0.3f, 0.2f, 0.1f), -42, root);
            Spr("Glow", SpriteFactory.SoftCircle, new Vector2(0, -0.75f), new Vector2(1.6f, 1.6f), new Color(1f, 0.4f, 0.15f, 0.45f), -43, root);
            Spr("Body", SpriteFactory.Disc, new Vector2(0, -0.75f), new Vector2(0.75f, 0.62f), new Color(0.9f, 0.12f, 0.08f), -41, root);
            Spr("BodyHi", SpriteFactory.SoftCircle, new Vector2(-0.08f, -0.7f), new Vector2(0.5f, 0.45f), new Color(1f, 0.7f, 0.4f, 0.6f), -40, root);
            Spr("CapTop", SpriteFactory.White, new Vector2(0, -0.42f), new Vector2(0.38f, 0.08f), Gold, -39, root);
            Spr("CapBot", SpriteFactory.White, new Vector2(0, -1.08f), new Vector2(0.38f, 0.08f), Gold, -39, root);
            Spr("Tassel", SpriteFactory.WhiteTop, new Vector2(0, -1.1f), new Vector2(0.1f, 0.4f), new Color(0.95f, 0.2f, 0.1f), -40, root);
            return root;
        }

        void BuildLotusThrone()
        {
            float y = -1.2f;
            // hang sau
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 0.36f;
                var sr = Spr("ThroneBack", SpriteFactory.Petal, new Vector2(x, y + 0.05f), new Vector2(0.55f, 1.0f), new Color(0.95f, 0.65f, 0.25f), -22);
                sr.transform.localRotation = Quaternion.Euler(0, 0, -i * 9f);
            }
            // hang truoc
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 0.42f;
                var sr = Spr("ThroneFront", SpriteFactory.Petal, new Vector2(x, y - 0.2f), new Vector2(0.6f, 0.95f), new Color(1f, 0.78f, 0.35f), -15);
                sr.transform.localRotation = Quaternion.Euler(0, 0, -i * 11f);
            }
            Spr("ThroneBase", SpriteFactory.Disc, new Vector2(0, y - 0.28f), new Vector2(3.2f, 0.35f), new Color(0.75f, 0.48f, 0.15f), -16);
        }

        void BuildLotusFlower(Vector2 pos, float size, Color tint, int order)
        {
            int n = 7;
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0 : (i / (float)(n - 1)) * 2f - 1f;
                var sr = Spr("LotusPetal", SpriteFactory.Petal, pos + new Vector2(t * size * 0.35f, -size * 0.35f),
                    new Vector2(size * 0.42f, size * 0.85f), Color.Lerp(tint, Color.white, 0.25f + 0.25f * (1 - Mathf.Abs(t))),
                    order + (Mathf.Abs(t) < 0.3f ? 1 : 0));
                sr.transform.localRotation = Quaternion.Euler(0, 0, -t * 55f);
            }
        }

        void BuildCandle(Vector2 altarTop)
        {
            Spr("CandleBase", SpriteFactory.White, altarTop + new Vector2(0, 0.04f), new Vector2(0.34f, 0.08f), Gold, 4);
            Spr("Candle", SpriteFactory.WhiteBottom, altarTop + new Vector2(0, 0.08f), new Vector2(0.16f, 0.75f), new Color(0.9f, 0.12f, 0.08f), 5);
            Spr("CandleHi", SpriteFactory.WhiteBottom, altarTop + new Vector2(-0.04f, 0.08f), new Vector2(0.03f, 0.75f), new Color(1f, 0.45f, 0.35f), 6);
            Vector2 tip = altarTop + new Vector2(0, 0.85f);
            var glow = Spr("CandleGlow", SpriteFactory.SoftCircle, tip + new Vector2(0, 0.12f), new Vector2(1.1f, 1.1f), new Color(1f, 0.65f, 0.25f, 0.5f), 6);
            var flame = Spr("Flame", SpriteFactory.Flame, tip, new Vector2(0.14f, 0.3f), Color.white, 7);
            candles.Add((flame.transform, glow, Random.value * 100f));
        }

        void BuildVase(Vector2 altarTop)
        {
            Spr("Vase", SpriteFactory.Disc, altarTop + new Vector2(0, 0.2f), new Vector2(0.3f, 0.4f), new Color(0.2f, 0.45f, 0.55f), 6);
            Spr("VaseNeck", SpriteFactory.WhiteBottom, altarTop + new Vector2(0, 0.32f), new Vector2(0.1f, 0.2f), new Color(0.2f, 0.45f, 0.55f), 6);
            Spr("Stem", SpriteFactory.WhiteBottom, altarTop + new Vector2(0, 0.45f), new Vector2(0.025f, 0.55f), new Color(0.25f, 0.5f, 0.2f), 5);
            Spr("Leaf", SpriteFactory.Disc, altarTop + new Vector2(0.15f, 0.65f), new Vector2(0.3f, 0.12f), new Color(0.25f, 0.55f, 0.25f), 5);
            BuildLotusFlower(altarTop + new Vector2(0, 1.12f), 0.42f, new Color(0.95f, 0.45f, 0.6f), 6);
        }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            var cgo = new GameObject("UI");
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 1f;

            // Banner thong bao
            var panel = new GameObject("Banner", typeof(RectTransform));
            panel.transform.SetParent(cgo.transform, false);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = new Vector2(0, -330);
            prt.sizeDelta = new Vector2(940, 150);
            var img = panel.AddComponent<Image>();
            img.color = new Color(0.25f, 0.03f, 0.02f, 0.82f);
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(3, -3);
            bannerGroup = panel.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerText = MakeText(panel.transform, "BannerText", 44, Gold, TextAnchor.MiddleCenter);
            Stretch(bannerText.rectTransform, 20);

            statsText = MakeText(cgo.transform, "Stats", 34, new Color(1f, 0.9f, 0.7f), TextAnchor.MiddleCenter);
            var srt = statsText.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.anchoredPosition = new Vector2(0, -500);
            srt.sizeDelta = new Vector2(1000, 60);

            statusText = MakeText(cgo.transform, "Status", 26, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerRight);
            var strt = statusText.rectTransform;
            strt.anchorMin = strt.anchorMax = new Vector2(1f, 0f);
            strt.pivot = new Vector2(1f, 0f);
            strt.anchoredPosition = new Vector2(-24, 20);
            strt.sizeDelta = new Vector2(900, 80);
            UpdateStats();
        }

        Text MakeText(Transform parent, string name, int size, Color c, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.8f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        void UpdateStats()
        {
            if (statsText != null)
                statsText.text = $"Hương đã dâng: {totalIncense}   ·   Tâm hoa: {totalLikes}   ·   Phật tử mới: {totalFollows}";
        }

        void Banner(string msg)
        {
            if (bannerQueue.Count < 8) bannerQueue.Enqueue(msg);
        }

        IEnumerator BannerLoop()
        {
            while (true)
            {
                while (bannerQueue.Count == 0) yield return null;
                bannerText.text = bannerQueue.Dequeue();
                float hold = bannerQueue.Count > 2 ? 1.2f : 2.4f;
                for (float t = 0; t < 0.25f; t += Time.deltaTime) { bannerGroup.alpha = t / 0.25f; yield return null; }
                bannerGroup.alpha = 1f;
                yield return new WaitForSeconds(hold);
                for (float t = 0; t < 0.35f; t += Time.deltaTime) { bannerGroup.alpha = 1f - t / 0.35f; yield return null; }
                bannerGroup.alpha = 0f;
            }
        }

        // ------------------------------------------------------------------ hoat canh

        void Update()
        {
            float t = Time.time;
            haloBoost = Mathf.MoveTowards(haloBoost, 0f, Time.deltaTime * 0.4f);

            haloRays.Rotate(0, 0, -6f * Time.deltaTime);
            float pulse = 1f + 0.04f * Mathf.Sin(t * 1.3f) + haloBoost * 0.6f;
            haloRays.localScale = haloRaysBase * pulse;
            haloGlow.localScale = haloGlowBase * (1f + 0.05f * Mathf.Sin(t * 0.9f) + haloBoost);
            bodyGlow.localScale = bodyGlowBase * (1f + haloBoost * 0.35f);

            for (int i = 0; i < lanterns.Count; i++)
                lanterns[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.8f + i * 1.7f) * 3.5f);

            foreach (var c in candles)
            {
                float n = Mathf.PerlinNoise(t * 4f, c.seed);
                c.flame.localScale = new Vector3(flameBase.x * (1f + (n - 0.5f) * 0.15f), flameBase.y * (0.85f + n * 0.35f), 1f);
                var col = c.glow.color;
                col.a = 0.35f + n * 0.25f;
                c.glow.color = col;
            }

            // bui vang lo lung quanh tuong
            dustTimer -= Time.deltaTime;
            if (dustTimer <= 0f)
            {
                dustTimer = 0.25f;
                var p = new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(-1f, 1.5f));
                Fx(SpriteFactory.SoftCircle, p, 0.08f, new Color(1f, 0.9f, 0.5f, 0.7f), -10,
                    new Vector2(0, 0.15f), Vector2.zero, 4f, 0.3f, 0.5f, 1f, 0.6f);
            }

            if (statusText != null) statusText.text = TikTokBridgeClient.Status;
        }

        Vector3 haloRaysBase, haloGlowBase, bodyGlowBase;
        Vector2 flameBase;

        void Start()
        {
            haloRaysBase = haloRays.localScale;
            haloGlowBase = haloGlow.localScale;
            bodyGlowBase = bodyGlow.localScale;
            flameBase = candles.Count > 0 ? (Vector2)candles[0].flame.localScale : Vector2.one;
            Banner("Nam Mô A Di Đà Phật\nKính chúc quý Phật tử an lạc");
        }

        FxMover Fx(Sprite s, Vector2 pos, float size, Color c, int order, Vector2 vel, Vector2 accel, float life,
            float swayAmp = 0f, float swayFreq = 1f, float startScale = 1f, float endScale = 1f, float spin = 0f)
        {
            var sr = Spr("fx", s, pos, new Vector2(size, size * s.bounds.size.y / s.bounds.size.x), c, order);
            sr.transform.localScale = Vector3.one; // FxMover tu dat scale
            var baseScale = size / s.bounds.size.x;
            var m = sr.gameObject.AddComponent<FxMover>();
            m.velocity = vel;
            m.accel = accel;
            m.life = life;
            m.swayAmp = swayAmp;
            m.swayFreq = swayFreq;
            m.startScale = startScale * baseScale;
            m.endScale = endScale * baseScale;
            m.spin = spin;
            m.Begin();
            return m;
        }

        public void SpawnSmoke(Vector2 pos)
        {
            Fx(SpriteFactory.SoftCircle, pos, 0.18f, new Color(0.9f, 0.88f, 0.92f, 0.22f), 25,
                new Vector2(Random.Range(-0.03f, 0.03f), 0.38f), Vector2.zero, 4f, 0.12f, 0.35f, 0.8f, 4f).fadeOutStart = 0.35f;
        }

        // ------------------------------------------------------------------ su kien

        void HandleEvent(TikTokEvent e)
        {
            string name = string.IsNullOrWhiteSpace(e.user) ? "Phật tử" : e.user.Trim();
            int count = Mathf.Max(1, e.count);
            switch (e.type)
            {
                case "gift":
                {
                    bool big = e.diamonds * count >= bigGiftDiamonds;
                    totalIncense += count;
                    for (int i = 0; i < Mathf.Min(count, 3); i++) LightIncense();
                    if (big)
                    {
                        GrandOffering();
                        Banner($"{name} thành tâm dâng {Gift(e)}\nNguyện cầu gia đạo bình an");
                    }
                    else
                    {
                        Banner($"{name} dâng {count} nén tâm hương");
                    }
                    break;
                }
                case "like":
                    totalLikes += count;
                    for (int i = 0; i < Mathf.Min(count, 6); i++) FloatPetal();
                    if (Time.time - lastMo > 0.3f) { lastMo = Time.time; audioSrc.PlayOneShot(AudioFactory.Mo, 0.8f); }
                    break;
                case "follow":
                    totalFollows++;
                    RingBell();
                    Banner($"Hoan hỷ {name} đã theo dõi\nTiếng chuông chùa ngân vang");
                    break;
                case "share":
                    FlowerRain(25);
                    Banner($"{name} chia sẻ Phật pháp\nCông đức vô lượng");
                    break;
                case "comment":
                    string norm = Normalize(e.text);
                    if (norm.Contains("a di da") || norm.Contains("nam mo") || norm.Contains("adida"))
                        FloatText(e.text.Trim());
                    break;
            }
            UpdateStats();
        }

        static string Gift(TikTokEvent e) =>
            (string.IsNullOrEmpty(e.giftName) ? "lễ vật" : e.giftName) + (e.count > 1 ? $" x{e.count}" : "");

        static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var d = s.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            foreach (char ch in d)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString();
        }

        void LightIncense()
        {
            if (incense.Count >= maxIncense)
            {
                var old = incense[0];
                incense.RemoveAt(0);
                if (old != null) Destroy(old.gameObject);
            }
            var go = new GameObject("Incense");
            go.transform.SetParent(world, false);
            go.transform.localPosition = incenseOrigin + new Vector2(Random.Range(-0.45f, 0.45f), 0);
            go.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-7f, 7f));
            var stick = Spr("Stick", SpriteFactory.WhiteBottom, Vector2.zero, new Vector2(0.03f, 1.1f), new Color(0.75f, 0.2f, 0.12f), 9, go.transform);
            var ember = Spr("Ember", SpriteFactory.SoftCircle, new Vector2(0, 1.1f), new Vector2(0.14f, 0.14f), new Color(1f, 0.45f, 0.15f, 1f), 14, go.transform);
            var s = go.AddComponent<IncenseStick>();
            s.Setup(this, stick.transform, ember.transform, 1.1f, incenseBurnSeconds * Random.Range(0.9f, 1.1f));
            incense.Add(s);

            // tia lua khi thap
            for (int i = 0; i < 6; i++)
                Fx(SpriteFactory.SoftCircle, ember.transform.position, 0.06f, new Color(1f, 0.7f, 0.3f), 15,
                    Random.insideUnitCircle * 0.8f + Vector2.up * 0.3f, new Vector2(0, -1f), 0.6f);
        }

        internal void RemoveIncense(IncenseStick s) => incense.Remove(s);

        void FloatPetal()
        {
            var start = new Vector2(Random.Range(1.6f, 2.3f), -4.2f);
            Color c = Color.Lerp(new Color(1f, 0.55f, 0.7f), new Color(1f, 0.85f, 0.5f), Random.value);
            Fx(SpriteFactory.Petal, start, 0.22f, c, 35, new Vector2(Random.Range(-0.25f, 0.05f), Random.Range(1.1f, 1.6f)),
                Vector2.zero, 2.6f, 0.2f, 0.8f, 0.6f, 1.2f, Random.Range(-60f, 60f));
        }

        void FlowerRain(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = new Vector2(Random.Range(-2.8f, 2.8f), Random.Range(5.2f, 7.5f));
                Color c = Color.Lerp(new Color(1f, 0.55f, 0.7f), Color.white, Random.value * 0.5f);
                Fx(SpriteFactory.Petal, p, Random.Range(0.18f, 0.3f), c, 36, new Vector2(0, Random.Range(-0.9f, -0.6f)),
                    Vector2.zero, 9f, 0.35f, Random.Range(0.3f, 0.6f), 1f, 1f, Random.Range(-90f, 90f)).fadeOutStart = 0.8f;
            }
        }

        void GrandOffering()
        {
            haloBoost = 1f;
            RingBell();
            FlowerRain(40);
            for (int i = 0; i < 36; i++)
            {
                float a = i / 36f * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Fx(SpriteFactory.SoftCircle, headPos, 0.18f, new Color(1f, 0.85f, 0.4f), -12, dir * 2.2f, -dir * 1.2f, 1.6f, 0f, 1f, 1f, 0.3f);
            }
        }

        void RingBell()
        {
            audioSrc.PlayOneShot(AudioFactory.Bell, 0.9f);
            haloBoost = Mathf.Max(haloBoost, 0.4f);
            // song am lan toa
            for (int i = 0; i < 3; i++)
            {
                var m = Fx(SpriteFactory.SoftCircle, headPos, 1f, new Color(1f, 0.85f, 0.5f, 0.25f), -33, Vector2.zero, Vector2.zero,
                    2.5f + i * 0.5f, 0f, 1f, 0.5f, 7f + i * 1.5f);
                m.fadeIn = 0.05f;
                m.fadeOutStart = 0.1f;
                m.Begin();
            }
        }

        void FloatText(string text)
        {
            if (text.Length > 40) text = text.Substring(0, 40);
            var tm = WorldText("Chant", text, new Vector2(Random.Range(-1f, 1f), -0.5f), 0.03f, new Color(1f, 0.92f, 0.6f), 40);
            var m = tm.gameObject.AddComponent<FxMover>();
            m.velocity = new Vector2(0, 0.6f);
            m.life = 4f;
            m.swayAmp = 0.1f;
            m.swayFreq = 0.4f;
            m.startScale = 0.9f;
            m.endScale = 1.15f;
            m.fadeIn = 0.4f;
            m.Begin();
        }
    }
}
