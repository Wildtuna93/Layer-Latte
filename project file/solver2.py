from collections import deque

CAP = 4


def top_run(jug):
    ingredient = jug[-1].upper()
    count = 1
    while count < len(jug) and jug[-count - 1] == ingredient:
        count += 1
    return ingredient, count


def remove_top(jug, count):
    remaining = jug[:-count]
    if remaining:
        remaining = remaining[:-1] + (remaining[-1].upper(),)
    return remaining


def moves(jugs, cups, recipes, goals):
    for source, jug in enumerate(jugs):
        if not jug:
            continue
        ingredient, run = top_run(jug)
        for cup, filled in enumerate(cups):
            count = min(run, goals[cup] - filled)
            if count <= 0 or any(code != ingredient for code in recipes[cup][filled:filled + count]):
                continue
            next_jugs = list(jugs)
            next_jugs[source] = remove_top(jug, count)
            next_cups = list(cups)
            next_cups[cup] += count
            yield tuple(next_jugs), tuple(next_cups)
        for target, other in enumerate(jugs):
            if target == source or len(other) >= CAP:
                continue
            if other and other[-1].upper() != ingredient:
                continue
            count = min(run, CAP - len(other))
            if not other and count == len(jug):
                continue
            next_jugs = list(jugs)
            next_jugs[source] = remove_top(jug, count)
            next_jugs[target] = other + (ingredient,) * count
            yield tuple(next_jugs), cups


def solve(jugs, cups, recipes, limit=1500000, *, hidden_layers=False):
    # Lowercase encodes a covered layer until it reaches the top of its jug.
    start_jugs = tuple(
        tuple(code.lower() if hidden_layers and i < len(jug) - 1 else code
              for i, code in enumerate(jug))
        for jug in jugs
    )
    start = (start_jugs, tuple(cups))
    goals = tuple(len(recipe) for recipe in recipes)
    seen = {start: 0}
    queue = deque([start])
    while queue:
        state = queue.popleft()
        distance = seen[state]
        if state[1] == goals:
            return distance
        if len(seen) > limit:
            return None
        for successor in moves(state[0], state[1], recipes, goals):
            if successor not in seen:
                seen[successor] = distance + 1
                queue.append(successor)
    return None
