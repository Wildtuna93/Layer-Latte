import json, random
from collections import deque
from solver2 import solve  # pour the visible run of identical top layers

CAP = 4
ING = {
    "E": "espresso", "M": "milk", "F": "foam", "S": "chocolate",
    "K": "caramel", "G": "matcha", "B": "berry",
}
RECIPES = {
    "latte": ["E", "M", "F"],
    "cappuccino": ["E", "F", "F"],
    "mocha": ["S", "E", "M"],
    "caramel_latte": ["K", "E", "M"],
    "matcha_latte": ["G", "M", "F"],
    "berry_raf": ["B", "M", "F"],
    "hot_chocolate": ["S", "M", "F"],
    "big_mocha": ["S", "E", "M", "M", "F"],
    "big_berry_latte": ["B", "E", "M", "M", "F"],
}
XL_CAP = 5

# level plan: (drinks pool, guests, extra empty jugs, mix strength, hidden, slack)
PLAN = []
def add(n, pool, guests, empty, mix, hidden=False, slack=None):
    for _ in range(n):
        PLAN.append(dict(pool=pool, guests=guests, empty=empty, mix=mix, hidden=hidden, slack=slack))

add(1, ["latte"], 1, 1, 0, slack=6)                       # 1 tutorial (scripted)
add(2, ["latte"], 1, 1, 2, slack=5)                       # 2-3
add(4, ["latte", "cappuccino"], 2, 1, 4, slack=4)         # 4-7
add(3, ["latte", "cappuccino", "mocha"], 2, 1, 6, slack=4)  # 8-10
add(4, ["latte", "mocha", "caramel_latte"], 3, 1, 8, slack=3)  # 11-14
add(1, ["mocha", "caramel_latte", "cappuccino"], 3, 1, 14, slack=1)  # 15 wall
add(5, ["latte", "mocha", "caramel_latte", "matcha_latte"], 3, 1, 10, slack=3)  # 16-20
add(5, ["matcha_latte", "berry_raf", "hot_chocolate", "mocha"], 4, 1, 12, hidden=True, slack=3)  # 21-25
add(5, ["big_mocha", "big_berry_latte", "latte", "berry_raf"], 3, 1, 12, hidden=True, slack=3)  # 26-30


def _old_single_pour_solve(jugs, cups, recipes, limit=1500000):
    """BFS. state = (tuple of jug tuples, tuple of filled counts). returns min moves or None"""
    start = (tuple(tuple(j) for j in jugs), tuple(cups))
    goal_lens = tuple(len(r) for r in recipes)
    seen = {start: 0}
    q = deque([start])
    while q:
        js, cs = q.popleft()
        d = seen[(js, cs)]
        if cs == goal_lens:
            return d
        if len(seen) > limit:
            return None
        for a, ja in enumerate(js):
            if not ja:
                continue
            x = ja[-1]
            # pour to cups
            for ci, f in enumerate(cs):
                if f < goal_lens[ci] and recipes[ci][f] == x:
                    njs = list(js); njs[a] = ja[:-1]
                    ncs = list(cs); ncs[ci] = f + 1
                    st = (tuple(njs), tuple(ncs))
                    if st not in seen:
                        seen[st] = d + 1; q.append(st)
            # pour to jugs
            for b, jb in enumerate(js):
                if b == a or len(jb) >= CAP:
                    continue
                if jb and jb[-1] != x:
                    continue
                if not jb and len(ja) == 1:
                    continue  # pointless move
                njs = list(js); njs[a] = ja[:-1]; njs[b] = jb + (x,)
                st = (tuple(njs), cs)
                if st not in seen:
                    seen[st] = d + 1; q.append(st)
    return None


def make(i, p, rng):
    for _ in range(500):
        drinks = [rng.choice(p["pool"]) for _ in range(p["guests"])]
        if len(set(drinks)) < min(len(set(p["pool"])), p["guests"]) - (1 if p["guests"] >= 4 else 0):
            continue
        recipes = [RECIPES[d] for d in drinks]
        portions = sum(len(r) for r in recipes)
        n_jugs = -(-portions // CAP) + p["empty"]
        jugs = [[] for _ in range(n_jugs)]
        fill = [len(r) for r in recipes]
        # reverse pours
        while sum(fill):
            ci = rng.choice([c for c in range(len(fill)) if fill[c]])
            fill[ci] -= 1
            sp = [j for j in jugs if len(j) < CAP]
            rng.choice(sp).append(recipes[ci][fill[ci]])
        # reverse jug moves
        for _ in range(p["mix"] * 4):
            B = rng.choice(jugs)
            if not B:
                continue
            x = B[-1]
            if len(B) > 1 and B[-2] != x:
                continue
            A = rng.choice(jugs)
            if A is B or len(A) >= CAP:
                continue
            A.append(B.pop())
        if sum(1 for j in jugs if not j) < 1 and i > 0:
            continue
        best = solve(jugs, [0] * len(recipes), recipes, hidden_layers=p["hidden"])
        if best is None:
            continue
        # avoid trivially-easy levels after tutorial
        if i >= 3 and best <= portions:
            continue
        return dict(
            id=i + 1,
            guests=[dict(drink=d) for d in drinks],
            jugs=[list(j) for j in jugs],
            jugCapacity=CAP,
            hiddenLayers=p["hidden"],
            minMoves=best,
            moveLimit=best + p["slack"],
            stars=[best + p["slack"], best + max(1, p["slack"] // 2), best],
            tutorial=(i == 0),
        )
    raise RuntimeError(f"level {i+1} failed")


def main():
    rng = random.Random(2026)
    levels = [make(i, p, rng) for i, p in enumerate(PLAN)]
    data = dict(
        version=1,
        ingredients={k: v for k, v in ING.items()},
        recipes=RECIPES,
        levels=levels,
    )
    with open("levels.json", "w") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    for L in levels:
        print(L["id"], [g["drink"] for g in L["guests"]], "jugs", len(L["jugs"]), "min", L["minMoves"], "limit", L["moveLimit"], "hidden" if L["hiddenLayers"] else "")

main()
