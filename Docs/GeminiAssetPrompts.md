# Prompt nhờ Gemini tạo asset — Mè 1 Tỷ Gói

Những vật thể này không có trong các bộ asset CC0 miễn phí (Kenney, Quaternius), nên cần tự tạo.

## Quy trình

1. **Gemini tạo ảnh** từ prompt bên dưới. Mỗi lần một vật, nền trắng, thấy trọn vật thể.
   - Mẹo: gửi kèm ảnh chụp cảnh hiện tại (nông trại có cây Quaternius, xe Kenney) và nói "match this style" để màu và độ khối khớp.
   - Ảnh nào ưng thì bảo Gemini vẽ thêm **góc nhìn khác** của *cùng* vật đó (mặt trước, mặt bên, mặt sau). Công cụ 3D dựng chuẩn hơn khi có nhiều góc.
2. **Chuyển ảnh thành 3D** bằng công cụ image-to-3D (vd. Meshy, Tripo, Hunyuan3D). Xuất **FBX hoặc GLB**, khoảng **3.000–15.000 tam giác** mỗi vật, có texture.
   - ⚠️ Đọc kỹ điều khoản bản miễn phí của công cụ: có cho **dùng thương mại** (bán trên Steam) không, có bắt ghi nguồn không.
3. **Đưa vào dự án**: chép vào `Assets/Art/Generated/<TênVật>/` (vd. `Assets/Art/Generated/SesamePlant/SesamePlant.fbx`), rồi báo Claude để gắn vào builder và chỉnh kích thước.
4. Ghi công cụ đã dùng vào `Assets/Art/ThirdParty/CREDITS.md` (mục asset tự làm).

**Bộ phận chuyển động** (bánh xe, cánh quạt, bánh răng, đĩa quay, cây chày, xẻng): trong game các phần này đang tự quay bằng code. Tốt nhất tạo **thân máy riêng, bộ phận quay riêng** (prompt có ghi "separate part"). Nếu khó thì cứ tạo nguyên khối, Claude sẽ giữ phần quay bằng khối code đặt lên trên.

---

## Đoạn phong cách chung (dán vào ĐẦU mọi prompt)

```
Stylized low-poly 3D game asset, cute chunky proportions, soft rounded bevels, slight handmade claymation feel,
bright cheerful saturated colors with flat shading and simple painted textures, matching the style of
Quaternius and Kenney low-poly packs. Single object only, centered, full object visible, three-quarter
isometric view from slightly above, plain pure white background, no ground plane, no cast shadow, no text,
no logo, no people, no extra props. Clean silhouette suitable for image-to-3D conversion.
```

Khi muốn vẽ thêm góc khác của cùng vật: `Same object, exact same design and colors, shown from the front / from the side / from the back.`

---

## 1. Ruộng mè (quan trọng nhất)

### 1.1 Cây mè trưởng thành — `SesamePlant` (cao ~1,1 m)
```
A single mature sesame plant (Sesamum indicum) ready for harvest: 3 slender upright green stalks growing from
one base, each stalk lined with many small elongated four-sided seed pods (pale green turning golden-tan),
a few broad oval leaves near the top and middle, small white-pink tubular flowers at the very top.
Height about 1.1 m. Cartoon proportions, pods slightly oversized so they read well from first-person view.
```
*Ghi chú:* cây mọc lại bằng cách co giãn trong code, nên chỉ cần 1 model.

### 1.2 Bó mè đã cắt — `SesameBundle` (dài ~0,7 m)
```
A bundle of freshly cut sesame stalks lying upright, tied in the middle with a twisted straw rope, golden-green
stalks with seed pods at the top end, cut ends at the bottom. About 0.7 m tall, 0.25 m wide. Cute and chunky,
easy to pick up in a game.
```

---

## 2. Trạm làm tay (cấp 0, dây chuyền tay sát tường nhà kho)

### 2.1 Thùng đập mè — `ThreshTub` (1,3 × 1,1 × 0,7 m)
```
A rustic wooden threshing tub: low open rectangular box made of thick wooden planks with iron corner brackets,
filled halfway with dry golden sesame stalks and loose seeds. Separate part: a simple wooden flail
(long handle with a shorter swinging beater joined by a leather strap) leaning against the side.
```

### 2.2 Nong sảy tre trên chân — `WinnowStand` (1 × 0,8 × 0,9 m)
```
A traditional Vietnamese round woven bamboo winnowing tray (nong / nia) resting on a small sturdy wooden stand,
a thin layer of beige sesame seeds in the tray. Visible woven bamboo pattern. Separate part: the tray itself
so it can shake.
```

### 2.3 Bếp rang mè — `RoastStove` (0,9 × 0,9 × 1 m)
```
A small rustic clay-brick stove with an open fire mouth showing orange flames, a wide black cast-iron wok on top
filled with golden toasted sesame seeds, a little wisp of steam. Separate part: a wooden stirring paddle.
```

---

## 3. Dụng cụ (cấp 1) — mỗi cái đặt trên một thùng gỗ nhỏ có ngôi sao xoay

### 3.1 Liềm bén — `Tool_Sickle`
```
A shiny sharp farm sickle: curved polished steel crescent blade with a sparkle highlight, wrapped wooden handle
with a red cloth grip. Hero item, slightly exaggerated and gleaming. About 0.5 m long.
```

### 3.2 Chày đôi — `Tool_DoubleFlail`
```
A double wooden threshing flail: two beaters joined to one long handle with leather straps and brass rings,
upgraded and fancy-looking, polished wood. About 1.2 m long.
```

### 3.3 Nong tre xịn — `Tool_PremiumTray`
```
A premium round woven bamboo winnowing tray with a decorative red and gold painted rim and neat tight weave,
looks like a luxury upgrade. About 0.8 m across.
```

### 3.4 Xẻng gỗ thần — `Tool_MagicPaddle`
```
A legendary wooden roasting paddle: long smooth wooden handle, wide flat blade with carved swirl patterns
and a faint warm golden glow, a small ribbon tied near the grip. About 1 m long. Humorous "magic item" vibe.
```

### 3.5 Muỗng bự — `Tool_GiantScoop`
```
A comically oversized metal grain scoop with a chunky wooden handle, bright stainless steel, rounded deep bowl,
about 0.6 m long. Funny but practical.
```

---

## 4. Máy móc (cấp 2 → 4) — vui, châm biếm nhẹ, càng lên cấp càng phi lý

Màu nhấn mỗi công đoạn: **Gặt = xanh lá**, **Tuốt = xanh dương**, **Sảy = vàng**, **Rang = đỏ cam**, **Đóng gói = tím**. Thêm câu `Main accent color: <màu>.` vào cuối prompt để cả dàn máy cùng tông.

### Gặt (Harvest) — xanh lá
**4.1 Máy gặt mini — `Harvest_L2`** (~1,1 × 1,4 m, chạy quanh ruộng)
```
A tiny cute compact harvester machine for a small farm: rounded green body, small glass driver cab,
a yellow spinning reel at the front for cutting stalks, four chunky little wheels. Toy-like and friendly.
Separate parts: front reel, wheels. Main accent color: green.
```
**4.2 Đoàn máy gặt — `Harvest_L3`** (~1,6 × 1,4 × 2 m)
```
A bigger green combine harvester with a wide cutting header, a grain tank on top with a curved unloading pipe,
a short chimney puffing smoke, gears visible on the side panel. Sturdy and busy-looking.
Separate parts: cutting reel, side gears. Main accent color: green.
```
**4.3 Máy gặt vệ tinh — `Harvest_L4`** (~2,2 m rộng, cao ~4 m)
```
An absurd sci-fi harvesting tower: metal base with a tall green rotating tower, a large yellow satellite dish
on top and a glowing cyan orb floating above it, beaming down a soft tractor-beam light. Ridiculous
over-engineered farm tech, playful not scary. Separate parts: tower, dish, orb. Main accent color: green.
```

### Tuốt (Thresh) — xanh dương
**4.4 Máy tuốt mè — `Thresh_L2`** (~1,1 m khối)
```
A small boxy threshing machine: metal body with a blue stripe, an input hopper on top stuffed with sesame stalks,
a big hand-crank flywheel on the side, a little chute pouring seeds out the front.
Separate part: flywheel. Main accent color: blue.
```
**4.5 Dây chuyền tuốt — `Thresh_L3`** (~1,6 × 1,6 × 1,4 m + băng tải)
```
A medium industrial threshing line: blue machine body with a white control panel, two yellow gears turning on
the front, a chimney on top, a short black conveyor belt coming out the front carrying sacks of seeds.
Separate parts: gears, chimney. Main accent color: blue.
```
**4.6 Lốc xoáy tuốt mè — `Thresh_L4`** (cao ~4 m)
```
An absurd "tornado thresher": a heavy metal base with a tall blue glass cylinder containing a swirling cartoon
tornado of sesame stalks and seeds, a yellow spinning disc on top and a glowing cyan orb. Over-the-top and funny.
Separate parts: tornado tower, top disc, orb. Main accent color: blue.
```

### Sảy (Winnow) — vàng
**4.7 Quạt sảy điện — `Winnow_L2`**
```
A small electric winnowing machine: boxy metal housing with a big round fan grille on the side, a hopper on top,
seeds falling into a tray below, chaff puffing out the back. Separate part: fan blades.
Main accent color: yellow.
```
**4.8 Đường hầm gió — `Winnow_L3`**
```
A long yellow wind-tunnel winnower: horizontal tube with several fans, a control panel with dials, a chimney,
seeds dropping onto a conveyor belt underneath. Separate parts: fans, gears. Main accent color: yellow.
```
**4.9 Máy sảy phản trọng lực — `Winnow_L4`**
```
An absurd anti-gravity winnower: metal base, a tall yellow tower with sesame seeds floating upward in a glowing
column, a spinning dish on top and a hovering cyan orb. Silly sci-fi farm gadget.
Separate parts: tower, dish, orb. Main accent color: yellow.
```

### Rang (Roast) — đỏ cam
**4.10 Lò rang quay — `Roast_L2`**
```
A small rotary drum roaster: red-orange rotating metal drum on a stand over a gas burner with blue flames,
a little thermometer dial, toasted sesame spilling into a tray. Separate part: drum.
Main accent color: red-orange.
```
**4.11 Lò rang băng tải — `Roast_L3`**
```
A conveyor-belt roasting oven: long red-orange oven box with a glowing window showing golden seeds inside,
a chimney with smoke, two yellow gears on the front, a black conveyor belt carrying roasted seeds out.
Separate parts: gears, chimney. Main accent color: red-orange.
```
**4.12 Lò rang mặt trời — `Roast_L4`**
```
An absurd solar roaster: metal base, a tall red-orange tower topped with a giant mirrored parabolic solar dish
focusing a bright beam, a glowing orange-cyan orb hovering above. Comically over-engineered.
Separate parts: tower, dish, orb. Main accent color: red-orange.
```

### Đóng gói (Pack) — tím (thu nhỏ 0,7 lần khi đặt)
**4.13 Máy đóng gói — `Pack_L2`**
```
A compact sesame packing machine: purple metal box with a funnel on top full of seeds, a heat-sealing press,
small clear plastic sesame packs dropping out the front onto a tray. Separate part: side wheel.
Main accent color: purple.
```
**4.14 Robot đóng gói — `Pack_L3`**
```
A cute packing robot station: purple machine body with two friendly robotic arms holding a sesame pack,
a white screen face with a smile, a chimney, a short conveyor belt with packs.
Separate parts: arms, gears. Main accent color: purple.
```
**4.15 Máy in gói mè 4D — `Pack_L4`**
```
An absurd "4D sesame pack printer": metal base, a tall purple tower with holographic sesame packs appearing
in midair, a spinning dish on top and a glowing cyan orb. Silly futuristic, playful.
Separate parts: tower, dish, orb. Main accent color: purple.
```

---

## 5. Bàn đóng gói (TRỌNG TÂM, nhìn gần nên cần đẹp nhất)

### 5.1 Thùng chứa mè — `SeedBin` (0,5 × 0,45 × 0,3 m, mở nắp)
```
An open-top wooden bin full to the brim with beige roasted sesame seeds, sturdy planks, rounded edges,
a little metal label plate on the front (blank). Close-up hero prop.
```

### 5.2 Máy ép miệng túi — `HeatSealer` (dài ~0,35 m)
```
A small tabletop impulse heat sealer: white-and-red plastic body, long hinged press arm with a red handle,
a thin glowing orange heating strip, a small dial. Simple, friendly, chunky. Separate part: press arm.
```

### 5.3 Thùng giao hàng — `DeliveryCrate` (0,56 × 0,56 × 0,32 m, mở nắp)
```
An open-top green plastic produce crate with ventilation slots and side handle holes, empty, chunky rounded edges.
```

### 5.4 Muỗng múc mè — `Scoop` (dài ~0,3 m)
```
A small hand-held metal scoop for grains with a short wooden handle, rounded bowl, slightly worn and friendly.
```

*Ghi chú:* túi mè đang dùng vật lý và đổi mức đầy trong code, nên tạm giữ khối code. Nhãn dán làm bằng ảnh 2D (mục 7).

---

## 6. Người thu mua chú Tư (tuỳ chọn) — `Buyer_ChuTu` (cao ~1,7 m)

```
A friendly middle-aged Vietnamese countryside sesame trader, cartoon low-poly character, warm smile, thick
black mustache, conical straw hat (nón lá), light blue short-sleeve shirt, dark trousers, sandals, holding a
small notebook. Standing in a neutral A-pose, arms slightly away from body, front view, full body.
Respectful and charming, not a caricature.
```
*Ghi chú:* muốn nhân vật cử động thì sau khi có model 3D, đưa qua **Mixamo** (miễn phí) để gắn xương và lấy hoạt ảnh vẫy tay, gật đầu.

---

## 7. Ảnh 2D (Gemini làm trực tiếp, không cần 3D)

### 7.1 Nhãn gói mè — `Label` (vuông 1024×1024, nền trong suốt hoặc trắng)
```
A cheerful product label for a small pack of roasted sesame seeds, flat 2D vector style, warm cream background,
a cute cartoon sesame seed mascot with a big smile, golden sesame pods border, bold rounded empty banner area
for a brand name (leave the banner blank, no text). Bright, friendly, handmade farm brand feeling. Square.
```

### 7.2 Icon nâng cấp (20 icon: 5 công đoạn × 4 cấp) — vuông 512×512
```
Game UI icon, flat 2D cartoon style with thick soft outline, rounded square badge with a <màu nhấn> background,
centered illustration of: <tên vật, vd. "a shiny curved sickle">. Simple, readable at small size, no text.
```
Thay `<tên vật>` lần lượt theo tên ở mục 3 và 4.
