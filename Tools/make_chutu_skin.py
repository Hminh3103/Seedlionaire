"""Tạo da chú Tư từ da criminal-masculine của Kenney Animated Characters Protagonists (CC0):
áo xanh ngắn tay, quần xám xanh, dép, mặt hiền (mắt tròn, lông mày ngang, miệng cười).
Toạ độ pixel tính cho ảnh 1024x1024 của Kenney; vùng tay áo lấy từ UV của character-medium.

Chạy:  python Tools/make_chutu_skin.py
       (hoặc chỉ rõ:  python Tools/make_chutu_skin.py <da_goc.png> <da_ra.png>)
"""
import sys
from PIL import Image, ImageDraw
import os
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Assets/Art/ThirdParty/Kenney_AnimatedProtagonists/Skins/criminal-masculine.png")
out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(ROOT, "Assets/Art/Generated/ChuTu_Kenney/ChuTu_Skin.png")
os.makedirs(os.path.dirname(out), exist_ok=True)
im = Image.open(src).convert("RGBA")
px = im.load()
W, H = im.size
skin = px[290, 232]
def near(c, ref, tol):
    return all(abs(c[i] - ref[i]) <= tol for i in range(3))
def region(x0, y0, x1, y1, fn):
    for y in range(y0, y1):
        for x in range(x0, x1):
            px[x, y] = fn(px[x, y])
SHIRT, SHIRT_D, PANTS, PANTS_D, SANDAL = (112, 172, 232, 255), (70, 120, 196, 255), (88, 102, 132, 255), (66, 78, 104, 255), (70, 72, 78, 255)
def shirt(c):
    if c[0] > 225 and c[1] > 225 and c[2] > 225: return SHIRT
    if c[1] > c[0] + 40 and c[1] > c[2]: return SHIRT_D        # viền xanh lá -> xanh đậm
    if 180 < c[0] < 225 and abs(c[0] - c[2]) < 20: return (235, 238, 245, 255)  # nút áo
    return c
def pants(c):
    if c[0] > 225 and c[1] > 225 and c[2] > 225: return PANTS
    if c[0] > 170 and abs(c[0] - c[2]) < 20: return PANTS_D
    return c
def shoes(c):
    if c[0] > 200 and c[1] > 200 and c[2] > 200: return SANDAL
    if c[0] > 150 and abs(c[0] - c[2]) < 25 and c[0] < 225: return (95, 98, 105, 255)
    return c
region(0, 490, 630, 1024, shirt)
region(612, 760, 1024, 1024, pants)
region(636, 0, 822, 524, shoes)
d = ImageDraw.Draw(im)
# xoá lông mày cau có và vết sẹo, vẽ lông mày hiền + miệng cười
for box in ((262, 188, 314, 222), (330, 182, 384, 220), (352, 216, 380, 258)):
    d.rectangle(box, fill=skin)
BROW = (40, 26, 26, 255)
d.rounded_rectangle((268, 188, 306, 198), radius=5, fill=BROW)
d.rounded_rectangle((338, 186, 376, 196), radius=5, fill=BROW)
EYE = (30, 22, 22, 255)
d.ellipse((279, 211, 296, 229), fill=EYE)
d.ellipse((348, 209, 365, 227), fill=EYE)
d.ellipse((283, 214, 287, 218), fill=(255, 255, 255, 255))
d.ellipse((352, 212, 356, 216), fill=(255, 255, 255, 255))
d.rectangle((312, 272, 332, 284), fill=skin)
d.arc((306, 266, 338, 290), start=20, end=160, fill=(150, 60, 50, 255), width=4)
# áo ngắn tay: tô cẳng tay thành màu da (dải tay áo: v 0.20-0.36 trên UV; tay trái u >= 0.485, tay phải u <= 0.135)
armskin = px[930, 300]
y0, y1 = int((1 - 0.365) * H), int((1 - 0.195) * H)
d.rectangle((int(0.485 * W), y0, int(0.62 * W), y1), fill=armskin)
d.rectangle((0, y0, int(0.135 * W), y1), fill=armskin)
d.rectangle((int(0.475 * W), y0, int(0.485 * W), y1), fill=SHIRT_D)  # gấu tay áo
d.rectangle((int(0.135 * W), y0, int(0.145 * W), y1), fill=SHIRT_D)
im.save(out)
print("saved", out)
