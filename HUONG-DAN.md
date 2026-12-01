# Cõi Tây Phương Cực Lạc — hướng dẫn

Game pixel 2D: dạo cõi Cực Lạc, nghe pháp trong Đạo tràng, gặp các vị hoá thân, nở 5 đóa sen để mở Chánh điện.

## Chạy trong Unity

1. Mở Unity Hub → **Add** → chọn thư mục dự án này (cần Unity **6000.2.8f1** hoặc mới hơn).
2. Mở cảnh `Assets/Scenes/SampleScene`.
3. Bấm nút **Play** ▶. Game tự dựng lên, không cần kéo thả gì.

Điều khiển: phím mũi tên hoặc W A S D để đi · Space để nói chuyện / ngồi bồ đoàn · Q mở Sổ sen · Esc để đóng.

## Các phần chính

| Muốn sửa | File |
| --- | --- |
| Bản đồ, tên các khu | `Assets/Scripts/CucLac/CucLacData.cs` (mỗi ký tự là một ô) |
| Danh sách bài pháp | `Assets/Scripts/CucLac/CucLacData.cs`, phần `Tracks` |
| Lời thoại các vị Bồ Tát | `Assets/Scripts/CucLac/CucLacGame.cs`, hàm `BuildNpcs` |
| Hình pixel (vẽ bằng code) | `Assets/Scripts/CucLac/CucLacArt.cs` |

## Thêm bài pháp mới

1. Chép file MP3 vào `Assets/StreamingAssets/PhapAm/`.
2. Thêm một dòng vào `Tracks.All` trong `CucLacData.cs` (tên bài, thời lượng, tên file).

## Bản demo web

`WebDemo/index.html` là bản chơi trên trình duyệt (kèm 20 phút trích mỗi bài).

Pháp âm: Thế Hào Thiền Tông — https://thehaothientong.com
