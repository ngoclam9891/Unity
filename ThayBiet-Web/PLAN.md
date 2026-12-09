# Thấy Biết — Kế hoạch dự án

> Một ứng dụng đọc hiểu và thực hành nhỏ, giúp người đang buồn, đang trầm cảm nhận ra:
> **cảm xúc đến rồi đi, suy nghĩ đến rồi đi, những gì đi qua sáu căn cũng đến rồi đi.
> Còn cái biết những thứ đó, tức tâm, thì không phải là chúng.**

## 0. Nguyên tắc an toàn (bắt buộc, áp dụng cho mọi phiên bản)

- Ứng dụng **hỗ trợ**, không thay thế bác sĩ, chuyên gia tâm lý hay thuốc. Không dùng chữ "chữa khỏi" trong sản phẩm.
- Trên mọi trang luôn có nút **"Cần giúp ngay"** dẫn tới số khẩn cấp (115), đường dây hỗ trợ tâm lý và lời khuyên tìm người thân.
- Khi người dùng nói đang rất nặng nề, ứng dụng chuyển sang bài **neo vào thân** (bàn chân, hơi thở, nhìn 5 vật quanh mình) thay vì bài quán sát sâu, vì quán sâu lúc khủng hoảng có thể làm tệ hơn.
- Dữ liệu nhật ký chỉ lưu **trên máy người dùng** (localStorage). Không có tài khoản, không gửi đi đâu.
- Trước khi phát hành rộng: nhờ một chuyên gia tâm lý hoặc bác sĩ tâm thần đọc lại nội dung, và kiểm tra lại các số đường dây nóng.

## 1. Ý tưởng cốt lõi → tính năng

| Ý tưởng | Người dùng trải nghiệm qua |
|---|---|
| Tâm là **cái biết**, không phải thứ được biết | Bài đọc 1 và 5, ẩn dụ *bầu trời và mây* |
| **Cảm xúc** đến, ở, rồi đi | Bài đọc 2 + nhật ký "đến lúc nào, đi lúc nào" |
| **Suy nghĩ** đến rồi đi; ý nghĩ "tôi vô dụng" chỉ là ý nghĩ | Bài đọc 3 + bài tập ghi nhận "đang nghĩ" |
| **Lục căn**: mắt, tai, mũi, lưỡi, thân, ý | Bài đọc 4 + bài tập có hướng dẫn "Sáu cửa" |
| Trầm cảm là thời tiết nặng, không phải bản chất của mình | Bài đọc 6 + nút "Tôi đang không ổn" |

## 2. Lộ trình

### Giai đoạn 1: Bản web thử nghiệm (MVP) ← **đã làm trong thư mục này**
Web tĩnh (HTML/CSS/JS thuần), không cần cài đặt, mở là chạy, dễ đưa lên GitHub Pages.

1. **Trang chủ**: giới thiệu ngắn, lời nhắc an toàn, đường vào 3 phần chính.
2. **Đọc hiểu**: 6 bài ngắn. Mỗi bài có:
   - phần đọc (3–5 phút),
   - mục **"Thử ngay"** (một việc làm trong 1 phút),
   - **câu hỏi đọc hiểu** có giải thích, để kiểm tra người đọc đã thật sự hiểu.
   - Đánh dấu bài đã đọc (lưu trên máy).
3. **Thực hành**
   - **Bầu trời**: bấm vào thứ đang xuất hiện (thấy, nghe, ngửi, nếm, chạm, nghĩ, buồn, lo...). Mỗi lần bấm, một đám mây trôi qua rồi tan. Bộ đếm cho thấy: *đã đến N, đã đi N, cái biết vẫn ở đây*.
   - **Sáu cửa**: đi lần lượt qua 6 căn, mỗi căn khoảng 40 giây, có lời hướng dẫn.
   - **Neo vào thân**: bài 5-4-3-2-1 cho lúc quá nặng nề.
4. **Nhật ký quan sát**: ghi một cảm xúc hoặc suy nghĩ vừa đến, cường độ 1–10, rồi sau đó bấm **"Nó đã đi"**. Theo thời gian, người dùng tự thấy bằng chứng rằng thứ gì cũng đến rồi đi.
5. **Cần giúp ngay**: bảng thông tin khẩn cấp, mở được từ mọi trang.
6. **Hành trình "Chỉ thẳng cái biết"** (ở trang chủ): 15 chặng đọc chậm, chữ hiện từng chữ một, sau mỗi đoạn có khoảng dừng để tự nghiệm. Đi dần từ chữ trên màn hình, âm thanh, thân, cảm xúc, suy nghĩ, rồi chỉ thẳng vào cái đang biết. Nội dung nằm trong `content.js` (mục `journey`).
7. **Hành trình "Suy nghĩ là tàu, bạn là trạm"** (ở trang chủ), cho người hay nghĩ quá nhiều: 13 chặng. Đoàn tàu mang suy nghĩ chạy vào trạm, dừng, rồi rời đi; có chặng tàu dồn dập, và chặng người dùng tự gõ suy nghĩ của mình để nhìn nó rời trạm (không lưu lại). Nội dung trong `content.js` (mục `trainJourney`).
   - Bản 2: 19 chặng, thêm "trạm là lúc này", "vì sao ta cứ nhảy lên tàu", "tàu có vé và tàu chạy vòng", câu tự kiểm tra, và chấm điểm độ ồn của đầu óc trước và sau hành trình (lưu trên máy để xem xu hướng).
8. **Bài đọc 7 "Sống ở thực tại là gì"**: sống ở thực tại không phải ngừng nghĩ, mà là biết mình đang nghĩ; phân biệt lên kế hoạch có chủ đích với nghĩ vòng vòng.
9. **Trạm 1 phút** (Thực hành): 4 bước x 15 giây, dùng ngay lúc nghĩ quá nhiều, kể cả nửa đêm.
10. **Hẹn giờ cho nỗi lo** (Thực hành): cất nỗi lo vào hộp, hẹn 15 phút mỗi ngày để xem lại; đánh dấu nỗi lo đã tự đi hoặc chuyển thành một việc làm được. Chưa có thông báo nhắc (trình xem chặn), người dùng đặt báo thức riêng.
11. **Tài khoản (bản demo)** (`#tai-khoan`): đăng ký / đăng nhập, mật khẩu băm một chiều PBKDF2 (WebCrypto), mỗi tài khoản có kho dữ liệu riêng trên máy (`thaybiet.u.<id>.*`). Vẫn dùng được không cần tài khoản; khi đăng ký có thể chuyển dữ liệu khách vào tài khoản. Chưa đồng bộ giữa các máy.
13. **Bài 6 “Cái biết trông như thế nào?”** (`#doc-bat-nha`, ngay sau bài “Tâm: cái biết”): đọc câu “bất sinh bất diệt, bất cấu bất tịnh, bất tăng bất giảm… vô sắc” của Bát Nhã Tâm Kinh vào cái biết; trích dẫn Phật giáo (Huệ Năng, Lăng Nghiêm, Tăng Chi, Trần Nhân Tông) và Đạo giáo (Trang Tử, Thanh Tĩnh Kinh, Đạo Đức Kinh). Số thứ tự bài giờ tính theo vị trí, id bài giữ nguyên để không mất tiến độ đọc. Các trích dẫn ghi “đại ý” là diễn ý, cần người am hiểu kinh điển soát lại.
12. **Bạn đang ở đâu?** (`#danh-gia`): 26 câu tự đánh giá gồm Tâm trạng (theo PHQ-9), Lo âu (theo GAD-7), Nghĩ quá nhiều (5 câu riêng), Có mặt với hiện tại (5 câu riêng, có câu tính điểm ngược). Câu 9 PHQ-9 > 0 thì hiện ngay màn hình an toàn với số hỗ trợ. Kết quả có mức, lời giải thích, gợi ý bài phù hợp, so sánh với lần trước, lịch sử. **Lưu ý:** bản dịch tiếng Việt chưa được kiểm định; đây là sàng lọc, không phải chẩn đoán. Cần chuyên gia duyệt trước khi dùng rộng.

### Giai đoạn 2: Hoàn thiện web
- Âm thanh chuông và giọng đọc hướng dẫn (Web Speech API hoặc file ghi âm).
- Chế độ PWA: cài lên điện thoại, dùng không cần mạng, nhắc nhở hằng ngày.
- Thống kê nhẹ nhàng: "tuần này bạn đã thấy 23 cảm xúc đến và đi".
- Thêm bài đọc: giấc ngủ, cô đơn, tự trách, lòng tử tế với chính mình.
- Kiểm thử với 5–10 người dùng thật, có chuyên gia đồng hành.

### Giai đoạn 3: Ứng dụng di động (có thể dùng Unity hoặc Flutter/React Native)
- Đưa phần "Bầu trời" thành trải nghiệm hình ảnh/âm thanh phong phú hơn (repo này đang là Unity, có thể tái dùng).
- Đồng bộ dữ liệu tùy chọn (mã hóa đầu cuối), chỉ khi người dùng muốn.
- Tài khoản thật đa thiết bị: chuyển phần đăng nhập sang một backend (ví dụ Firebase Auth + Firestore) khi app được host riêng (trình xem artifact chặn kết nối ra ngoài).

## 3. Cấu trúc mã (Giai đoạn 1)

```
ThayBiet-Web/
├── index.html     # khung trang + điều hướng
├── styles.css     # giao diện dịu mắt, hỗ trợ chế độ tối
├── content.js     # toàn bộ nội dung bài đọc, câu hỏi, hướng dẫn (dễ sửa, không cần biết code)
├── app.js         # định tuyến, bài tập, nhật ký, lưu localStorage
└── PLAN.md        # tài liệu này
```

Chạy thử: mở `index.html` bằng trình duyệt, hoặc chạy `python3 -m http.server` trong thư mục rồi vào `http://localhost:8000`.

## 4. Việc tiếp theo nên làm
1. Bạn đọc lại 6 bài trong `content.js` và sửa giọng văn cho đúng ý mình (đây là phần quan trọng nhất).
2. Xác minh lại số điện thoại hỗ trợ tại nơi bạn ở.
3. Bật GitHub Pages để có link chia sẻ cho vài người dùng thử.
4. Thu thập phản hồi, rồi làm Giai đoạn 2.

## 5. Hệ thống thiết kế (bản 2)
Chọn theo skill UI/UX Pro Max, nhóm sản phẩm "Mental Health App":
- **Phong cách:** Accessible & Ethical + Soft UI: thoáng, dịu, không gây áp lực, không có lời chứng thực hay số liệu bịa.
- **Màu:** tím oải hương `#7C3AED` (bình tĩnh) + xanh lá chánh niệm `#047857` (dấu hiệu "đã đi", "đã hiểu") + đỏ `#B42318` chỉ dành cho trợ giúp khẩn cấp. Chữ đạt tương phản ≥ 4.5:1 ở cả chế độ sáng và tối.
- **Chữ:** Lora (tiêu đề, ấm áp, có chân) + Raleway (nội dung), đều hỗ trợ tiếng Việt. Bài đọc cỡ 18px, dòng tối đa 65 ký tự.
- **Biểu tượng:** một bộ SVG nét 2px, không dùng emoji.
- **Điều hướng:** thanh trên ở máy tính; thanh dưới 4 mục ở điện thoại. Nút "Cần giúp ngay" luôn nằm trên cùng, ở mọi kích thước màn hình.
- **Chạm và bàn phím:** mọi nút ≥ 44px, có viền focus rõ, có link "bỏ qua tới nội dung".
- **Chuyển động:** nhẹ (150–320ms), có ý nghĩa (mây trôi, vòng thở). Khi máy bật "giảm chuyển động", mây chỉ hiện rồi mờ đi tại chỗ. Bài Sáu cửa có nút tạm dừng.
