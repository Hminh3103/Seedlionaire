# Nguồn asset bên thứ ba

Mỗi asset bên thứ ba dùng trong game ghi một dòng ở đây.

| Asset | Tác giả | Nguồn (link) | Giấy phép | Dùng ở đâu |
|-------|---------|--------------|-----------|------------|
| Font LegacyRuntime (Arial) | Unity (font có sẵn trong engine) | Unity built-in | Theo giấy phép Unity | Toàn bộ chữ giao diện |
| Car Kit 3.1 (5 model: delivery, truck, truck-flat, van, tractor) | Kenney | https://kenney.nl/assets/car-kit | CC0 1.0 | Xe tải người thu mua (`Kenney_CarKit/`) |
| LowPoly Farm Buildings (13 model) | Quaternius | https://quaternius.itch.io/lowpoly-farm-buildings | CC0 1.0 | Hàng rào, nhà nền, cối xay gió, tháp nước (`Quaternius_FarmBuildings/`) |
| Stylized Nature MegaKit, bản Standard (một phần model và texture) | Quaternius | https://quaternius.com/packs/stylizednaturemegakit.html | CC0 1.0 | Cây, bụi, cỏ, hoa, đá, sỏi (`Quaternius_NatureMegaKit/`) |
| Factory Kit 3.0 (143 model FBX, đã gộp cả Conveyor Kit) | Kenney | https://kenney.nl/assets/factory-kit | CC0 1.0 | Băng tải, ống, bánh răng, tay robot cho dây chuyền (`Kenney_FactoryKit/`, chưa gắn vào cảnh) |
| Survival Kit 2.0 (80 model FBX) | Kenney | https://kenney.nl/assets/survival-kit | CC0 1.0 | Thùng, xô, thùng gỗ, dụng cụ trang trí (`Kenney_SurvivalKit/`, chưa gắn vào cảnh) |
| Animated Characters Protagonists 1.2 (character-medium, 10 động tác, da criminal-masculine) | Kenney | https://kenney.nl/assets/animated-characters-protagonists | CC0 1.0 | Chú Tư, người thu mua (`Kenney_AnimatedProtagonists/`); da chú Tư `Generated/ChuTu_Kenney/ChuTu_Skin.png` đổi màu từ da gốc bằng `Tools/make_chutu_skin.py` |

## Asset tự làm (không phải bên thứ ba)

- **Âm thanh** (`Assets/Audio/Sfx/*.wav`): tạo bằng tổng hợp số với `Tools/sfx_gen.py`. Không dùng mẫu âm thanh bên ngoài.
- **Model tự dựng bằng Blender** (`Assets/Art/Generated/`): tạo bằng script Python trong `Tools/blender/` (`build_sesame_plant.py` cây mè, `assets_props.py` bó mè/trạm tay/dụng cụ/bàn đóng gói, `assets_machines.py` 15 máy móc, `assets_character.py` chú Tư bản khối cũ, đã thay bằng nhân vật Kenney; `assets_chutu_hat.py` nón lá gắn lên nhân vật Kenney; dùng chung `seedkit.py`), thiết kế theo ảnh ý tưởng tạo bằng Gemini trong `Docs/References/`. Tự làm, không có giấy phép bên thứ ba. Chạy lại script là ra lại đúng model.
- **Hình 3D**: khối hình dựng bằng code trong các script `Assets/Scripts/Editor/*Builder.cs`, vật liệu URP Lit trong `Assets/Materials/Graybox`.
- **Bầu trời, hậu kỳ**: Skybox/Procedural của Unity và Volume URP, cấu hình trong `LookAndSoundBuilder.cs`.

Khi thêm asset Kenney / Quaternius / freesound.org, ghi thêm một dòng vào bảng trên.
