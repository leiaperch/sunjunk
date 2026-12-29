"""Contrôle rapide des articulations sans charger le modèle. blender -b --factory-startup --python essai.py -- <nom> [mouvement...]"""
import os, sys, importlib
HERE = os.path.dirname(os.path.abspath(__file__)); name, *only = sys.argv[sys.argv.index('--') + 1:]; sys.path[:0] = [os.path.join(HERE, name), HERE]
from corps import *
import articuler
hero = importlib.import_module(name); clips = importlib.import_module('clips') if name == 'roz' else hero
sk = Skeleton(hero.MARKS, hero.SCALE, hero.FLOOR); sk.twist = .5; sk.props = {}
for clip, (fn, length, loop) in clips.CLIPS.items():
    if only and clip not in only: continue
    articuler.plan(sk, clip, fn, length, loop, 30); n = round(length * 30); sk.miss.clear(); R = {}; bad = []
    for i in range(n + 1):
        t = i / 30; t = t % length if loop else t; sk.props = {}; sk.now = (clip, t); D, P = sk.solve(fn(sk, t))
        for s in SIDES:
            axis = lambda b: unit(sk.tail[f'{b}.{s}'] - sk.head[f'{b}.{s}']); d = lambda b: D[f'{b}.{s}'] @ axis(b); a = math.degrees(math.acos(np.clip(d('thigh') @ d('shin'), -1, 1))); R.setdefault('genou', []).append(a)
            R.setdefault('cheville', []).append(abs(articuler.twist(D[f'shin.{s}'].T @ D[f'foot.{s}'], axis('shin')))); e = math.degrees(math.acos(np.clip(d('upper') @ d('fore'), -1, 1))); R.setdefault('coude', []).append(e)
            hand, chest, S = sk.seen[s]; q = articuler.angles(sk, s, chest, *articuler.arm(sk, s, hand, chest, S, articuler.chosen(sk, s))[:3])
            over = {k: round(float(v)) for k, v in q.items() if abs(v) > articuler.LIMITS[k][1] + 3 and (k == 'epaule' or 'anchor' in hand)}
            if over: bad.append((i, s, over))
    print('RESTE', name, clip, {k: f'{min(v):.0f}..{max(v):.0f}' for k, v in R.items()}, 'portée cm', {k: round(float(v) * 100, 1) for k, v in sk.miss.items() if v > .01}, 'AU-DELA', bad)
