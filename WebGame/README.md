# Chùa Sen Hoa Đăng (game web cho TikTok Live)

Game 9:16 chạy trên trình duyệt, không cần Unity.
- Viewer vào phòng hoặc bình luận: có một nhân vật đứng trong sân chùa, bình luận hiện thành bong bóng chữ.
- Tặng quà: nghệ nhân vẽ đèn hoa đăng có avatar và tên người tặng, vẽ xong thì thả đèn xuống hồ sen.
- Mốc quà (tính theo kim cương x số lượng): 1+ đèn sen hồng · 10+ sen rực rỡ · 99+ đèn vàng VIP (hào quang, chuông) · 299+ đại lễ (đèn trời, pháo hoa, mưa hoa).
- Thả tim: tim bay lên kèm tiếng mõ · Follow: chuông chùa · Share: mưa hoa sen.

## Xem thử
Mở `WebGame/index.html` bằng Chrome. Game tự chạy demo; có nút và phím 1–8 để bắn sự kiện thử.

## Lên live thật
```bash
cd Tools/tiktok-bridge
npm install
node bridge.js <tiktok_username>
```
Trong OBS hoặc TikTok LIVE Studio, thêm **Browser Source** với URL `http://127.0.0.1:8787/?obs=1`, kích thước 1080x1920.
`?obs=1` ẩn thanh nút và bật âm thanh.

Tham số URL khác: `goal=500` (mục tiêu), `nodemo` (tắt demo), `ws=ws://host:port` (đổi địa chỉ bridge).
