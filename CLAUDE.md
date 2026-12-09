# CLAUDE.md — Game Mè 1 Tỷ Gói

File này cho Claude biết dự án là gì và làm việc thế nào. Đọc hết trước khi sửa bất cứ thứ gì.

## Dự án là gì

Game mô phỏng 3D góc nhìn thứ nhất, thể loại **Simulation / Casual / Indie**, phong cách hoạt hình 3D tươi sáng kiểu đất sét (claymation), hài hước, châm biếm nhẹ.

Người chơi là một nông dân trồng mè, mục tiêu **bán đủ 1.000.000.000 gói mè**. Lúc đầu làm mọi thứ bằng tay, sau đó nâng cấp dần lên dụng cụ, máy móc, rồi dây chuyền tự động. Con số 1 tỷ cố tình phi lý: làm tay thì không bao giờ tới, nên người chơi buộc phải tự động hóa.

Tham chiếu chính: **Potato Please** (Golden Horn Studios, 2026). Game này bắt đầu bằng gọt khoai tay trong góc nhìn thứ nhất có vật lý, rồi chuyển dần sang xử lý hàng loạt và tự động hóa.

Bản thiết kế đầy đủ: https://claude.ai/artifact/2ZL7VPf2pUyh1UiaDhTtie

## Vòng chơi

1. **Thu hoạch**: cắt cây mè, gom thành bó.
2. **Sơ chế**: đập lấy hạt, sàng sảy, rang.
3. **Đóng gói** (TRỌNG TÂM): múc mè, đổ vào túi, ép miệng túi, dán nhãn.
4. **Người thu mua**: đổi gói lấy tiền, bộ đếm tiến dần về 1 tỷ.
5. **Nâng cấp**: tay không → dụng cụ → máy → dây chuyền, cho từng công đoạn. Rồi quay lại bước 1, nhanh hơn.

Đóng gói là công đoạn đầu tư nhiều nhất về cảm giác tay: vật lý, âm thanh, hiệu ứng. Khi đã tự động hóa hết, người chơi vẫn luôn có thể tự tay đóng một gói cho vui.

## Phạm vi bản v1

- **Chỉ PC (Windows)**, phát hành trên Steam. Chuột và bàn phím, góc nhìn thứ nhất.
- Một khu nông trại: ruộng mè, sân phơi, nhà kho đóng gói, cổng giao hàng.
- Một loại mè, khoảng 4–5 cấp tự động hóa mỗi công đoạn, một nhân vật người thu mua.
- Tiếng Việt và tiếng Anh.
- **KHÔNG làm trong v1**: mobile, chơi mạng, nông sản khác, hình tự làm toàn bộ bằng Blender. (Được dùng Blender cho những vật không có bản CC0: cây mè, dụng cụ, máy móc. Script dựng đặt ở `Tools/blender/`, model xuất ra `Assets/Art/Generated/`.)

Mobile sẽ làm sau, nên code phải chuyển được sang mobile (xem quy tắc kỹ thuật).

## Giai đoạn hiện tại

**Chờ chơi thử: Cổng 2.** Claude đã làm liền từ giai đoạn 1 tới 4 theo yêu cầu của người làm game (05/12/2026). Cổng 1 đã qua; Cổng 2 cần người làm game chơi thử và xác nhận.

Việc cần làm:
- Mở `Assets/Scenes/Farm.unity`, bấm Play, chơi từ đầu.
- Cổng 2: chơi tiếp tới khi tự động hóa. Có chỗ nào kẹt, phải chờ quá lâu, hay chán không? Số liệu cân bằng sửa trong `Tools/balance.json`, chạy `python Tools/balance_sim.py`, rồi bấm menu "Seedlionaire/Apply Balance JSON".
- Cảnh được dựng bằng code: sửa xong builder thì bấm "Seedlionaire/Build Farm Scene" (và "Build Packing Prototype Scene").
- Bản chơi thử trên itch.io: menu "Seedlionaire/Release/Build Windows (itch.io)" (`Assets/Scripts/Editor/ReleaseBuilder.cs`) build ra `Builds/Windows/` và nén thành `Builds/Seedlionaire-[phiên bản]-windows.zip`. Nhớ tăng phiên bản ở Project Settings → Player trước mỗi lần đăng. Tên công ty "Seedlionaire Team" quyết định chỗ lưu file save: phát hành rồi thì không đổi nữa.

Sau khi qua Cổng 2: giai đoạn 5, lên Steam (tài khoản Steamworks, trang cửa hàng, bản build Windows, thay font và có thể thêm model Kenney/Quaternius).

Lộ trình: 0 Học nền tảng → 1 Bản thử đóng gói → [Cổng 1] → 2 Đủ vòng chơi → 3 Tự động hóa và cân bằng → [Cổng 2] → 4 Hình ảnh, âm thanh, hài hước → 5 Lên Steam.

### Tiến độ

- [ ] 0. Học nền tảng
- [x] 1. Bản thử đóng gói
- [x] Cổng 1: đóng gói có vui không?
- [x] 2. Đủ vòng chơi
- [x] 3. Tự động hóa và cân bằng
- [ ] Cổng 2: chơi hết tới 1 tỷ, không chỗ nào kẹt hay chán quá lâu (chờ người làm game chơi thử)
- [x] 4. Hình ảnh, âm thanh, hài hước (bản đầu: âm thanh tự tổng hợp, hình vẫn là khối dựng bằng code)
- [ ] 5. Lên Steam

### Quy tắc tự cập nhật giai đoạn

Claude tự cập nhật mục "Giai đoạn hiện tại" và "Tiến độ" trong file này, theo các bước:

1. Khi mọi việc của giai đoạn đã xong, game chạy được và Console không còn lỗi đỏ, tóm tắt cho người làm game những gì đã hoàn thành và hỏi: "Giai đoạn này xong chưa, chuyển sang giai đoạn tiếp theo nhé?"
2. **Cổng kiểm tra** (Cổng 1, Cổng 2) chỉ được đánh dấu qua khi người làm game xác nhận đã chơi thử và thấy đạt. Claude không tự quyết định cổng đã qua.
3. Khi được xác nhận:
    - đánh dấu `[x]` cho giai đoạn (và cổng, nếu có) vừa xong trong "Tiến độ";
    - viết lại mục "Giai đoạn hiện tại": tên giai đoạn mới, mục tiêu, việc cần làm, và cổng kiểm tra kế tiếp (nếu có);
    - thêm một dòng vào "Nhật ký giai đoạn" bên dưới.
4. Nếu người làm game nói chưa đạt, ở lại giai đoạn cũ và ghi lý do vào "Nhật ký giai đoạn".
5. Gợi ý commit Git ngay sau khi cập nhật file này.

### Nhật ký giai đoạn

(Mỗi dòng: ngày · giai đoạn · kết quả · ghi chú ngắn.)

- 05/12/2026 · Giai đoạn 1 · xong · bàn đóng gói vật lý: múc, đổ, ép túi, dán nhãn, bán. Chưa qua Cổng 1.
- 05/12/2026 · Giai đoạn 2–3 · xong · nông trại đủ 5 công đoạn, 5 cấp mỗi công đoạn, mở rộng máy, thương hiệu, tự lưu, tính bù vắng mặt. Mô phỏng cân bằng: khoảng 3,7 giờ tới 1 tỷ gói. Chưa qua Cổng 2.
- 05/12/2026 · Giai đoạn 4 · xong (bản đầu) · 49 âm thanh tự tổng hợp + âm nền, bầu trời, hậu kỳ, sửa giao diện. Người làm game cho phép làm liền không dừng ở cổng; hai cổng chờ chơi thử.
- 05/12/2026 · Cổng 1 · đạt · người làm game chơi thử và xác nhận đóng gói vui.

## Công nghệ

- **Unity 6 LTS**, render pipeline **URP**, ngôn ngữ **C#**.
- **Input System** mới của Unity (không dùng `Input.GetKey` kiểu cũ).
- Kết nối Claude với Unity Editor qua MCP for Unity (CoplayDev).
- Git để quản lý phiên bản.

## Quy tắc kỹ thuật

- **Tách input khỏi logic game.** Logic không đọc chuột hay phím trực tiếp, mà nhận lệnh như "nhặt", "đổ", "ép túi" từ một lớp input riêng. Sau này chỉ cần thay lớp input bằng chạm và kéo cho mobile.
- **Số lớn:** tổng số gói và tiền dùng `long` hoặc `double`, không dùng `int`. Hiển thị dạng rút gọn (1,2 triệu; 3,4 tỷ).
- **Dữ liệu nâng cấp** (giá, tốc độ, cấp) đặt trong ScriptableObject, không viết cứng trong code, để dễ cân bằng.
- **Tự động lưu** trên máy. Dây chuyền chạy tiếp khi người chơi vắng mặt: tính bù sản lượng khi mở lại game.
- Cấu trúc thư mục trong `Assets/`:
  - `Scripts/` (chia theo `Core/`, `Input/`, `Harvest/`, `Processing/`, `Packing/`, `Economy/`, `Upgrades/`, `UI/`)
  - `Scenes/`, `Prefabs/`, `ScriptableObjects/`, `Materials/`, `Art/ThirdParty/`, `Audio/`
- Tên class và biến bằng tiếng Anh. Comment và chữ hiển thị cho người chơi có thể bằng tiếng Việt; chữ hiển thị phải qua hệ thống đa ngôn ngữ, không viết cứng.

## Asset

- Ưu tiên asset miễn phí giấy phép CC0: **Kenney** (kenney.nl), **Quaternius** (quaternius.com). Âm thanh: Kenney, freesound.org.
- Thiếu thì dùng **GPT** tạo ảnh 2D (nhãn gói mè, icon, giao diện, ảnh ý tưởng). Vật thể 3D thì đi GPT → công cụ ảnh-thành-3D → dọn lỗi.
- Ghi nguồn và giấy phép của mọi asset bên thứ ba vào `Assets/Art/ThirdParty/CREDITS.md`.
- Không thêm asset trả phí khi chưa hỏi người làm game.

## Cách làm việc với người làm game

- Người làm game **mới bắt đầu với Unity và C#**, làm một mình. Giải thích ngắn gọn, bằng tiếng Việt, những gì bạn vừa làm và vì sao.
- Làm từng bước nhỏ, mỗi bước chơi thử được. Sau mỗi bước, nói rõ cần bấm Play và thử cái gì.
- Kiểm tra Console sau mỗi thay đổi; sửa hết lỗi đỏ trước khi báo xong.
- Gợi ý commit Git sau mỗi bước chạy được.
- Không thêm tính năng ngoài giai đoạn hiện tại. Có ý hay thì ghi vào mục "Ý tưởng để sau" bên dưới và hỏi trước.
- Hài hước nhẹ nhàng, không xúc phạm hay chế giễu nông dân thật.

## Ý tưởng để sau

(Ghi các ý tưởng phát sinh ở đây, chưa làm.)

- Thay khối hình bằng model CC0 (Kenney Farm Kit, Quaternius) cho nhà kho, xe tải, máy móc, chú Tư. (06/12/2026: đã thêm hàng rào, cây cỏ, nhà nền, xe tải qua `ArtLibrary.cs`; cây mè dựng bằng Blender, chưa gắn vào cảnh; còn dụng cụ, máy móc, chú Tư. 09/12/2026: muôi, túi mè, miệng ép, chồng túi dựng bằng Blender (`assets_props.py`: SesameBag, SesameBagSeal, BagStack; muôi dùng model Scoop có sẵn, kiểu muỗng xúc máng đổ ra mũi) và đã gắn vào bàn đóng gói.)
- Font tiếng Việt riêng có giấy phép OFL (vd. Baloo 2, Be Vietnam Pro) đặt ở `Assets/Resources/Fonts/GameFont`.
- Nhạc nền nhẹ (hiện chỉ có tiếng gió và chim).
- Shader kiểu đất sét (viền tối, vân tay mờ) thay cho URP Lit.
