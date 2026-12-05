import sys; sys.stdout.reconfigure(encoding="utf-8")
"""
Mô phỏng cân bằng Game Mè 1 Tỷ Gói.
Chạy: python Tools/balance_sim.py
In ra mốc thời gian mua từng nâng cấp và thời gian tới 1 tỷ gói.
Số liệu ở đây phải khớp với Assets/ScriptableObjects/ProductionConfig.asset (bộ dựng scene ghi số từ file JSON cùng thư mục).
"""
import json, math, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
cfg = json.load(open(os.path.join(HERE, "balance.json"), encoding="utf-8"))

GOAL = cfg["goalPackages"]
PRICE = cfg["autoPackPrice"]
GRAMS = cfg["gramsPerPack"]
stages = cfg["stages"]
brand = cfg["brand"]

level = [0]*len(stages)          # 0 = tay không
units = [1]*len(stages)          # số máy song song (chỉ tính khi level >= 2)
brand_level = 0
money = 0.0
packs = 0.0
t = 0.0
log = []

def manual_seconds_per_pack(i):
    s = stages[i]
    mult = s["levels"][0]["manualMult"] if level[i] >= 1 else 1.0
    return s["manualSecondsPerPack"] / mult

def auto_rate(i):
    """gói/giây của công đoạn i khi đã tự động."""
    if level[i] < 2: return 0.0
    g = stages[i]["levels"][level[i]-1]["autoGramsPerSec"] * units[i]
    return g / GRAMS

def throughput():
    autos = [auto_rate(i) for i in range(len(stages)) if level[i] >= 2]
    manual_time = sum(manual_seconds_per_pack(i) for i in range(len(stages)) if level[i] < 2)
    candidates = []
    if autos: candidates.append(min(autos))
    if manual_time > 0:
        # người chơi làm tay phần còn lại; hiệu suất người thật ~70%
        # khi đã có máy, người chơi bận chạy qua lại giữa các máy nên làm tay kém hơn
        eff = 0.7 if not autos else 0.5
        candidates.append(eff / manual_time)
    return min(candidates)

def price_mult():
    m = 1.0
    for k in range(brand_level): m *= brand[k]["mult"]
    return m

def options():
    opts = []
    for i, s in enumerate(stages):
        if level[i] < len(s["levels"]):
            cost = s["levels"][level[i]]["cost"]
            opts.append(("level", i, cost))
        if level[i] >= 2:
            lv = s["levels"][level[i]-1]
            cost = lv["cost"] * s["expansionCostFactor"] * (s["expansionGrowth"] ** (units[i]-1))
            opts.append(("unit", i, cost))
    if brand_level < len(brand):
        opts.append(("brand", -1, brand[brand_level]["cost"]))
    # "Gói mở rộng": thêm máy cho công đoạn đang nghẽn cho tới khi sản lượng tăng (người chơi thật làm vậy)
    if any(l >= 2 for l in level):
        base = throughput(); added = []; cost = 0.0
        for _ in range(len(stages)*3):
            rates = [auto_rate(i) if level[i] >= 2 else float('inf') for i in range(len(stages))]
            i = rates.index(min(rates))
            lv = stages[i]["levels"][level[i]-1]
            cost += lv["cost"] * stages[i]["expansionCostFactor"] * (stages[i]["expansionGrowth"] ** (units[i]-1))
            units[i] += 1; added.append(i)
            if throughput() > base * 1.0001: break
        for i in added: units[i] -= 1
        opts.append(("bundle", tuple(added), cost))
    return opts

def apply(o):
    global brand_level
    kind, i, _ = o
    if kind == "level": level[i] += 1
    elif kind == "unit": units[i] += 1
    elif kind == "bundle":
        for j in i: units[j] += 1
    else: brand_level += 1

def undo(o):
    global brand_level
    kind, i, _ = o
    if kind == "level": level[i] -= 1
    elif kind == "unit": units[i] -= 1
    elif kind == "bundle":
        for j in i: units[j] -= 1
    else: brand_level -= 1

def income():
    return throughput() * PRICE * price_mult()

DT = 1.0
def pure_auto():
    if any(l < 2 for l in level): return 0.0
    return min(auto_rate(i) for i in range(len(stages)))

def choose():
    """Người chơi "hợp lý": mua hết dụng cụ, rồi máy cho mọi công đoạn, rồi tối ưu dây chuyền."""
    opts = options()
    tools = [o for o in opts if o[0] == "level" and level[o[1]] == 0]
    if tools: return min(tools, key=lambda o: o[2])
    machines = [o for o in opts if o[0] == "level" and level[o[1]] == 1]
    if machines: return min(machines, key=lambda o: o[2])
    best = None; best_score = 0; base = pure_auto() * price_mult()
    for o in opts:
        if o[0] == "unit": continue
        apply(o); gain = pure_auto() * price_mult() - base; undo(o)
        if o[0] == "level":
            # nâng cấp một công đoạn chỉ có ích khi các công đoạn khác theo kịp: ước lượng bằng cả bộ
            gain = max(gain, 0)
            others = [stages[j]["levels"][level[o[1]]]["cost"] for j in range(len(stages)) if level[j] == level[o[1]]]
            full_cost = sum(others)
            old = list(level)
            for j in range(len(stages)):
                if level[j] == old[o[1]]: level[j] += 1
            g2 = pure_auto() * price_mult() - base
            level[:] = old
            if g2 / full_cost > gain / o[2]:
                gain, cost = g2, full_cost
            else: cost = o[2]
            score = gain / cost
        else:
            score = gain / o[2]
        if score > best_score: best, best_score = o, score
    return best

def cheap_extra(best):
    """Trong lúc dành dụm, người chơi vẫn mua thêm máy/thương hiệu nếu giá dưới 5% số tiền đang có."""
    if best is None: return None
    if money >= best[2]: return best
    for o in options():
        if o[0] in ("bundle", "brand") and o[2] <= money * 0.05:
            base = pure_auto() * price_mult()
            apply(o); g = pure_auto() * price_mult() - base; undo(o)
            if g > 0: return o
    return best

while packs < GOAL and t < 60*60*20:
    best = cheap_extra(choose())
    if best and money >= best[2]:
        money -= best[2]; apply(best)
        if best[0] == "bundle":
            if min(units) in (2, 5, 10, 20, 40, 80) and max(units) == min(units):
                log.append(f"{t/60:7.1f} phút  máy x{min(units)}  -> {throughput():.4g} gói/s")
        else:
            name = stages[best[1]]["id"] if best[1] >= 0 else "brand"
            log.append(f"{t/60:7.1f} phút  {best[0]:5s} {name:7s} lv{level[best[1]] if best[1]>=0 else brand_level}  giá {best[2]:.3g}  -> {throughput():.4g} gói/s")
        continue
    r = throughput()
    packs += r*DT; money += r*PRICE*price_mult()*DT; t += DT
    for m in (100, 1e4, 1e6, 1e8, 1e9):
        if packs >= m and packs - r*DT < m:
            log.append(f"{t/60:7.1f} phút  *** đạt {m:.0e} gói")

print("\n".join(log))
print(f"\nTổng thời gian tới {GOAL:.0e} gói: {t/3600:.2f} giờ")
print("level:", level, "units:", units, "brand:", brand_level)
