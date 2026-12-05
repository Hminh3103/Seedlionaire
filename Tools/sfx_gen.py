"""
Tạo hiệu ứng âm thanh cho game bằng tổng hợp số (không cần file bên ngoài, không vướng bản quyền).
Chạy:  python Tools/sfx_gen.py
Kết quả: Assets/Audio/Sfx/<id>_<n>.wav  (mono, 44.1 kHz, 16-bit)
Sau đó trong Unity bấm menu "Seedlionaire/Build Sfx Library" để gắn vào game.
"""
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Audio", "Sfx")
rng = np.random.default_rng(1234)


# ---------- khối cơ bản ----------
def t_axis(dur):
    return np.arange(int(SR * dur)) / SR


def env(dur, attack=0.005, decay=None, curve=4.0):
    """Bao âm: lên nhanh rồi tắt dần theo hàm mũ."""
    t = t_axis(dur)
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    d = np.exp(-curve * t / (decay or dur))
    return a * d


def sine(freq, dur, phase=0.0):
    t = t_axis(dur)
    if callable(freq):
        f = freq(t)
        return np.sin(2 * np.pi * np.cumsum(f) / SR + phase)
    return np.sin(2 * np.pi * freq * t + phase)


def tri(freq, dur):
    t = t_axis(dur)
    return 2 * np.abs(2 * ((t * freq) % 1) - 1) - 1


def square(freq, dur, duty=0.5):
    t = t_axis(dur)
    return np.where((t * freq) % 1 < duty, 1.0, -1.0)


def noise(dur):
    return rng.uniform(-1, 1, int(SR * dur))


def lowpass(x, cutoff):
    """Lọc thông thấp một cực (đủ dùng cho hiệu ứng)."""
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def pad(x, dur):
    n = int(SR * dur)
    return np.concatenate([x, np.zeros(max(0, n - len(x)))])[:n] if n > len(x) else x


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[: len(p)] += p
    return out


def at(x, offset):
    return np.concatenate([np.zeros(int(SR * offset)), x])


def note(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def pluck(freq, dur=0.35, bright=0.4):
    """Tiếng gảy/chuông nhỏ dễ thương: sóng sin + bồi âm, tắt dần."""
    x = sine(freq, dur) + bright * 0.5 * sine(freq * 2, dur) + bright * 0.25 * sine(freq * 3, dur)
    return x * env(dur, 0.003, dur, 5)


def normalize(x, peak=0.85):
    m = np.max(np.abs(x)) or 1.0
    # cắt bớt đầu đuôi tĩnh và làm mượt 3ms cuối để không bị "tách"
    fade = min(len(x), int(SR * 0.003))
    x = x / m * peak
    x[-fade:] *= np.linspace(1, 0, fade)
    return x


def save(name, x):
    os.makedirs(OUT, exist_ok=True)
    if name.startswith("amb_"):
        x = x / (np.max(np.abs(x)) or 1) * 0.6  # nhạc nền: không làm mờ đuôi để lặp liền
    else:
        x = normalize(x)
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


# ---------- từng hiệu ứng ----------
def seed_tick(v):
    # hạt mè rơi lách tách: tiếng tick ngắn, cao
    f = 2500 + 900 * v
    x = bandpass(noise(0.03), f * 0.7, f * 1.4) * env(0.03, 0.0005, 0.01, 6)
    x += 0.3 * sine(f, 0.03) * env(0.03, 0.0005, 0.008, 6)
    return x


def seed_pour(v):
    # dòng hạt chảy: nhiều tick ngẫu nhiên chồng lên nhau
    dur = 0.6
    out = np.zeros(int(SR * dur))
    for _ in range(70):
        tick = seed_tick(rng.uniform(0, 2)) * rng.uniform(0.3, 1)
        o = int(rng.uniform(0, dur - 0.04) * SR)
        out[o : o + len(tick)] += tick
    hiss = bandpass(noise(dur), 2000, 7000) * 0.15
    return (out + hiss) * env(dur, 0.05, dur, 1.5)


def grab(v):
    # nhấc vật: tiếng "bụp" mềm
    f = 180 + 40 * v
    x = sine(lambda t: f * (1 + 1.5 * np.exp(-t * 40)), 0.12) * env(0.12, 0.002, 0.12, 5)
    return mix(x, 0.2 * lowpass(noise(0.05), 1500) * env(0.05, 0.001, 0.05, 6))


def seal(v):
    # máy ép nhiệt: "xì" hơi nóng + tiếng kẹp
    clamp = sine(lambda t: 120 * (1 + np.exp(-t * 30)), 0.15) * env(0.15, 0.001, 0.15, 6)
    hiss = bandpass(noise(0.7), 3000, 9000) * env(0.7, 0.08, 0.7, 2.5) * 0.5
    return mix(clamp, at(hiss, 0.05))


def lever(v):
    # cần gạt kim loại: "cạch" + rung nhẹ
    x = bandpass(noise(0.08), 800, 3000) * env(0.08, 0.0005, 0.03, 5)
    ring = (sine(620, 0.3) + 0.5 * sine(1450, 0.3)) * env(0.3, 0.001, 0.3, 6) * 0.4
    return mix(x, ring)


def clunk(v):
    # đồ gỗ đặt xuống / va chạm: "cộp"
    f = 95 + 25 * v
    body = sine(lambda t: f * (1 + 0.8 * np.exp(-t * 60)), 0.22) * env(0.22, 0.001, 0.22, 5)
    knock = lowpass(noise(0.04), 2200) * env(0.04, 0.0005, 0.02, 5) * 0.6
    return mix(body, knock)


def label_stick(v):
    # dán nhãn: "chụt" dính
    x = sine(lambda t: 900 * np.exp(-t * 25) + 200, 0.09) * env(0.09, 0.001, 0.09, 4)
    return mix(x, 0.25 * bandpass(noise(0.06), 1500, 5000) * env(0.06, 0.001, 0.03, 4))


def paper(v):
    # túi giấy/nilon sột soạt
    dur = 0.35
    x = bandpass(noise(dur), 1500, 6000)
    am = 0.5 + 0.5 * np.sin(2 * np.pi * (18 + 6 * v) * t_axis(dur) + rng.uniform(0, 6))
    return x * am * env(dur, 0.02, dur, 2.5)


def reject(v):
    # "bè bè" từ chối, hơi hài
    a = square(note(50), 0.16, 0.3) * env(0.16, 0.005, 0.16, 2)
    b = square(note(46), 0.3, 0.3) * env(0.3, 0.005, 0.3, 2.5)
    return lowpass(mix(a, at(b, 0.17)), 2500) * 0.6


def sell(v):
    # bán được: "ting" hai nốt + tiếng xu
    a = pluck(note(76 + v), 0.25)
    b = pluck(note(83 + v), 0.45)
    coin = bandpass(noise(0.08), 5000, 10000) * env(0.08, 0.001, 0.04, 5) * 0.3
    return mix(a, at(b, 0.08), coin)


def sell_perfect(v):
    # gói hoàn hảo: arpeggio đi lên lấp lánh
    parts = [at(pluck(note(m), 0.5, 0.6), i * 0.07) for i, m in enumerate([72, 76, 79, 84, 88])]
    sparkle = bandpass(noise(0.6), 6000, 12000) * env(0.6, 0.05, 0.6, 3) * 0.15
    return mix(*parts, at(sparkle, 0.2))


def thresh(v):
    # đập mè: "bịch" trầm vào bó cây khô
    f = 70 + 20 * v
    thump = sine(lambda t: f * (1 + 1.2 * np.exp(-t * 50)), 0.25) * env(0.25, 0.001, 0.25, 5)
    rustle = bandpass(noise(0.25), 1200, 5000) * env(0.25, 0.002, 0.12, 4) * 0.5
    return mix(thump, rustle)


def winnow(v):
    # sàng sảy: "vù" gió + hạt lạo xạo
    dur = 0.5
    wind = bandpass(noise(dur), 300, 1800) * np.sin(np.pi * t_axis(dur) / dur) ** 2
    grains = seed_pour(v)[: int(SR * dur)] * 0.35
    return mix(wind, grains)


def roast(v):
    # rang: lách tách như hạt nổ trên chảo
    dur = 0.5
    out = bandpass(noise(dur), 800, 4000) * 0.12
    for _ in range(9):
        pop = bandpass(noise(0.02), 1500, 6000) * env(0.02, 0.0005, 0.01, 6) * rng.uniform(0.5, 1)
        o = int(rng.uniform(0, dur - 0.03) * SR)
        out[o : o + len(pop)] += pop
    return out


def cut(v):
    # liềm cắt: "xoẹt"
    dur = 0.22
    t = t_axis(dur)
    x = noise(dur)
    sweep = np.empty_like(x)
    # lọc quét từ thấp lên cao
    acc = 0.0
    for i, s in enumerate(x):
        c = 800 + 7000 * (i / len(x))
        a = np.exp(-2 * np.pi * c / SR)
        acc = (1 - a) * s + a * acc
        sweep[i] = s - acc
    return sweep * np.sin(np.pi * t / dur) ** 1.5


def bundle_drop(v):
    # bó mè rơi xuống: "phịch" + sột soạt
    return mix(clunk(v) * 0.8, paper(v) * 0.6)


def buyer_talk(v):
    # chú Tư nói "lầm bầm" kiểu nhân vật hoạt hình
    out = []
    base = 150 + 25 * v
    for i in range(int(rng.integers(4, 7))):
        d = rng.uniform(0.06, 0.11)
        f0 = base * rng.uniform(0.85, 1.3)
        syl = (square(f0, d, 0.35) * 0.6 + sine(f0 * 2, d) * 0.4) * env(d, 0.008, d, 2.5)
        out.append(lowpass(syl, 1800))
        out.append(np.zeros(int(SR * rng.uniform(0.01, 0.04))))
    return np.concatenate(out)


def click(v):
    return mix(sine(1800, 0.03) * env(0.03, 0.0005, 0.01, 5), 0.3 * noise(0.01) * env(0.01, 0.0002, 0.005, 5))


def buy(v):
    # mua nâng cấp: tiếng "ka-ching" vui
    bell = mix(pluck(note(84), 0.35, 0.7), at(pluck(note(91), 0.6, 0.7), 0.06))
    drawer = lowpass(noise(0.05), 3000) * env(0.05, 0.001, 0.02, 5) * 0.5
    return mix(drawer, at(bell, 0.03))


def deny(v):
    # không đủ tiền: "bụp bụp" trầm
    a = tri(note(45), 0.1) * env(0.1, 0.003, 0.1, 3)
    return mix(a, at(a, 0.12)) * 0.8


def menu_open(v):
    return mix(pluck(note(72), 0.2, 0.3), at(pluck(note(79), 0.25, 0.3), 0.05)) * 0.7


def menu_close(v):
    return mix(pluck(note(79), 0.2, 0.3), at(pluck(note(72), 0.25, 0.3), 0.05)) * 0.7


def order_done(v):
    # hoàn thành đơn: kèn nhỏ ta-da
    a = mix(*(pluck(note(m), 0.18, 0.5) for m in (67, 71, 74)))
    b = mix(*(pluck(note(m), 0.7, 0.5) for m in (72, 76, 79, 84)))
    return mix(a, at(b, 0.16))


def ending(v):
    # đạt 1 tỷ gói: giai điệu chiến thắng ngắn
    seq = [(72, 0.0), (72, 0.15), (72, 0.3), (76, 0.45), (79, 0.75), (76, 1.0), (79, 1.15), (84, 1.4)]
    parts = [at(pluck(note(m), 0.9 if i == len(seq) - 1 else 0.35, 0.6), o) for i, (m, o) in enumerate(seq)]
    chord = at(mix(*(sine(note(m), 1.8) * env(1.8, 0.05, 1.8, 3) * 0.25 for m in (60, 64, 67))), 1.4)
    sparkle = at(bandpass(noise(1.5), 6000, 12000) * env(1.5, 0.1, 1.5, 3) * 0.12, 1.4)
    return mix(*parts, chord, sparkle)


def amb_farm(v):
    # nền nông trại: gió nhẹ + chim hót thưa. Đầu và cuối trộn chéo để lặp không bị khựng.
    dur, xf = 16.0, 1.0
    n = int(SR * (dur + xf))
    wind = lowpass(rng.uniform(-1, 1, n), 400)
    swell = 0.6 + 0.4 * np.sin(2 * np.pi * np.arange(n) / SR / 5.3) * np.sin(2 * np.pi * np.arange(n) / SR / 2.1 + 1)
    out = wind * swell * 3.0
    for _ in range(14):
        # tiếng chim: vài nốt sin lượn nhanh
        o = rng.uniform(0.2, dur + xf - 1)
        f0 = rng.uniform(2800, 4200)
        for k in range(int(rng.integers(2, 5))):
            d = rng.uniform(0.06, 0.12)
            chirp = sine(lambda t, f0=f0: f0 * (1 + 0.25 * np.sin(2 * np.pi * 14 * t)) * (1 + 0.3 * t / d), d) * env(d, 0.01, d, 3)
            chirp = at(chirp * rng.uniform(0.08, 0.18), o + k * rng.uniform(0.1, 0.16))
            m = min(len(chirp), n)
            out[:m] += chirp[:m]
    # trộn chéo đuôi vào đầu
    k = int(SR * xf)
    loop = out[: int(SR * dur)].copy()
    ramp = np.linspace(0, 1, k)
    loop[:k] = loop[:k] * ramp + out[int(SR * dur):int(SR * dur) + k] * (1 - ramp)
    return loop


# id → (hàm, số biến thể)
SOUNDS = {
    "seed_tick": (seed_tick, 4), "seed_pour": (seed_pour, 2), "grab": (grab, 3), "seal": (seal, 2),
    "lever": (lever, 1), "clunk": (clunk, 3), "label_stick": (label_stick, 2), "paper": (paper, 3),
    "reject": (reject, 1), "sell": (sell, 2), "sell_perfect": (sell_perfect, 1), "thresh": (thresh, 3),
    "winnow": (winnow, 2), "roast": (roast, 3), "cut": (cut, 3), "bundle_drop": (bundle_drop, 2),
    "buyer_talk": (buyer_talk, 4), "click": (click, 1), "buy": (buy, 1), "deny": (deny, 1),
    "menu_open": (menu_open, 1), "menu_close": (menu_close, 1), "order_done": (order_done, 1),
    "ending": (ending, 1), "amb_farm": (amb_farm, 1),
}

if __name__ == "__main__":
    count = 0
    for sid, (fn, variants) in SOUNDS.items():
        for v in range(variants):
            save(f"{sid}_{v + 1}", fn(v))
            count += 1
    print(f"Đã tạo {count} file trong {os.path.abspath(OUT)}")
