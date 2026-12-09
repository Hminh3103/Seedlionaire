import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
src, out_big, out_small = sys.argv[1:4]
W, H = 1260, 1000
img = Image.open(src).convert("RGBA").resize((W, H))

# làm tối nhẹ phần trên cho chữ nổi + viền tối 4 góc
shade = Image.new("L", (W, H), 0)
d = ImageDraw.Draw(shade)
for y in range(H):
    a = int(150 * max(0.0, 1 - y / 420) ** 1.6)
    d.line([(0, y), (W, y)], fill=a)
img = Image.alpha_composite(img, Image.merge("RGBA", (Image.new("L", (W, H), 40),) * 3 + (shade,)))
vig = Image.new("L", (W, H), 0)
ImageDraw.Draw(vig).ellipse((-260, -200, W + 260, H + 260), fill=255)
vig = vig.filter(ImageFilter.GaussianBlur(120))
dark = Image.new("RGBA", (W, H), (30, 15, 5, 255))
img = Image.composite(img, dark, vig.point(lambda v: 60 + v * 195 // 255))

def text_center(draw, y, s, font, fill, stroke, sw, shadow=True):
    w = draw.textlength(s, font=font)
    x = (W - w) / 2
    if shadow:
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).text((x + 8, y + 10), s, font=font, fill=(0, 0, 0, 150), stroke_width=sw, stroke_fill=(0, 0, 0, 150))
        sh = sh.filter(ImageFilter.GaussianBlur(6))
        img.alpha_composite(sh)
    ImageDraw.Draw(img).text((x, y), s, font=font, fill=fill, stroke_width=sw, stroke_fill=stroke)

title = ImageFont.truetype("C:/Windows/Fonts/ariblk.ttf", 118)
text_center(ImageDraw.Draw(img), 46, "SEEDLIONAIRE", title, (255, 236, 160), (70, 30, 8), 9)

# dải phụ đề
sub = ImageFont.truetype("C:/Windows/Fonts/ariblk.ttf", 46)
s = "A BILLION SESAME PACKS"
d = ImageDraw.Draw(img)
w = d.textlength(s, font=sub)
bx0, by0 = (W - w) / 2 - 34, 212
d.rounded_rectangle((bx0, by0, bx0 + w + 68, by0 + 78), radius=22, fill=(196, 52, 34), outline=(255, 236, 160), width=5)
d.text(((W - w) / 2, by0 + 10), s, font=sub, fill=(255, 250, 235))

# nhãn tròn "1.000.000.000" nghiêng ở góc dưới phải
st = Image.new("RGBA", (380, 380), (0, 0, 0, 0))
sd = ImageDraw.Draw(st)
sd.ellipse((20, 20, 360, 360), fill=(255, 205, 40), outline=(120, 60, 10), width=12)
sd.ellipse((46, 46, 334, 334), outline=(200, 120, 20), width=5)
f1 = ImageFont.truetype("C:/Windows/Fonts/ariblk.ttf", 33)
f2 = ImageFont.truetype("C:/Windows/Fonts/ariblk.ttf", 54)
for txt, f, y in (("GOAL:", f1, 105), ("1,000,000,000", f1, 150), ("PACKS!", f2, 196)):
    tw = sd.textlength(txt, font=f)
    sd.text(((380 - tw) / 2, y), txt, font=f, fill=(110, 45, 10))
st = st.rotate(14, resample=Image.BICUBIC, expand=False)
shadow = Image.new("RGBA", st.size, (0, 0, 0, 0))
shadow.putalpha(st.getchannel("A").point(lambda a: a * 120 // 255))
shadow = shadow.filter(ImageFilter.GaussianBlur(10))
px, py = W - 410, H - 400
img.alpha_composite(shadow, (px + 10, py + 14))
img.alpha_composite(st, (px, py))

img = img.convert("RGB")
img.save(out_big)
img.resize((630, 500), Image.LANCZOS).save(out_small)
