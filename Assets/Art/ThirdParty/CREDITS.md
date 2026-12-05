# Nguồn asset bên thứ ba

Mỗi asset bên thứ ba dùng trong game ghi một dòng ở đây.

| Asset | Tác giả | Nguồn (link) | Giấy phép | Dùng ở đâu |
|-------|---------|--------------|-----------|------------|
| Font LegacyRuntime (Arial) | Unity (font có sẵn trong engine) | Unity built-in | Theo giấy phép Unity | Toàn bộ chữ giao diện |

## Asset tự làm (không phải bên thứ ba)

- **Âm thanh** (`Assets/Audio/Sfx/*.wav`): tạo bằng tổng hợp số với `Tools/sfx_gen.py`. Không dùng mẫu âm thanh bên ngoài.
- **Hình 3D**: khối hình dựng bằng code trong các script `Assets/Scripts/Editor/*Builder.cs`, vật liệu URP Lit trong `Assets/Materials/Graybox`.
- **Bầu trời, hậu kỳ**: Skybox/Procedural của Unity và Volume URP, cấu hình trong `LookAndSoundBuilder.cs`.

Khi thêm asset Kenney / Quaternius / freesound.org, ghi thêm một dòng vào bảng trên.
