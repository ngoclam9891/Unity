// Cõi Tây Phương Cực Lạc — bản đồ và các khu vực.
// Muốn sửa bản đồ: đổi các ký tự trong Rows (mỗi dòng phải đúng 32 ký tự).
//   #  tường ngoài        ,  cỏ              .  đất vàng          =  lối đá ngọc
//   ~  nước bát công đức  o  hoa sen          T  cây báu           L  kệ kinh
//   W  tường Chánh điện   F  sàn Chánh điện   A  bệ Phật A Di Đà   g  cổng Chánh điện
//   P  tường Đạo tràng    C  bồ đoàn          H  cột hành lang     s  đèn đá
//   I  bàn thờ nhỏ (hương, nến)
namespace CucLac
{
    public static class MapData
    {
        public static readonly string[] Rows =
        {
            "################################",
            "#LLLLLLLL,,WWWWWWWWWWWW,,TT,TTT#",
            "#........,,WFFFFAAFFFFW,,T,,,,T#",
            "#........,,WFFFFFFFFFFW,,,,,,,,#",
            "#..LLL...,,WFFFFFFFFFFW,,T,,T,,#",
            "#........,,WWWWWgWWWWWW,,,,,,,,#",
            "#,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,#",
            "#,~~~~~~,,,PPPPP.PPPPP,,~~~~~~,#",
            "#,~oo~o~,,,P.........P,,~o~~o~,#",
            "#,~o~~o~,,,P..C.I.C..P,,~~~~~~,#",
            "#,~~o~~~,,,P.........P,,~o~~o~,#",
            "#,~~~~~~,,,PPPPP.PPPPP,,~~~~~~,#",
            "#,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,#",
            "#,=============================#",
            "#,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,#",
            "#HHHHHHH,,,,,,,,=,,,,,,,,TT,TT,#",
            "#,,,,,,,,,,,,,,,=,,,,,,,,,T,,T,#",
            "#H,H,H,H,,,,,,,,=,,,,,,,,T,,,,T#",
            "#,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,#",
            "#HHHHHHH,,,,,,ss=ss,,,,,,TT,,TT#",
            "#,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,#",
            "################################",
        };

        public const int W = 32;
        public const int H = 22;
        public const int StartX = 16;
        public const int StartY = 20;

        public static char At(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return '#';
            return Rows[y][x];
        }

        public struct Zone
        {
            public string name;
            public int x0, y0, x1, y1;
            public Zone(string n, int a, int b, int c, int d) { name = n; x0 = a; y0 = b; x1 = c; y1 = d; }
        }

        public static readonly Zone[] Zones =
        {
            new Zone("Thư viện kinh", 1, 1, 10, 5),
            new Zone("Chánh điện", 11, 1, 22, 5),
            new Zone("Vườn cây báu", 23, 1, 30, 5),
            new Zone("Vườn sen", 1, 6, 10, 12),
            new Zone("Đạo tràng", 11, 7, 21, 11),
            new Zone("Ao thất bảo", 22, 6, 30, 12),
            new Zone("Hành lang cầu vồng", 1, 14, 10, 20),
            new Zone("Cổng vào", 11, 13, 21, 20),
            new Zone("Rừng chim báu", 22, 14, 30, 20),
        };

        public static string ZoneAt(int x, int y)
        {
            foreach (var z in Zones)
                if (x >= z.x0 && x <= z.x1 && y >= z.y0 && y <= z.y1) return z.name;
            return "";
        }
    }

    // Danh sách bài pháp. File MP3 đặt trong Assets/StreamingAssets/PhapAm/
    public static class Tracks
    {
        public struct Track
        {
            public string id, title, sub, file;
            public float knownLength;
            public Track(string i, string t, string s, string f, float len) { id = i; title = t; sub = s; file = f; knownLength = len; }
        }

        public static readonly Track[] All =
        {
            new Track("vd21", "Vấn Đáp Thiền Tông · Tập 21", "2 giờ 19 phút", "Van-Dap-Thien-Tong-Tap-21.mp3", 8353f),
            new Track("vd22", "Vấn Đáp Thiền Tông · Tập 22", "2 giờ 48 phút", "Van-Dap-Thien-Tong-Tap-22.mp3", 10100f),
        };
    }
}
