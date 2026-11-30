# Chánh Điện – TikTok Live (Unity)

Scene chánh điện tương tác cho TikTok Live: viewer tặng quà / thả tim / follow / share thì trong chánh điện có hiệu ứng tương ứng.
Toàn bộ hình ảnh và âm thanh được vẽ, tổng hợp bằng code (`SpriteFactory`, `AudioFactory`), không dùng asset của kênh nào.

## Xem thử (không cần TikTok)
1. Mở project bằng Unity 6 (6000.2.8f1).
2. Menu **Tools > Chanh Dien > Tao va mo Scene Chanh Dien** (tạo `Assets/ChanhDien/ChanhDien.unity`).
3. Game view chọn độ phân giải **1080x1920** (khung dọc 9:16), bấm **Play**.
4. Bấm phím để giả lập sự kiện:

| Phím | Sự kiện | Hiệu ứng |
|---|---|---|
| 1 | Quà nhỏ | Thắp 1–3 nén hương, khói bay |
| 2 | Quà lớn (≥ 99 kim cương) | Đại lễ: hào quang bừng sáng, chuông, mưa hoa sen |
| 3 | Thả tim | Cánh sen bay lên + tiếng mõ |
| 4 | Follow | Chuông chùa ngân + sóng sáng |
| 5 | Share | Mưa hoa sen |
| 6 | Comment "Nam mô A Di Đà Phật" | Câu niệm bay lên trước tượng |

## Nối với TikTok Live thật
```bash
cd Tools/tiktok-bridge
npm install
node bridge.js <tiktok_username>   # kênh đang live
# hoặc: node bridge.js --demo      # bắn sự kiện giả qua WebSocket để test
```
Unity tự kết nối `ws://127.0.0.1:8787` (góc dưới phải hiển thị trạng thái).
Sau đó dùng OBS / TikTok LIVE Studio để capture cửa sổ Game của Unity lên live.

`tiktok-live-connector` là thư viện không chính thức (reverse-engineer), TikTok đổi API là có thể hỏng.

## Tuỳ chỉnh
Trên component `ChanhDienController`: `bigGiftDiamonds`, `maxIncense`, `incenseBurnSeconds`, `plaqueText`.
