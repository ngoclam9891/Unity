// Cõi Tây Phương Cực Lạc — phần chạy chính của game.
// Bấm Play trong Unity là game tự dựng lên (xem CucLacBootstrap.cs).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CucLac
{
    public class Step
    {
        public string who, text;
        public List<Option> opts;
        public Action fn;
        public string portraitId;   // chân dung riêng cho câu này (vd. lúc hiện thân Bồ Tát)
        public bool flash;
    }

    public class Option
    {
        public string label;
        public List<Step> then;
        public Option(string l, List<Step> t) { label = l; then = t; }
    }

    public class Npc
    {
        public string id, name;
        public int x, y, dir;
        public int birdKind = -1;
        public Func<List<Step>> talk;
        public Func<bool> shine;
        public SpriteRenderer sr, halo;
        public Sprite[][] sprites;
    }

    class Fish
    {
        public Vector2 pos;
        public float angle;
        public SpriteRenderer sr;
    }

    public class CucLacGame : MonoBehaviour
    {
        const int NEED = 5;
        const float PPU = 16f;
        const float SPEED = 5.5f;
        static readonly string[] LotusKeys = { "nghephap", "quanam", "thechi", "vanthu", "dilac", "phohien" };
        static readonly int[] DX = { 0, 0, -1, 1 };
        static readonly int[] DY = { 1, -1, 0, 0 };
        static readonly int[] OPP = { 1, 0, 3, 2 };
        static readonly Vector3 Origin = new Vector3(100f, 0f, 0f);

        struct Lesson
        {
            public string key, portrait, who, title, quote;
            public Lesson(string k, string p, string w, string t, string q) { key = k; portrait = p; who = w; title = t; quote = q; }
        }

        static readonly Lesson[] Lessons =
        {
            new Lesson("nghephap", "player", "Đạo tràng", "Nghe pháp", "Ngồi yên mà nghe. Pháp không ở đâu xa."),
            new Lesson("quanam", "quanam", "Quán Thế Âm Bồ Tát · Vườn sen", "Lắng nghe", "Quay lại nghe chính cái nghe. Lắng nghe trọn vẹn đã là từ bi."),
            new Lesson("thechi", "thechi", "Đại Thế Chí Bồ Tát · Ao thất bảo", "Nhiếp tâm", "Gom sáu căn về một, niệm niệm nối nhau trong sáng."),
            new Lesson("vanthu", "vanthu", "Văn Thù Bồ Tát · Thư viện kinh", "Trí tuệ", "Kinh là ngón tay chỉ mặt trăng. Hãy nhìn mặt trăng."),
            new Lesson("dilac", "dilac", "Di Lặc Bồ Tát · Vườn cây báu", "Buông xả", "Gánh ấy vốn không có thật, chỉ là con cứ nắm chặt."),
            new Lesson("phohien", "phohien", "Phổ Hiền Bồ Tát · Hành lang", "Hạnh nguyện", "Quét lá biết quét lá. Hạnh nguyện lớn làm từ việc nhỏ."),
        };

        // Ai nói câu nào thì hiện chân dung nào. Dấu * nghĩa là đã hiện thân Bồ Tát.
        static readonly Dictionary<string, string> Speaker = new Dictionary<string, string>
        {
            { "Địa Tạng Bồ Tát", "diatang*" }, { "Người mẹ hiền", "quanam" }, { "Quán Thế Âm Bồ Tát", "quanam*" },
            { "Vị lão trượng", "thechi" }, { "Đại Thế Chí Bồ Tát", "thechi*" }, { "Chú tiểu", "vanthu" }, { "Văn Thù Bồ Tát", "vanthu*" },
            { "Ông bụng to", "dilac" }, { "Di Lặc Bồ Tát", "dilac*" }, { "Người quét lá", "phohien" }, { "Phổ Hiền Bồ Tát", "phohien*" },
            { "Đức Phật A Di Đà", "amida*" }, { "Chim Ca lăng tần già", "bird0" }, { "Chim Khổng tước", "bird1" }, { "Chim Anh vũ", "bird2" },
        };

        // ---------- Trạng thái ----------
        readonly HashSet<string> flags = new HashSet<string>();
        bool gateOpen, ended;
        int px = MapData.StartX, py = MapData.StartY, pdir = 1, pstep;
        float pfx, pfy, psx, psy, pprog;
        bool pmoving;
        int lastDir = -1;

        bool titleOpen = true, hallOpen, mirrorOpen, bookOpen;
        float mirrorTime, medit, burst;
        int sitX, sitY;
        string zoneName = "", zoneShow = "";
        float zoneTimer, toastTimer;
        string toastText = "";

        // Hội thoại
        readonly List<Step> queue = new List<Step>();
        Step cur;
        float shown, flashTime;
        int sel;
        Texture2D curPortrait;
        Action onDialogEnd;
        bool DialogOpen => cur != null;

        // Đối tượng trong cảnh
        Camera cam;
        Material spriteMat;
        Texture2D mapTex;
        Painter mapPainter;
        SpriteRenderer playerSr, playerHalo, bubbleSr, shadowSr, buddhaSr, glowSr;
        Sprite[][] playerSprites;
        Sprite seatSprite, glowSprite;
        readonly List<Npc> npcs = new List<Npc>();
        readonly List<SpriteRenderer> petals = new List<SpriteRenderer>();
        readonly List<Vector3> petalData = new List<Vector3>();
        readonly List<Fish> fish = new List<Fish>();
        readonly List<SpriteRenderer> lotusFlowers = new List<SpriteRenderer>();
        readonly List<Vector3Int> lotusTiles = new List<Vector3Int>();
        readonly List<SpriteRenderer> smoke = new List<SpriteRenderer>();
        readonly SpriteRenderer[] candles = new SpriteRenderer[2];
        int petalBoost = 1;
        Texture2D[] bloomTex;
        Texture2D titleBg, cloudTex, rayDown, rayUp, vignetteTex, darkTex, haloTex, silhouetteTex;
        readonly Vector4[] motes = new Vector4[16];
        readonly Vector3[] clouds = new Vector3[6];
        float flyerX = -1f, flyerY, nextFlyer = 8f;

        // Âm thanh
        AudioSource ambient, dharma;
        AudioClip[] chimes;
        AudioClip bellClip;
        bool musicOn = true;
        float nextChime;
        int curTrack = -1, loadingTrack = -1;
        string audioStatus = "";
        float listened;
        int birdLine;

        // ---------- Khởi động ----------
        void Start()
        {
            pfx = psx = px; pfy = psy = py;
            Load();
            SetupCamera();
            var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlit != null) spriteMat = new Material(unlit);

            mapPainter = Art.PaintMap(gateOpen);
            mapTex = mapPainter.ToTexture();
            var mapSr = MakeRenderer("Ban do", Sprite.Create(mapTex, new Rect(0, 0, mapTex.width, mapTex.height), new Vector2(0, 1), PPU), 0);
            mapSr.transform.position = Origin;

            var glowTex = Art.Glow(64, Art.Hex("#fff4d6", 230));
            glowSprite = Sprite.Create(glowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), PPU);
            glowSr = MakeRenderer("Hao quang", glowSprite, 5);
            glowSr.transform.position = Origin + new Vector3(17f, -1.75f, 0f);
            var buddhaTex = Art.Amitabha();
            buddhaSr = MakeRenderer("A Di Da", Sprite.Create(buddhaTex, new Rect(0, 0, 40, 44), new Vector2(0.5f, 1f - 24f / 44f), PPU), 125);
            buddhaSr.transform.position = Origin + new Vector3(17f, -1.75f, 0f);
            buddhaSr.enabled = gateOpen;

            playerSprites = ToSprites(Art.Character("player"));
            seatSprite = Sprite.Create(Art.SeatedPlayer(), new Rect(0, 0, 16, 24), new Vector2(0, 1), PPU);
            playerSr = MakeRenderer("Nguoi choi", playerSprites[pdir][0], 100);
            playerHalo = MakeRenderer("Hao quang nguoi choi", glowSprite, 99);
            var sh = Art.Shadow();
            shadowSr = MakeRenderer("Bong", Sprite.Create(sh, new Rect(0, 0, 16, 4), new Vector2(0, 1), PPU), 98);
            var bt = Art.Bubble();
            bubbleSr = MakeRenderer("Bong bong", Sprite.Create(bt, new Rect(0, 0, 8, 8), new Vector2(0, 1), PPU), 950);

            BuildNpcs();
            foreach (var n in npcs)
            {
                if (n.birdKind >= 0)
                {
                    var t = Art.BirdSprite(n.birdKind);
                    n.sr = MakeRenderer(n.id, Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(0, 1), PPU), 100 + n.y * 10);
                    n.sr.transform.position = Origin + new Vector3(n.x, -n.y + 3f / PPU, 0f);
                }
                else
                {
                    n.sprites = ToSprites(Art.Character(n.id));
                    n.sr = MakeRenderer(n.id, n.sprites[n.dir][0], 100 + n.y * 10);
                    n.halo = MakeRenderer(n.id + " hao quang", glowSprite, 99 + n.y * 10);
                    n.halo.transform.localScale = Vector3.one * 0.36f;
                }
            }

            BuildAmbientLife();
            BuildOverlays();
            SetupAudio();
            UpdatePlayerVisual();
            UpdateCamera();
        }

        void BuildAmbientLife()
        {
            var petalCols = new[] { Art.Hex("#fff7ea"), Art.Hex("#f2a2b8"), Art.Hex("#f7dc8a") };
            for (int i = 0; i < 60; i++)
            {
                var t = Art.Solid(petalCols[i % 3], 2, 1);
                petals.Add(MakeRenderer("Hoa roi", Sprite.Create(t, new Rect(0, 0, 2, 1), new Vector2(0.5f, 0.5f), PPU), 900));
                petalData.Add(new Vector3(UnityEngine.Random.value, UnityEngine.Random.value, 0.4f + UnityEngine.Random.value * 0.5f));
            }
            petalBoost = ended ? 2 : 1;

            // Hoa sen đung đưa trên mặt ao
            var flowerSprites = new Sprite[4];
            for (int i = 0; i < 4; i++) flowerSprites[i] = Sprite.Create(Art.LotusFlower(i), new Rect(0, 0, 16, 16), new Vector2(0, 1), PPU);
            for (int y = 0; y < MapData.H; y++)
                for (int x = 0; x < MapData.W; x++)
                    if (MapData.At(x, y) == 'o')
                    {
                        int h = Art.Hash(x, y);
                        lotusFlowers.Add(MakeRenderer("Sen", flowerSprites[h % 4], 2));
                        lotusTiles.Add(new Vector3Int(x, y, h));
                    }

            // Cá vàng trong hai ao
            var orange = Sprite.Create(Art.Fish(true), new Rect(0, 0, 3, 2), new Vector2(0.5f, 0.5f), PPU);
            var white = Sprite.Create(Art.Fish(false), new Rect(0, 0, 3, 2), new Vector2(0.5f, 0.5f), PPU);
            RectInt[] ponds = { new RectInt(2, 7, 6, 5), new RectInt(24, 7, 6, 5) };
            foreach (var pond in ponds)
                for (int i = 0; i < 4; i++)
                {
                    var f = new Fish
                    {
                        pos = new Vector2(pond.x + 0.5f + UnityEngine.Random.value * (pond.width - 1), pond.y + 0.5f + UnityEngine.Random.value * (pond.height - 1)),
                        angle = UnityEngine.Random.value * 6.28f,
                    };
                    f.sr = MakeRenderer("Ca", i % 2 == 0 ? orange : white, 1);
                    fish.Add(f);
                }

            // Khói hương và hai ngọn nến trên bàn thờ Đạo tràng
            var smokeSprite = Sprite.Create(Art.Solid(Art.Hex("#f0ebe6"), 1, 1), new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PPU);
            for (int i = 0; i < 10; i++) smoke.Add(MakeRenderer("Khoi huong", smokeSprite, 115));
            for (int i = 0; i < 2; i++) candles[i] = MakeRenderer("Nen", glowSprite, 114);

            for (int i = 0; i < motes.Length; i++) motes[i] = new Vector4(UnityEngine.Random.value, UnityEngine.Random.value, 0.02f + UnityEngine.Random.value * 0.03f, UnityEngine.Random.value * 6.28f);
            for (int i = 0; i < clouds.Length; i++) clouds[i] = new Vector3(i / 6f + UnityEngine.Random.value * 0.1f, 0.06f + UnityEngine.Random.value * 0.25f, 0.01f + UnityEngine.Random.value * 0.015f);
        }

        void BuildOverlays()
        {
            bloomTex = new Texture2D[9];
            for (int i = 0; i <= 8; i++) bloomTex[i] = Art.Bloom(i);
            titleBg = Art.TitleBackground();
            cloudTex = Art.Cloud();
            rayDown = Art.Ray(false);
            rayUp = Art.Ray(true);
            vignetteTex = Art.Vignette(64, Art.Hex("#1b1322", 90), 0.55f, 1.0f);
            darkTex = Art.Vignette(128, Art.Hex("#120a1a", 200), 0.12f, 0.75f);
            haloTex = Art.Glow(64, Art.Hex("#f7dc8a", 255));
            silhouetteTex = Art.Silhouette();
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Art.Hex("#1b1322");
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        SpriteRenderer MakeRenderer(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            return sr;
        }

        static Sprite[][] ToSprites(Texture2D[][] tex)
        {
            var s = new Sprite[tex.Length][];
            for (int d = 0; d < tex.Length; d++)
            {
                s[d] = new Sprite[tex[d].Length];
                for (int f = 0; f < tex[d].Length; f++)
                    s[d][f] = Sprite.Create(tex[d][f], new Rect(0, 0, tex[d][f].width, tex[d][f].height), new Vector2(0, 1), PPU);
            }
            return s;
        }

        // ---------- Lưu tiến trình ----------
        const string P = "cuclac_";

        void Load()
        {
            flags.Clear();
            foreach (var k in PlayerPrefs.GetString(P + "flags", "").Split(','))
                if (!string.IsNullOrEmpty(k)) flags.Add(k);
            gateOpen = PlayerPrefs.GetInt(P + "gate", 0) == 1;
            ended = PlayerPrefs.GetInt(P + "ended", 0) == 1;
            if (PlayerPrefs.HasKey(P + "px"))
            {
                px = PlayerPrefs.GetInt(P + "px");
                py = PlayerPrefs.GetInt(P + "py");
                if (!WalkableTile(px, py)) { px = MapData.StartX; py = MapData.StartY; }
                pfx = psx = px; pfy = psy = py;
            }
        }

        void Save()
        {
            PlayerPrefs.SetString(P + "flags", string.Join(",", flags));
            PlayerPrefs.SetInt(P + "gate", gateOpen ? 1 : 0);
            PlayerPrefs.SetInt(P + "ended", ended ? 1 : 0);
            PlayerPrefs.SetInt(P + "px", px);
            PlayerPrefs.SetInt(P + "py", py);
            PlayerPrefs.Save();
        }

        void ResetProgress()
        {
            foreach (var t in Tracks.All) PlayerPrefs.DeleteKey(P + "pos_" + t.id);
            flags.Clear(); gateOpen = false; ended = false;
            px = MapData.StartX; py = MapData.StartY; pfx = psx = px; pfy = psy = py; pdir = 1; pmoving = false;
            Save();
            RepaintMap();
            buddhaSr.enabled = false;
            petalBoost = 1;
        }

        int LotusCount()
        {
            int n = 0;
            foreach (var k in LotusKeys) if (flags.Contains(k)) n++;
            return n;
        }

        void RepaintMap()
        {
            mapPainter = Art.PaintMap(gateOpen);
            mapPainter.ApplyTo(mapTex);
        }

        // ---------- Hội thoại: hàm tiện ích ----------
        static Step Say(string who, string text) { return new Step { who = who, text = text }; }
        static Step Reveal(string id, string text) { return new Step { who = "", text = text, portraitId = id + "*", flash = true }; }
        static Step Ask(string who, string text, params Option[] o) { return new Step { who = who, text = text, opts = new List<Option>(o) }; }
        static Step Do(Action a) { return new Step { fn = a }; }
        static Option Opt(string label, params Step[] then) { return new Option(label, new List<Step>(then)); }
        static List<Step> L(params Step[] s) { return new List<Step>(s); }
        static Step[] Join(Step[] a, Step[] b) { var r = new Step[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }

        Step Award(string key, string label)
        {
            return Do(() =>
            {
                if (flags.Contains(key)) return;
                flags.Add(key); Save();
                Toast("Một đóa sen nở · " + label);
                burst = 1f;
                Chime(6, 0.5f); Chime(7, 0.4f);
            });
        }

        // ---------- Các vị hoá thân ----------
        void BuildNpcs()
        {
            npcs.Add(new Npc
            {
                id = "diatang", name = "Địa Tạng Bồ Tát", x = 14, y = 18, shine = () => true, talk = () =>
                {
                    const string n = "Địa Tạng Bồ Tát";
                    int c = LotusCount();
                    if (flags.Contains("metDiaTang"))
                        return L(Say(n, c >= NEED ? "Đủ năm đóa sen rồi. Cổng Chánh điện phía bắc đang đợi con." : "Con đã có " + c + " trên " + NEED + " đóa sen. Cứ thong thả, không ai hối con cả."),
                                 Say(n, "Đạo tràng ở ngay phía bắc. Vườn sen bên trái, ao thất bảo bên phải, thư viện kinh và vườn cây báu ở xa hơn nữa. Bấm Q để xem sổ sen."));
                    return L(Say(n, "A Di Đà Phật. Chào mừng con đến cõi Cực Lạc."),
                             Say(n, "Ta là người giữ cổng. Ở đây không có gì để thắng, cũng không có gì để thua."),
                             Say(n, "Đi bằng phím mũi tên. Nói chuyện bằng phím Space."),
                             Say(n, "Hãy vào Đạo tràng ở giữa để nghe pháp, rồi đi gặp các vị ở bốn phía. Mỗi lần tâm con sáng ra một chút, một đóa sen sẽ nở."),
                             Say(n, "Đủ năm đóa sen, cổng Chánh điện phía bắc sẽ mở. Những điều con học được sẽ ghi trong sổ sen."),
                             Do(() => { flags.Add("metDiaTang"); Save(); }));
                }
            });

            npcs.Add(new Npc
            {
                id = "quanam", name = "Người mẹ hiền", x = 4, y = 12, shine = () => flags.Contains("quanam"), talk = () =>
                {
                    const string n = "Người mẹ hiền";
                    if (flags.Contains("quanam")) return L(Say("Quán Thế Âm Bồ Tát", "Nghe tiếng nước kia. Nghe luôn cả cái im lặng giữa hai tiếng sóng."));
                    Step[] end =
                    {
                        Say(n, "Tiếng thì đến rồi đi. Nhưng cái đang nghe thì không đến, cũng không đi."),
                        Say(n, "Quay lại nghe chính cái nghe ấy. Đó là cửa ta đã đi vào."),
                        Say(n, "Khi lòng ai đang đau, con chỉ cần lắng nghe trọn vẹn như vậy. Lắng nghe trọn vẹn đã là từ bi."),
                        Reveal("quanam", "Thoáng chốc, người mẹ hiền hiện hào quang trắng. Đó là Quán Thế Âm Bồ Tát."),
                        Award("quanam", "Lắng nghe"),
                    };
                    return L(Say(n, "Ngồi xuống bên hồ sen với ta một chút. Con nghe thấy gì không?"),
                             Ask(n, "Con nghe thấy gì?",
                                 Opt("Tiếng nước chảy", Join(new[] { Say(n, "Đúng rồi, tiếng nước chảy.") }, end)),
                                 Opt("Tiếng chim hót", Join(new[] { Say(n, "Đúng rồi, tiếng chim hót.") }, end)),
                                 Opt("Không nghe gì cả", Join(new[] { Say(n, "Không nghe gì, mà con vẫn biết là không nghe gì. Cái biết ấy là gì vậy?") }, end))));
                }
            });

            npcs.Add(new Npc
            {
                id = "thechi", name = "Vị lão trượng", x = 27, y = 12, shine = () => flags.Contains("thechi"), talk = () =>
                {
                    const string n = "Vị lão trượng";
                    if (flags.Contains("thechi")) return L(Say("Đại Thế Chí Bồ Tát", "Niệm khởi thì biết. Biết rồi thì thôi. Vậy thôi."));
                    return L(Say(n, "Nước trong ao này có tám công đức: trong, mát, ngọt, nhẹ, mềm, lặng, trừ đói khát, nuôi thân tâm."),
                             Say(n, "Nhưng nước chỉ trong khi không ai khuấy. Ngồi xuống thở cùng ta."),
                             Say(n, "Hít vào... biết mình đang hít vào."),
                             Say(n, "Thở ra... biết mình đang thở ra."),
                             Say(n, "Niệm khởi lên, đừng chạy theo. Niệm lặng xuống, đừng đi tìm."),
                             Say(n, "Gom sáu căn về một, niệm niệm nối nhau trong sáng. Đó là con đường ta đã đi."),
                             Reveal("thechi", "Hào quang vàng hiện quanh vị lão trượng. Đó là Đại Thế Chí Bồ Tát."),
                             Award("thechi", "Nhiếp tâm"));
                }
            });

            npcs.Add(new Npc
            {
                id = "vanthu", name = "Chú tiểu", x = 6, y = 3, shine = () => flags.Contains("vanthu"), talk = () =>
                {
                    const string n = "Chú tiểu";
                    if (flags.Contains("vanthu")) return L(Say("Văn Thù Bồ Tát", "Câu hỏi \"Phật ở đâu\" con còn giữ chứ? Đừng vội trả lời bằng chữ."));
                    Step[] end =
                    {
                        Say(n, "Hì hì. Thật ra ta đùa con thôi."),
                        Say(n, "Kinh là ngón tay chỉ mặt trăng. Đừng mải đếm ngón tay, hãy nhìn mặt trăng."),
                        Say(n, "Câu hỏi \"Phật ở đâu\" con cứ mang theo. Đừng vội trả lời bằng chữ."),
                        Reveal("vanthu", "Chú tiểu mỉm cười, sau lưng hiện hào quang. Đó là Văn Thù Bồ Tát, vị Bồ Tát của trí tuệ."),
                        Award("vanthu", "Trí tuệ"),
                    };
                    return L(Say(n, "Con đọc hết kinh trong thư viện này rồi mà vẫn chưa thấy Phật."),
                             Ask(n, "Phật ở đâu vậy?",
                                 Opt("Ở trên Chánh điện", Join(new[] { Say(n, "Vậy khi cổng Chánh điện còn đóng thì Phật ở đâu?") }, end)),
                                 Opt("Ở trong tâm", Join(new[] { Say(n, "Tâm ở đâu? Chỉ cho con xem với!") }, end)),
                                 Opt("Không biết", Join(new[] { Say(n, "Hay quá! Chỗ không biết ấy sáng rỡ mà chẳng có tên.") }, end))));
                }
            });

            npcs.Add(new Npc
            {
                id = "dilac", name = "Ông bụng to", x = 27, y = 3, shine = () => flags.Contains("dilac"), talk = () =>
                {
                    const string n = "Ông bụng to";
                    if (flags.Contains("dilac")) return L(Say("Di Lặc Bồ Tát", "Ha ha ha! Đi nhẹ chưa? Bụng to chứa được hết, nên không có gì phải mang."));
                    return L(Say(n, "Ha ha! Con mang gì trên vai mà nặng thế?"),
                             Say(n, "Lo âu, giận hờn, tiếc nuối... Ai đến đây cũng mang theo một gánh."),
                             Ask(n, "Đặt xuống nhé?",
                                 Opt("Đặt gánh xuống",
                                     Say(n, "Nhẹ chưa? Gánh ấy vốn không có thật, chỉ là con cứ nắm chặt."),
                                     Say(n, "Buông xuống rồi vẫn đi được, mà đi nhẹ hơn. Ha ha ha!"),
                                     Reveal("dilac", "Tiếng cười vang khắp vườn cây báu. Đó là Di Lặc Bồ Tát."),
                                     Award("dilac", "Buông xả")),
                                 Opt("Giữ lại, con còn cần", Say(n, "Ha ha, cứ giữ. Khi nào mỏi tay, tự khắc buông. Ta ngồi đây đợi."))));
                }
            });

            npcs.Add(new Npc
            {
                id = "phohien", name = "Người quét lá", x = 4, y = 16, shine = () => flags.Contains("phohien"), talk = () =>
                {
                    const string n = "Người quét lá";
                    if (flags.Contains("phohien")) return L(Say("Phổ Hiền Bồ Tát", "Lá lại rơi rồi. Tốt. Lại có việc để tu."));
                    return L(Say(n, "Lá rơi thì quét. Quét xong, lá lại rơi."),
                             Say(n, "Người ta hỏi ta tu ở đâu. Ta tu ngay chỗ cây chổi này."),
                             Say(n, "Ăn cơm biết ăn cơm, quét lá biết quét lá. Hạnh nguyện lớn làm từ những việc nhỏ như vậy."),
                             Ask(n, "Con có muốn quét cùng ta không?",
                                 Opt("Con quét giúp ngài",
                                     Say("", "Con quét một lượt hành lang. Mỗi nhát chổi, chỉ biết một nhát chổi."),
                                     Say(n, "Lối đi sạch rồi, tâm cũng sạch theo."),
                                     Reveal("phohien", "Người quét lá đứng thẳng lên, hào quang hiện quanh đầu. Đó là Phổ Hiền Bồ Tát."),
                                     Award("phohien", "Hạnh nguyện")),
                                 Opt("Con đi tiếp", Say(n, "Đi cũng là tu. Đi đi!"))));
                }
            });

            string[] birdLines = { "Ngũ căn, ngũ lực, thất bồ đề phần...", "Vô thường... vô thường...", "Niệm Phật, niệm Pháp, niệm Tăng.", "Ưng vô sở trụ nhi sanh kỳ tâm.", "Bổn lai vô nhất vật..." };
            Func<string, Func<List<Step>>> bird = name => () => { var line = birdLines[birdLine++ % birdLines.Length]; Chime(7, 0.4f); return L(Say(name, line)); };
            npcs.Add(new Npc { id = "bird1", name = "Chim Ca lăng tần già", x = 28, y = 17, birdKind = 0, shine = () => false, talk = bird("Chim Ca lăng tần già") });
            npcs.Add(new Npc { id = "bird2", name = "Chim Khổng tước", x = 20, y = 16, birdKind = 1, shine = () => false, talk = bird("Chim Khổng tước") });
            npcs.Add(new Npc { id = "bird3", name = "Chim Anh vũ", x = 8, y = 9, birdKind = 2, shine = () => false, talk = bird("Chim Anh vũ") });
        }

        Npc NpcAt(int x, int y)
        {
            foreach (var n in npcs) if (n.x == x && n.y == y) return n;
            return null;
        }

        static bool WalkableTile(int x, int y) { return ",.=F".IndexOf(MapData.At(x, y)) >= 0; }

        bool Passable(int x, int y)
        {
            char ch = MapData.At(x, y);
            if (ch == 'g') return gateOpen;
            if (!WalkableTile(x, y)) return false;
            return NpcAt(x, y) == null;
        }

        // ---------- Phím bấm ----------
        int touchDir = -1;
        int touchFrame = -10;
        bool touchA, touchB;

        bool Held(int d)
        {
            if (touchDir == d && Time.frameCount - touchFrame <= 2) return true;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (d)
            {
                case 0: return k.downArrowKey.isPressed || k.sKey.isPressed;
                case 1: return k.upArrowKey.isPressed || k.wKey.isPressed;
                case 2: return k.leftArrowKey.isPressed || k.aKey.isPressed;
                default: return k.rightArrowKey.isPressed || k.dKey.isPressed;
            }
#else
            switch (d)
            {
                case 0: return Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
                case 1: return Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
                case 2: return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
                default: return Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            }
#endif
        }

        bool Pressed(int d)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (d)
            {
                case 0: return k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame;
                case 1: return k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;
                case 2: return k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame;
                default: return k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame;
            }
#else
            switch (d)
            {
                case 0: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
                case 1: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
                case 2: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                default: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            }
#endif
        }

        bool InteractPressed()
        {
            if (touchA) { touchA = false; return true; }
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.zKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Z);
#endif
        }

        bool CancelPressed()
        {
            if (touchB) { touchB = false; return true; }
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (k.escapeKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.X);
#endif
        }

        bool BookPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (k.qKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Tab);
#endif
        }

        int HeldDir()
        {
            for (int d = 0; d < 4; d++) if (Pressed(d)) lastDir = d;
            if (lastDir >= 0 && Held(lastDir)) return lastDir;
            for (int d = 0; d < 4; d++) if (Held(d)) return d;
            return -1;
        }

        bool AnyPanel => titleOpen || hallOpen || mirrorOpen || bookOpen;

        // ---------- Vòng lặp ----------
        void Update()
        {
            float dt = Time.deltaTime;
            bool interact = InteractPressed();
            bool cancel = CancelPressed();
            bool book = BookPressed();

            if (titleOpen)
            {
                if (interact) StartGame();
            }
            else if (mirrorOpen)
            {
                mirrorTime += dt;
                if ((interact || cancel) && mirrorTime > 4.5f) mirrorOpen = false;
            }
            else if (bookOpen)
            {
                if (cancel || book || interact) bookOpen = false;
            }
            else if (hallOpen)
            {
                if (cancel) CloseHall();
            }
            else if (DialogOpen)
            {
                if (shown < cur.text.Length) shown = Mathf.Min(cur.text.Length, shown + dt * 55f);
                if (cur.opts != null && shown >= cur.text.Length)
                {
                    if (Pressed(1)) sel = (sel + cur.opts.Count - 1) % cur.opts.Count;
                    if (Pressed(0)) sel = (sel + 1) % cur.opts.Count;
                }
                if (interact) Advance();
            }
            else
            {
                if (book) { bookOpen = true; Chime(3, 0.3f); }
                else if (interact && !pmoving) Interact();
            }

            MovePlayer(dt);
            medit = Mathf.MoveTowards(medit, hallOpen ? 1f : 0f, dt * 1.5f);
            burst = Mathf.Max(0f, burst - dt * 0.8f);
            if (flashTime > 0f) flashTime -= dt;
            UpdatePlayerVisual();
            UpdateCamera();
            UpdateEffects(dt);
            UpdateAudio(dt);

            if (zoneTimer > 0) zoneTimer -= dt;
            if (toastTimer > 0) toastTimer -= dt;
        }

        void MovePlayer(float dt)
        {
            if (pmoving)
            {
                pprog += dt * SPEED;
                if (pprog >= 1f)
                {
                    pmoving = false; pprog = 0f; pfx = px; pfy = py; pstep++;
                    ShowZone(MapData.ZoneAt(px, py));
                }
                else
                {
                    pfx = psx + (px - psx) * pprog;
                    pfy = psy + (py - psy) * pprog;
                }
            }
            if (!pmoving && !AnyPanel && !DialogOpen)
            {
                int d = HeldDir();
                if (d >= 0)
                {
                    pdir = d;
                    int nx = px + DX[d], ny = py + DY[d];
                    if (Passable(nx, ny))
                    {
                        psx = px; psy = py; px = nx; py = ny; pmoving = true; pprog = 0f;
                    }
                }
            }
        }

        void UpdatePlayerVisual()
        {
            if (hallOpen)
            {
                playerSr.sprite = seatSprite;
                playerSr.transform.position = Origin + new Vector3(sitX, -sitY + 9f / PPU, 0f);
                playerSr.sortingOrder = 100 + sitY * 10 + 5;
                shadowSr.enabled = false;
            }
            else
            {
                int frame = pmoving ? (pprog < 0.5f ? 1 + (pstep % 2) : 0) : 0;
                playerSr.sprite = playerSprites[pdir][frame];
                playerSr.transform.position = Origin + new Vector3(pfx, -pfy + 10f / PPU, 0f);
                playerSr.sortingOrder = 100 + Mathf.RoundToInt(pfy * 10f);
                shadowSr.enabled = true;
                shadowSr.transform.position = Origin + new Vector3(pfx, -pfy - 12f / PPU, 0f);
            }
            playerHalo.enabled = medit > 0.01f;
            if (playerHalo.enabled)
            {
                playerHalo.transform.position = Origin + new Vector3(sitX + 0.5f, -sitY + 2f / PPU, 0f);
                playerHalo.transform.localScale = Vector3.one * (0.3f + 0.12f * medit);
                playerHalo.color = new Color(1f, 1f, 1f, medit * (0.8f + 0.2f * Mathf.Sin(Time.time * 2f)));
                playerHalo.sortingOrder = playerSr.sortingOrder - 1;
            }

            bool hint = false;
            if (!pmoving && !DialogOpen && !AnyPanel)
            {
                int tx = px + DX[pdir], ty = py + DY[pdir];
                char ch = MapData.At(tx, ty);
                hint = NpcAt(tx, ty) != null || ch == 'C' || ch == 'I' || ch == 'A' || (ch == 'g' && !gateOpen);
            }
            bubbleSr.enabled = hint;
            if (hint)
            {
                float bob = Mathf.Floor(Time.time * 4f) % 2f;
                bubbleSr.transform.position = Origin + new Vector3(pfx + 11f / PPU, -pfy + (17f - bob) / PPU, 0f);
            }
        }

        void UpdateCamera()
        {
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            float cx = pfx + 0.5f, cy = pfy + 0.5f;
            cx = MapData.W <= halfW * 2f ? MapData.W / 2f : Mathf.Clamp(cx, halfW, MapData.W - halfW);
            cy = MapData.H <= halfH * 2f ? MapData.H / 2f : Mathf.Clamp(cy, halfH, MapData.H - halfH);
            cx = Mathf.Round(cx * PPU) / PPU; cy = Mathf.Round(cy * PPU) / PPU;
            cam.transform.position = Origin + new Vector3(cx, -cy, -10f);
        }

        void UpdateEffects(float dt)
        {
            float t = Time.time;
            glowSr.color = new Color(1f, 1f, 1f, 0.65f + 0.15f * Mathf.Sin(t * 1.4f));

            // các vị: nhấp nhô nhẹ, hào quang khi đã hiện thân
            foreach (var n in npcs)
            {
                if (n.birdKind >= 0)
                {
                    float b = Mathf.Floor(t / 0.3f + n.x) % 2f;
                    n.sr.transform.position = Origin + new Vector3(n.x, -n.y + (3f + b) / PPU, 0f);
                    continue;
                }
                float bob = Mathf.Round(Mathf.Sin(t / 0.6f + n.x) * 0.6f + 0.4f);
                n.sr.transform.position = Origin + new Vector3(n.x, -n.y + (9f + bob) / PPU, 0f);
                bool on = n.shine();
                n.halo.enabled = on;
                if (on)
                {
                    n.halo.transform.position = Origin + new Vector3(n.x + 0.5f, -n.y + (3f + bob) / PPU, 0f);
                    n.halo.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(t * 2f + n.x));
                }
            }

            // sen đung đưa
            for (int i = 0; i < lotusFlowers.Count; i++)
            {
                var lt = lotusTiles[i];
                float sw = Mathf.Round(Mathf.Sin(t / 0.8f + lt.z) * 0.8f);
                lotusFlowers[i].transform.position = Origin + new Vector3(lt.x + sw / PPU, -lt.y, 0f);
            }

            // cá bơi
            foreach (var f in fish)
            {
                f.angle += (UnityEngine.Random.value - 0.5f) * dt * 2f;
                var next = f.pos + new Vector2(Mathf.Cos(f.angle), Mathf.Sin(f.angle)) * dt * 0.55f;
                char ch = MapData.At(Mathf.FloorToInt(next.x), Mathf.FloorToInt(next.y));
                if (ch != '~' && ch != 'o') f.angle += Mathf.PI * (0.6f + UnityEngine.Random.value * 0.8f);
                else f.pos = next;
                f.sr.transform.position = Origin + new Vector3(Mathf.Round(f.pos.x * PPU) / PPU, -Mathf.Round(f.pos.y * PPU) / PPU, 0f);
                f.sr.flipX = Mathf.Cos(f.angle) > 0f;
            }

            // khói hương, nến
            bool strong = medit > 0.3f;
            int nSmoke = strong ? 10 : 5;
            for (int i = 0; i < smoke.Count; i++)
            {
                smoke[i].enabled = i < nSmoke;
                if (i >= nSmoke) continue;
                float k = (t / 2.6f + i / (float)nSmoke) % 1f;
                float x = 16.5f + Mathf.Sin(k * 6f + i) * (2f + k * 5f) / PPU;
                float y = -9f - 2f / PPU + k * 26f / PPU;
                smoke[i].transform.position = Origin + new Vector3(x, y, 0f);
                smoke[i].color = new Color(1f, 1f, 1f, 0.45f * (1f - k));
            }
            float flicker = 0.7f + 0.3f * Mathf.Sin(t * 11f) * Mathf.Sin(t * 27f);
            for (int i = 0; i < 2; i++)
            {
                candles[i].transform.position = Origin + new Vector3(16f + (i == 0 ? 3f : 13f) / PPU, -9f - 4f / PPU, 0f);
                candles[i].transform.localScale = Vector3.one * (strong ? 0.3f : 0.18f);
                candles[i].color = new Color(1f, 0.85f, 0.5f, flicker * (strong ? 1f : 0.6f));
            }

            // hoa rơi
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector3 c = cam.transform.position;
            int nPetals = Mathf.Min(petals.Count, 22 * petalBoost + Mathf.RoundToInt(burst * 30f));
            for (int i = 0; i < petals.Count; i++)
            {
                bool on = i < nPetals;
                petals[i].enabled = on;
                if (!on) continue;
                var d = petalData[i];
                d.y -= dt * d.z * 0.12f;
                if (d.y < -0.05f) { d.y = 1.05f; d.x = UnityEngine.Random.value; }
                petalData[i] = d;
                float sway = Mathf.Sin(t + i) * 0.3f;
                petals[i].transform.position = new Vector3(c.x - halfW + d.x * halfW * 2f + sway, c.y - halfH + d.y * halfH * 2f, 0f);
            }

            // chim bay ngang trời
            if (flyerX < 0f && t > nextFlyer) { flyerX = 0f; flyerY = 0.08f + UnityEngine.Random.value * 0.25f; nextFlyer = t + 9f + UnityEngine.Random.value * 9f; }
            if (flyerX >= 0f) { flyerX += dt * 0.07f; if (flyerX > 1.05f) flyerX = -1f; }
        }

        // ---------- Tương tác ----------
        void Interact()
        {
            int tx = px + DX[pdir], ty = py + DY[pdir];
            var npc = NpcAt(tx, ty);
            if (npc != null)
            {
                if (npc.birdKind < 0)
                {
                    npc.dir = OPP[pdir];
                    npc.sr.sprite = npc.sprites[npc.dir][0];
                }
                RunDialog(npc.talk(), null);
                return;
            }
            char ch = MapData.At(tx, ty);
            if (ch == 'C') { OpenHall(tx, ty); return; }
            if (ch == 'I') { RunDialog(L(Say("", "Hương trầm toả nhẹ. Hai ngọn nến đứng yên, không gió nào lay.")), null); return; }
            if (ch == 'g' && !gateOpen)
            {
                int n = LotusCount();
                if (n >= NEED)
                    RunDialog(L(Say("", "Năm đóa sen trong tay con cùng toả sáng."),
                                Say("", "Cổng Chánh điện từ từ mở ra..."),
                                Do(() => { gateOpen = true; Save(); RepaintMap(); buddhaSr.enabled = true; burst = 1.5f; Chime(2, 0.6f); Chime(5, 0.5f); })), null);
                else
                    RunDialog(L(Say("", "Cổng Chánh điện còn đóng. Bên trong có ánh sáng rất dịu."),
                                Say("", "Con đang có " + n + " trên " + NEED + " đóa sen.")), null);
                return;
            }
            if (ch == 'A') { TalkAmitabha(); return; }
            if (ch == 'L')
            {
                string[] verses =
                {
                    "Một cuốn kinh mở sẵn: \"Tùy kỳ tâm tịnh, tức Phật độ tịnh.\"",
                    "Một cuốn kinh mở sẵn: \"Ưng vô sở trụ nhi sanh kỳ tâm.\"",
                    "Một cuốn kinh mở sẵn: \"Bổn lai vô nhất vật, hà xứ nhạ trần ai.\"",
                };
                RunDialog(L(Say("", verses[(tx + ty) % 3])), null);
                return;
            }
            if (ch == '~' || ch == 'o') { RunDialog(L(Say("", "Nước tám công đức trong vắt. Mấy chú cá vàng bơi qua, mặt nước soi rõ gương mặt con.")), null); return; }
            if (ch == 'T') { RunDialog(L(Say("", "Hàng cây báu đung đưa. Gió qua lưới báu vang lên như trăm ngàn nhạc khí cùng tấu.")), null); }
        }

        void TalkAmitabha()
        {
            const string n = "Đức Phật A Di Đà";
            if (ended) { RunDialog(L(Say(n, "Ánh sáng này chưa từng rời con. Đi đâu cũng là về.")), null); return; }
            RunDialog(L(Say(n, "Con đã đi trọn một vòng cõi Cực Lạc."),
                        Say(n, "Ánh sáng nơi đây không đến từ ta. Nó vẫn luôn chiếu ra từ chỗ con đang thấy, đang nghe."),
                        Say(n, "Hãy nhìn vào tấm gương này.")),
                      () =>
                      {
                          mirrorOpen = true; mirrorTime = 0f; ended = true; Save(); petalBoost = 3;
                          Chime(2, 0.5f);
                      });
        }

        void RunDialog(List<Step> steps, Action onEnd)
        {
            queue.Clear();
            queue.AddRange(steps);
            onDialogEnd = onEnd;
            NextStep();
        }

        void NextStep()
        {
            while (queue.Count > 0 && queue[0].fn != null) { var f = queue[0].fn; queue.RemoveAt(0); f(); }
            if (queue.Count == 0) { EndDialog(); return; }
            cur = queue[0]; queue.RemoveAt(0);
            shown = 0f; sel = 0;
            string pid = cur.portraitId;
            if (pid == null && !string.IsNullOrEmpty(cur.who)) Speaker.TryGetValue(cur.who, out pid);
            curPortrait = pid == null ? null : Art.Portrait(pid.TrimEnd('*'), pid.EndsWith("*"));
            if (cur.flash) { flashTime = 1.4f; Chime(7, 0.35f); }
        }

        void EndDialog()
        {
            cur = null;
            var f = onDialogEnd; onDialogEnd = null;
            if (f != null) f();
        }

        void Advance()
        {
            if (cur == null) return;
            if (shown < cur.text.Length) { shown = cur.text.Length; return; }
            if (cur.opts != null) { Pick(sel); return; }
            NextStep();
        }

        void Pick(int i)
        {
            var o = cur.opts[i];
            queue.InsertRange(0, o.then);
            NextStep();
        }

        void ShowZone(string z)
        {
            if (string.IsNullOrEmpty(z) || z == zoneName) return;
            zoneName = z; zoneShow = z; zoneTimer = 2f;
        }

        void Toast(string t) { toastText = t; toastTimer = 2.6f; }

        void StartGame()
        {
            titleOpen = false;
            zoneName = "";
            if (musicOn && bellClip != null) ambient.PlayOneShot(bellClip, 0.8f);
            ShowZone(MapData.ZoneAt(px, py));
            if (!flags.Contains("metDiaTang"))
                RunDialog(L(Say("", "Tiếng chuông ngân xa. Con mở mắt ra, trước mặt là cổng vào cõi Cực Lạc: đất vàng ròng, mưa hoa nhè nhẹ."),
                            Say("", "Có một vị sư cầm tích trượng đứng bên đường. Hãy đến gần và bấm Space để chào ngài.")), null);
        }

        // ---------- Âm thanh ----------
        static readonly float[] Penta = { 392f, 440f, 523.3f, 587.3f, 659.3f, 784f, 880f, 1046.5f };

        void SetupAudio()
        {
            ambient = gameObject.AddComponent<AudioSource>();
            ambient.playOnAwake = false;
            dharma = gameObject.AddComponent<AudioSource>();
            dharma.playOnAwake = false;
            chimes = new AudioClip[Penta.Length];
            for (int i = 0; i < Penta.Length; i++) chimes[i] = MakeTone(Penta[i], 3.2f, 2.2f);
            bellClip = MakeBell();
            nextChime = 2f;
        }

        static AudioClip MakeTone(float f, float len, float decay)
        {
            const int sr = 44100;
            int n = (int)(sr * len);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * decay);
                d[i] = env * 0.45f * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 2.01f * t));
            }
            var c = AudioClip.Create("chuong_" + f, n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        // Tiếng chuông chùa trầm khi bước vào game
        static AudioClip MakeBell()
        {
            const int sr = 44100;
            int n = sr * 6;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Min(1f, t / 0.005f);
                d[i] = env * (0.5f * Mathf.Exp(-t * 0.7f) * Mathf.Sin(2f * Mathf.PI * 196f * t)
                            + 0.22f * Mathf.Exp(-t * 1.1f) * Mathf.Sin(2f * Mathf.PI * 392.5f * t)
                            + 0.1f * Mathf.Exp(-t * 1.6f) * Mathf.Sin(2f * Mathf.PI * 587f * t));
            }
            var c = AudioClip.Create("chuong_chua", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        void Chime(int i, float vol)
        {
            if (!musicOn || chimes == null) return;
            ambient.PlayOneShot(chimes[Mathf.Clamp(i, 0, chimes.Length - 1)], vol);
        }

        void UpdateAudio(float dt)
        {
            ambient.volume = dharma.isPlaying ? 0.2f : 1f;
            if (musicOn && !titleOpen && !dharma.isPlaying && Time.time > nextChime)
            {
                Chime(UnityEngine.Random.Range(0, 7), 0.25f);
                nextChime = Time.time + 2.6f + UnityEngine.Random.value * 3.8f;
            }
            if (dharma.isPlaying && curTrack >= 0)
            {
                listened += dt;
                if (Time.frameCount % 120 == 0) PlayerPrefs.SetFloat(P + "pos_" + Tracks.All[curTrack].id, dharma.time);
                if (listened >= 60f && !flags.Contains("nghephap"))
                {
                    flags.Add("nghephap"); Save();
                    Toast("Một đóa sen nở · Nghe pháp");
                    burst = 1f;
                }
            }
        }

        void OpenHall(int x, int y)
        {
            hallOpen = true; sitX = x; sitY = y;
            Toast("Con ngồi xuống bồ đoàn");
            Chime(0, 0.4f);
        }

        void CloseHall()
        {
            hallOpen = false;
            SavePosition();
            dharma.Pause();
        }

        void SavePosition()
        {
            if (curTrack >= 0 && dharma.clip != null) PlayerPrefs.SetFloat(P + "pos_" + Tracks.All[curTrack].id, dharma.time);
            PlayerPrefs.Save();
        }

        void SelectTrack(int i)
        {
            if (loadingTrack >= 0) return;
            if (curTrack == i && dharma.clip != null) { if (!dharma.isPlaying) dharma.Play(); return; }
            SavePosition();
            dharma.Stop();
            StartCoroutine(LoadTrack(i));
        }

        IEnumerator LoadTrack(int i)
        {
            loadingTrack = i;
            audioStatus = "Đang tải bài pháp, xin đợi vài giây...";
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "PhapAm", Tracks.All[i].file);
            string uri = path.Contains("://") ? path : new Uri(path).AbsoluteUri;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                var dh = req.downloadHandler as DownloadHandlerAudioClip;
                if (dh != null) dh.compressed = true;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    audioStatus = "Không tải được bài pháp: " + req.error;
                    loadingTrack = -1;
                    yield break;
                }
                var clip = DownloadHandlerAudioClip.GetContent(req);
                while (clip.loadState == AudioDataLoadState.Loading) yield return null;
                if (dharma.clip != null && dharma.clip != clip) Destroy(dharma.clip);
                dharma.clip = clip;
                curTrack = i;
                float pos = PlayerPrefs.GetFloat(P + "pos_" + Tracks.All[i].id, 0f);
                if (pos < clip.length - 5f) dharma.time = pos;
                dharma.Play();
                audioStatus = "";
            }
            loadingTrack = -1;
        }

        void OnApplicationPause(bool paused) { if (paused) { SavePosition(); Save(); } }
        void OnApplicationQuit() { SavePosition(); Save(); }

        // ---------- Giao diện (IMGUI) ----------
        GUIStyle sBox, sPaper, sText, sWho, sBtn, sBtnSel, sTitle, sSub, sHud, sZone, sToast, sChip, sSmall, sMirror, sMirrorBig, sGold;
        GUIStyle sPanelTitle, sNow, sTime, sBookTitle, sEntryTitle, sEntryWho, sEntryQuote, sRedBtn;
        Texture2D texPaper, texLacquer, texLacquer2, texLacquer3, texGold, texShade, texSel, texWhite, texBorder, texCream;
        Font uiFont;
        const float VH = 540f;

        static Texture2D Tex(string hex, byte a = 255) { return Art.Solid(Art.Hex(hex, a), 2, 2); }

        void BuildStyles()
        {
            if (sBox != null) return;
            uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica Neue", "Helvetica", "Noto Sans", "Roboto", "Tahoma" }, 20);
            texPaper = Tex("#fff4dc"); texCream = Tex("#f6e3b8"); texLacquer = Tex("#1b1322", 200); texLacquer2 = Tex("#2a1d33", 225); texLacquer3 = Tex("#3a2944");
            texGold = Tex("#e8b84a"); texShade = Tex("#1b1322", 200); texSel = Tex("#f3dba6"); texWhite = Tex("#ffffff"); texBorder = Tex("#a8792a");

            Color paper = Art.Hex("#fff4dc"), ink = Art.Hex("#2b1d2e"), goldSoft = Art.Hex("#f7dc8a"), muted = Art.Hex("#cbb9a2"), seal = Art.Hex("#b8423a");

            sBox = new GUIStyle { normal = { background = texLacquer2 }, padding = new RectOffset(16, 16, 14, 14) };
            sPaper = new GUIStyle { normal = { background = texPaper }, padding = new RectOffset(18, 18, 14, 14) };
            sText = new GUIStyle { font = uiFont, fontSize = 20, wordWrap = true, normal = { textColor = ink } };
            sWho = new GUIStyle { font = uiFont, fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { background = Tex("#2a1d33"), textColor = goldSoft }, padding = new RectOffset(10, 10, 2, 2) };
            sBtn = new GUIStyle { font = uiFont, fontSize = 18, alignment = TextAnchor.MiddleLeft, normal = { textColor = ink }, hover = { background = texSel, textColor = ink }, padding = new RectOffset(10, 10, 3, 3) };
            sBtnSel = new GUIStyle(sBtn) { normal = { background = texSel, textColor = ink } };
            sTitle = new GUIStyle { font = uiFont, fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = paper } };
            sSub = new GUIStyle { font = uiFont, fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = paper } };
            sHud = new GUIStyle { font = uiFont, fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { background = texLacquer, textColor = goldSoft }, hover = { background = Tex("#3a2944"), textColor = goldSoft }, padding = new RectOffset(10, 10, 4, 4) };
            sZone = new GUIStyle { font = uiFont, fontSize = 32, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleCenter, normal = { textColor = paper } };
            sToast = new GUIStyle { font = uiFont, fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { background = texPaper, textColor = ink }, padding = new RectOffset(14, 14, 6, 6) };
            sChip = new GUIStyle { font = uiFont, fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { background = texLacquer3, textColor = paper }, hover = { background = Tex("#4a3656"), textColor = paper }, padding = new RectOffset(12, 12, 4, 4) };
            sSmall = new GUIStyle { font = uiFont, fontSize = 14, wordWrap = true, normal = { textColor = muted } };
            sMirror = new GUIStyle { font = uiFont, fontSize = 24, alignment = TextAnchor.MiddleCenter, normal = { textColor = paper } };
            sMirrorBig = new GUIStyle(sMirror) { fontSize = 34, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = goldSoft } };
            sGold = new GUIStyle(sHud) { normal = { background = texGold, textColor = ink }, hover = { background = Tex("#f7dc8a"), textColor = ink } };
            sPanelTitle = new GUIStyle(sText) { fontSize = 22, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = goldSoft } };
            sNow = new GUIStyle(sSmall) { wordWrap = false, clipping = TextClipping.Clip };
            sTime = new GUIStyle(sSmall) { fontSize = 17 };
            sBookTitle = new GUIStyle(sText) { fontSize = 28, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = seal } };
            sEntryTitle = new GUIStyle(sText) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = seal } };
            sEntryWho = new GUIStyle(sText) { fontSize = 12, normal = { textColor = Art.Hex("#7a6650") } };
            sEntryQuote = new GUIStyle(sText) { fontSize = 13, fontStyle = FontStyle.Italic };
            sRedBtn = new GUIStyle(sHud) { fontSize = 15, normal = { background = Tex("#b8423a"), textColor = paper }, hover = { background = Tex("#d0584e"), textColor = paper } };
        }

        void OnGUI()
        {
            BuildStyles();
            float s = Screen.height / VH;
            Matrix4x4 baseM = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            GUI.matrix = baseM;
            float vw = Screen.width / s;

            if (titleOpen) { DrawTitle(vw, baseM); return; }

            DrawLighting(vw, baseM, s);

            // HUD
            GUI.Label(new Rect(14, 14, 100, 34), "Sen  " + LotusCount() + "/" + NEED, sHud);
            if (GUI.Button(new Rect(120, 14, 100, 34), "Sổ sen", sHud)) bookOpen = !bookOpen;
            if (GUI.Button(new Rect(vw - 134, 14, 120, 34), musicOn ? "Nhạc: bật" : "Nhạc: tắt", sHud)) musicOn = !musicOn;

            if (zoneTimer > 0f)
            {
                var c = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(zoneTimer * 1.5f));
                var r = new Rect(vw / 2 - 220, 64, 440, 50);
                GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), zoneShow, new GUIStyle(sZone) { normal = { textColor = Art.Hex("#a8792a") } });
                GUI.Label(r, zoneShow, sZone);
                GUI.DrawTexture(new Rect(vw / 2 - 150, 116, 300, 2), texGold);
                GUI.color = c;
            }
            if (toastTimer > 0f)
            {
                var c = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(toastTimer * 2f));
                GUI.Label(new Rect(vw / 2 - 220, VH * 0.56f, 440, 40), toastText, sToast);
                GUI.color = c;
            }

            if (DialogOpen) DrawDialog(vw);
            if (hallOpen) DrawHall(vw);
            if (bookOpen) DrawBook(vw);
            if (mirrorOpen) DrawMirror(vw);
            if (Application.isMobilePlatform && !hallOpen && !mirrorOpen && !bookOpen) DrawTouchPad(vw);
        }

        // Tia nắng, sắc trời theo tiến trình, hạt sáng, viền tối, bóng tối lúc thiền
        void DrawLighting(float vw, Matrix4x4 baseM, float s)
        {
            float t = Time.time;
            var c0 = GUI.color;
            for (int i = 0; i < 3; i++)
            {
                float x = ((t * vw / 26f + i * vw * 0.46f) % (vw * 1.6f)) - vw * 0.4f;
                var pivot = new Vector2(x, -20f);
                GUI.matrix = baseM * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, -24f), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
                GUI.color = new Color(1f, 1f, 1f, 0.11f);
                GUI.DrawTexture(new Rect(x, -20f, vw * (0.08f + i * 0.02f), VH * 1.5f), rayDown);
            }
            GUI.matrix = baseM;

            Color tint;
            if (ended || gateOpen) tint = new Color(0.93f, 0.55f, 0.67f, 0.16f);
            else
            {
                int n = LotusCount();
                tint = n >= 4 ? new Color(1f, 0.63f, 0.4f, 0.16f) : n >= 2 ? new Color(1f, 0.78f, 0.5f, 0.12f) : new Color(1f, 0.94f, 0.78f, 0.07f);
            }
            GUI.color = tint; GUI.DrawTexture(new Rect(0, 0, vw, VH), texWhite);

            float pix = VH / 160f;
            for (int i = 0; i < motes.Length; i++)
            {
                var m = motes[i];
                float y = ((m.y - t * m.z) % 1f + 1f) % 1f, x = m.x + Mathf.Sin(t / 1.3f + m.w) * 0.02f;
                GUI.color = new Color(1f, 0.94f, 0.75f, 0.35f + 0.35f * Mathf.Sin(t / 0.4f + m.w));
                GUI.DrawTexture(new Rect(x * vw, y * VH, pix, pix), texWhite);
            }

            if (flyerX >= 0f)
            {
                float fx = flyerX * vw, fy = flyerY * VH, wing = Mathf.Floor(t / 0.16f) % 2f * pix;
                GUI.color = new Color(0.17f, 0.11f, 0.18f, 0.55f);
                GUI.DrawTexture(new Rect(fx, fy, pix, pix), texWhite);
                GUI.DrawTexture(new Rect(fx - 2 * pix, fy - wing, 2 * pix, pix), texWhite);
                GUI.DrawTexture(new Rect(fx + pix, fy - wing, 2 * pix, pix), texWhite);
            }

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, vw, VH), vignetteTex);

            if (medit > 0.01f)
            {
                Vector3 sp = cam.WorldToScreenPoint(Origin + new Vector3(sitX + 0.5f, -sitY, 0f));
                float gx = sp.x / s, gy = (Screen.height - sp.y) / s, size = VH * 3.4f;
                GUI.color = new Color(1f, 1f, 1f, medit);
                GUI.DrawTexture(new Rect(gx - size / 2f, gy - size / 2f, size, size), darkTex);
            }
            if (burst > 0f) { GUI.color = new Color(1f, 0.96f, 0.84f, burst * 0.25f); GUI.DrawTexture(new Rect(0, 0, vw, VH), texWhite); }
            GUI.color = c0;
        }

        void DrawTitle(float vw, Matrix4x4 baseM)
        {
            float t = Time.time;
            // nền 3:2, phủ kín màn hình
            float bw = Mathf.Max(vw, VH * 1.5f), bh = bw / 1.5f;
            var bg = new Rect((vw - bw) / 2f, (VH - bh) / 2f, bw, bh);
            GUI.DrawTexture(bg, titleBg);
            var c0 = GUI.color;

            var sun = new Vector2(bg.x + bw * 0.5f, bg.y + bh * (70f / 160f));
            for (int i = 0; i < 9; i++)
            {
                float ang = (i - 4) * 16f + Mathf.Sin(t / 3f) * 2.5f;
                GUI.matrix = baseM * Matrix4x4.TRS(sun, Quaternion.Euler(0, 0, ang), Vector3.one) * Matrix4x4.TRS(-sun, Quaternion.identity, Vector3.one);
                GUI.color = new Color(1f, 1f, 1f, 0.12f);
                GUI.DrawTexture(new Rect(sun.x - bw * 0.02f, sun.y - bh * 1.2f, bw * 0.04f, bh * 1.2f), rayUp);
            }
            GUI.matrix = baseM;

            GUI.color = Color.white;
            for (int i = 0; i < clouds.Length; i++)
            {
                var cl = clouds[i];
                float x = ((cl.x + t * cl.z) % 1.3f) - 0.15f;
                GUI.DrawTexture(new Rect(bg.x + x * bw, bg.y + cl.y * bh, bw * 0.17f, bw * 0.05f), cloudTex);
            }
            float pix = bh / 160f;
            for (int i = 0; i < motes.Length; i++)
            {
                var m = motes[i];
                float y = ((m.y - t * m.z * 2f) % 1f + 1f) % 1f;
                GUI.color = new Color(1f, 0.98f, 0.9f, 0.5f + 0.4f * Mathf.Sin(t / 0.3f + m.w));
                GUI.DrawTexture(new Rect(bg.x + m.x * bw, bg.y + y * bh, pix, pix), texWhite);
            }

            GUI.color = new Color(0.1f, 0.07f, 0.13f, 0.55f);
            GUI.DrawTexture(new Rect(0, VH * 0.55f, vw, VH * 0.45f), texWhite);
            GUI.color = c0;

            var shadowStyle = new GUIStyle(sTitle) { normal = { textColor = Art.Hex("#a8792a") } };
            GUI.Label(new Rect(vw / 2 - 400 + 3, 200 + 4, 800, 140), "Cõi Tây Phương\nCực Lạc", shadowStyle);
            GUI.Label(new Rect(vw / 2 - 400, 200, 800, 140), "Cõi Tây Phương\nCực Lạc", sTitle);
            GUI.Label(new Rect(vw / 2 - 330, 340, 660, 54), "Dạo bước giữa ao sen thất bảo, nghe pháp trong đạo tràng, gặp các vị hoá thân và nhìn lại tâm mình.", sSub);
            bool hasSave = flags.Contains("metDiaTang");
            if (GUI.Button(new Rect(vw / 2 - 130, 404, 260, 46), hasSave ? "Tiếp tục hành trình" : "Bước vào cổng", sGold)) StartGame();
            if (hasSave && GUI.Button(new Rect(vw / 2 - 130, 458, 260, 38), "Chơi lại từ đầu", sHud)) { ResetProgress(); StartGame(); }
            GUI.Label(new Rect(vw / 2 - 330, VH - 34, 660, 26), "Phím mũi tên để đi · Space để nói chuyện · Q mở sổ sen · Esc để đóng", sSub);
        }

        void DrawDialog(float vw)
        {
            float w = Mathf.Min(vw - 40f, 920f), h = 176f;
            var r = new Rect((vw - w) / 2f, VH - h - 18f, w, h);
            GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), texBorder);
            GUI.Box(r, GUIContent.none, sPaper);
            float tx = r.x + 20;
            if (curPortrait != null)
            {
                var pr = new Rect(r.x + 16, r.y + 16, 144, 144);
                GUI.DrawTexture(new Rect(pr.x - 3, pr.y - 3, pr.width + 6, pr.height + 6), texBorder);
                GUI.DrawTexture(pr, curPortrait);
                if (flashTime > 0f)
                {
                    var c = GUI.color; GUI.color = new Color(1f, 0.97f, 0.88f, Mathf.Clamp01(flashTime / 1.4f) * 0.9f);
                    GUI.DrawTexture(new Rect(pr.x - 12, pr.y - 12, pr.width + 24, pr.height + 24), haloTex);
                    GUI.DrawTexture(pr, texWhite);
                    GUI.color = c;
                }
                tx = pr.xMax + 18;
            }
            float tw = r.xMax - tx - 20, ty = r.y + 14;
            if (!string.IsNullOrEmpty(cur.who))
            {
                var size = sWho.CalcSize(new GUIContent(cur.who));
                GUI.Label(new Rect(tx, ty, size.x + 8, 26), cur.who, sWho);
                ty += 32;
            }
            string txt = cur.text.Substring(0, Mathf.Min(cur.text.Length, Mathf.FloorToInt(shown)));
            GUI.Label(new Rect(tx, ty, tw, 60), txt, sText);

            bool typed = shown >= cur.text.Length;
            if (cur.opts != null && typed)
            {
                for (int i = 0; i < cur.opts.Count; i++)
                {
                    var br = new Rect(tx, ty + 52 + i * 28, tw, 26);
                    if (GUI.Button(br, (i == sel ? "► " : "    ") + cur.opts[i].label, i == sel ? sBtnSel : sBtn)) { Pick(i); return; }
                }
            }
            else
            {
                if (typed) GUI.Label(new Rect(r.xMax - 36, r.yMax - 34, 24, 24), "▼", sText);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Advance();
            }
        }

        // Thanh thiền ở dưới màn hình: sen nở dần, chọn bài, hơi thở
        void DrawHall(float vw)
        {
            float w = Mathf.Min(vw - 40f, 900f), h = 200f;
            var r = new Rect((vw - w) / 2f, VH - h - 16f, w, h);
            GUI.DrawTexture(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), texBorder);
            GUI.Box(r, GUIContent.none, sBox);

            int open = flags.Contains("nghephap") ? 8 : Mathf.Clamp(Mathf.FloorToInt(listened / 60f * 8f), 0, 8);
            GUI.DrawTexture(new Rect(r.x + 14, r.y + 18, 128, 128), bloomTex[open]);

            float x = r.x + 158, iw = r.width - 158 - 130, y = r.y + 12;
            GUI.Label(new Rect(x, y, iw, 30), "Ngồi thiền · Nghe pháp", sPanelTitle);
            y += 34;
            float cx = x;
            for (int i = 0; i < Tracks.All.Length; i++)
            {
                var t = Tracks.All[i];
                float pos = PlayerPrefs.GetFloat(P + "pos_" + t.id, 0f);
                int pct = Mathf.Clamp(Mathf.RoundToInt(pos / t.knownLength * 100f), 0, 100);
                string label = (i == curTrack ? "► " : "") + t.title.Replace("Vấn Đáp Thiền Tông · ", "") + "  " + (pct > 0 ? pct + "%" : "mới");
                float bw = sChip.CalcSize(new GUIContent(label)).x + 8;
                if (GUI.Button(new Rect(cx, y, bw, 28), label, sChip)) SelectTrack(i);
                cx += bw + 8;
            }
            y += 34;
            string now = curTrack >= 0 ? Tracks.All[curTrack].title : "Chọn một bài để bắt đầu. Nghe đủ một phút, sen sẽ nở trọn.";
            if (!string.IsNullOrEmpty(audioStatus)) now = audioStatus;
            GUI.Label(new Rect(x, y, iw, 22), now, sNow);
            y += 24;
            float len = dharma.clip != null ? dharma.clip.length : 1f;
            float t0 = dharma.clip != null ? dharma.time : 0f;
            float nt = GUI.HorizontalSlider(new Rect(x, y + 4, iw, 16), t0, 0f, len);
            if (dharma.clip != null && Mathf.Abs(nt - t0) > 1f) dharma.time = Mathf.Clamp(nt, 0f, len - 1f);
            y += 26;
            GUI.Label(new Rect(x, y + 4, 180, 26), Fmt(t0) + " / " + Fmt(dharma.clip != null ? len : 0f), sTime);
            float bx = x + iw - 3 * 104;
            if (GUI.Button(new Rect(bx, y, 96, 32), "Lùi 15s", sHud) && dharma.clip != null) dharma.time = Mathf.Max(0f, dharma.time - 15f);
            if (GUI.Button(new Rect(bx + 104, y, 96, 32), dharma.isPlaying ? "Tạm dừng" : "Phát", sGold))
            {
                if (dharma.clip == null) SelectTrack(curTrack >= 0 ? curTrack : 0);
                else if (dharma.isPlaying) { dharma.Pause(); SavePosition(); }
                else dharma.Play();
            }
            if (GUI.Button(new Rect(bx + 208, y, 96, 32), "Tới 15s", sHud) && dharma.clip != null) dharma.time = Mathf.Min(len - 1f, dharma.time + 15f);

            // hơi thở: vòng sáng nở ra, thu vào trong 8 giây
            float phase = (Time.time % 8f) / 8f;
            float sc = 0.6f + 0.4f * (0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f));
            float bsz = 80f * sc, bcx = r.xMax - 66, bcy = r.y + 70;
            GUI.DrawTexture(new Rect(bcx - bsz / 2f, bcy - bsz / 2f, bsz, bsz), haloTex);
            GUI.Label(new Rect(bcx - 60, r.y + 120, 120, 24), phase < 0.5f ? "Thở vào" : "Thở ra", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Art.Hex("#f7dc8a") } });

            GUI.Label(new Rect(r.x + 16, r.yMax - 32, r.width - 170, 24), "Pháp âm: Thế Hào Thiền Tông (thehaothientong.com)", sSmall);
            if (GUI.Button(new Rect(r.xMax - 132, r.yMax - 40, 116, 32), "Đứng dậy", sHud)) CloseHall();
        }

        void DrawBook(float vw)
        {
            float w = Mathf.Min(vw - 60f, 860f), h = 460f;
            var r = new Rect((vw - w) / 2f, (VH - h) / 2f, w, h);
            GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), texBorder);
            GUI.DrawTexture(r, texPaper);
            GUI.Label(new Rect(r.x + 20, r.y + 12, 300, 40), "Sổ sen", sBookTitle);
            if (GUI.Button(new Rect(r.xMax - 120, r.y + 16, 100, 32), "Gấp sổ", sRedBtn)) bookOpen = false;

            float colW = (r.width - 60f) / 2f, rowH = 118f;
            for (int i = 0; i < Lessons.Length; i++)
            {
                var L = Lessons[i];
                bool got = flags.Contains(L.key);
                var er = new Rect(r.x + 20 + (i % 2) * (colW + 20), r.y + 64 + (i / 2) * (rowH + 8), colW, rowH);
                GUI.DrawTexture(er, texCream);
                var pr = new Rect(er.x + 10, er.y + 14, 88, 88);
                GUI.DrawTexture(new Rect(pr.x - 2, pr.y - 2, pr.width + 4, pr.height + 4), texBorder);
                GUI.DrawTexture(pr, got ? Art.Portrait(L.portrait, L.portrait != "player") : silhouetteTex);
                float tx = pr.xMax + 12, tw = er.xMax - tx - 10;
                var c = GUI.color; if (!got) GUI.color = new Color(1, 1, 1, 0.6f);
                GUI.Label(new Rect(tx, er.y + 10, tw, 24), got ? L.title : "Chưa nở", sEntryTitle);
                GUI.Label(new Rect(tx, er.y + 34, tw, 20), got ? L.who : "Hãy đi gặp các vị hoá thân", sEntryWho);
                if (got) GUI.Label(new Rect(tx, er.y + 56, tw, 58), "\"" + L.quote + "\"", sEntryQuote);
                GUI.color = c;
            }
        }

        void DrawMirror(float vw)
        {
            GUI.DrawTexture(new Rect(0, 0, vw, VH), texShade);
            float size = 200f;
            var mr = new Rect(vw / 2 - size / 2, 50, size, size);
            GUI.DrawTexture(new Rect(mr.x - 40, mr.y - 40, size + 80, size + 80), haloTex);
            GUI.DrawTexture(new Rect(mr.x - 5, mr.y - 5, size + 10, size + 10), texGold);
            GUI.DrawTexture(mr, Art.Portrait("player", false), ScaleMode.ScaleToFit);
            string[] lines = { "Người đi tìm Phật", "chính là Phật.", "Tâm tịnh thì cõi Phật tịnh." };
            float[] at = { 0.4f, 1.8f, 3.4f };
            for (int i = 0; i < lines.Length; i++)
            {
                float a = Mathf.Clamp01((mirrorTime - at[i]) / 1.2f);
                var c = GUI.color; GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(vw / 2 - 300, 280 + i * 46, 600, 44), lines[i], i == 1 ? sMirrorBig : sMirror);
                GUI.color = c;
            }
            if (mirrorTime > 4.6f && GUI.Button(new Rect(vw / 2 - 120, 430, 240, 44), "Tiếp tục dạo chơi", sGold)) { mirrorOpen = false; Toast("Cảm ơn con đã ghé thăm"); }
        }

        void DrawTouchPad(float vw)
        {
            float b = 64f, x0 = 24f, y0 = VH - 3 * b - 24f;
            string[] labels = { "▼", "▲", "◄", "►" };
            Rect[] rects =
            {
                new Rect(x0 + b, y0 + 2 * b, b - 4, b - 4),
                new Rect(x0 + b, y0, b - 4, b - 4),
                new Rect(x0, y0 + b, b - 4, b - 4),
                new Rect(x0 + 2 * b, y0 + b, b - 4, b - 4),
            };
            for (int d = 0; d < 4; d++)
                if (GUI.RepeatButton(rects[d], labels[d], sHud)) { touchDir = d; touchFrame = Time.frameCount; }
            if (GUI.Button(new Rect(vw - 100, VH - 120, 76, 76), "A", sHud)) touchA = true;
            if (GUI.Button(new Rect(vw - 190, VH - 100, 66, 66), "B", sHud)) touchB = true;
        }

        static string Fmt(float s)
        {
            int t = Mathf.Max(0, Mathf.FloorToInt(s));
            int h = t / 3600, m = (t % 3600) / 60, sec = t % 60;
            return h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, sec) : string.Format("{0:00}:{1:00}", m, sec);
        }
    }
}
