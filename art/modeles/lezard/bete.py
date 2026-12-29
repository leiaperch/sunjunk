"""Squelette et solveur de pose du lézard. Mètres, avant = +X, gauche = +Y, haut = +Z."""
import math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from corps import Skeleton, frame, rot, unit, vec

SCALE, FLOOR, MIDDLE = 8.7, -.2235, .0805
SPINE = [('corps', None, (.03, 0, -.03), (.22, 0, -.02)), ('poitrail', 'corps', (.24, 0, -.03), (.32, 0, -.02)), ('cou', 'poitrail', (.325, 0, -.02), (.372, 0, -.015)),
         ('tete', 'cou', (.372, 0, -.015), (.485, 0, -.035)), ('machoire', 'tete', (.402, 0, -.037), (.48, 0, -.075)), ('gorge', 'cou', (.35, 0, -.085), (.41, 0, -.095))]
TAIL = [(-.02, 0, -.035), (-.12, .003, -.045), (-.22, .025, -.055), (-.33, .068, -.058), (-.40, .104, -.045), (-.47, .116, -.040)]
LEGS = {'av': ('poitrail', [(.272, .105, -.040), (.240, .150, -.115), (.290, .127, -.185), (.372, .127, -.212)]), 'ar': ('corps', [(.018, .085, -.050), (.055, .125, -.112), (-.002, .125, -.178), (.058, .125, -.212)])}
FEET = ('av.L', 'av.R', 'ar.L', 'ar.R')
# Redresse la queue du modèle, courbée vers la gauche (degrés par os).
STRAIGHT = (2, 8, 12, 8, -14)

def place(p): return (np.array(p, float) - vec(MIDDLE, 0, FLOOR)) * SCALE

class Beast(Skeleton):
    def __init__(self):
        self.head, self.tail, self.parent, self.order, self.miss, self.last = {}, {}, {}, [], {}, {}
        for n, par, a, b in SPINE: self.add(n, par, place(a), place(b))
        for i in range(5): self.add(f'queue{i+1}', f'queue{i}' if i else 'corps', place(TAIL[i]), place(TAIL[i+1]))
        for leg, (par, pts) in LEGS.items():
            for s, k in (('L', 1), ('R', -1)):
                q = [place(vec(*p) * vec(1, k, 1)) for p in pts]; last = par
                for j, n in enumerate(('haut', 'bas', 'pied')): self.add(f'{n}.{leg}.{s}', last, q[j], q[j+1]); last = f'{n}.{leg}.{s}'
    def solve(self, p):
        """p : pos, corps, poitrail, cou, tete (lacet, tangage, roulis), gueule, gorge, queue [(lacet, tangage)], pieds {patte: (x, y, z, tangage, lacet)}."""
        D, P = {}, {}
        def child(n, r=np.eye(3)):
            q = self.parent[n]; P[n] = P[q] + D[q] @ (self.head[n] - self.head[q]); D[n] = D[q] @ r
        D['corps'] = rot(*p.get('corps', (0, 0, 0))); pivot = place((.13, 0, -.04))
        P['corps'] = pivot + vec(*p.get('pos', (0, 0, 0))) + D['corps'] @ (self.head['corps'] - pivot)
        for n in ('poitrail', 'cou', 'tete'): child(n, rot(*p.get(n, (0, 0, 0))))
        child('machoire', rot(0, p.get('gueule', 0), 0)); child('gorge')
        for i in range(5): y, t = p.get('queue', [(0, 0)] * 5)[i]; child(f'queue{i+1}', rot(y + STRAIGHT[i], t))
        for f in FEET: self.leg(D, P, f, p.get('pieds', {}).get(f, (0, 0, 0, 0, 0)))
        return D, P
    def leg(self, D, P, f, to):
        a, b, c = (f'{n}.{f}' for n in ('haut', 'bas', 'pied')); q = self.parent[a]; P[a] = P[q] + D[q] @ (self.head[a] - self.head[q])
        F = rot(to[4] if len(to) > 4 else 0, to[3]); toe = self.tail[c] + vec(*to[:3]); ankle = toe - F @ (self.tail[c] - self.head[c])
        l1, l2 = (np.linalg.norm(self.tail[n] - self.head[n]) for n in (a, b)); d = ankle - P[a]; far = np.linalg.norm(d); r = min(max(far, abs(l1 - l2) * 1.15), (l1 + l2) * .995)
        self.miss[f] = max(self.miss.get(f, 0), abs(far - r)); u = unit(d)
        bend = D[q] @ ((self.tail[a] - self.head[a]) - unit(self.tail[b] - self.head[a]) * np.dot(self.tail[a] - self.head[a], unit(self.tail[b] - self.head[a]))); bend = unit(bend - u * bend.dot(u))
        x = (l1 * l1 - l2 * l2 + r * r) / (2 * r); knee = P[a] + u * x + bend * math.sqrt(max(0, l1 * l1 - x * x)); end = P[a] + u * r
        rest = unit(self.tail[b] - self.head[a]); out = self.tail[a] - self.head[a]; out = unit(out - rest * rest.dot(out))
        D[a] = frame(knee - P[a], bend) @ frame(self.tail[a] - self.head[a], out).T; P[b] = knee
        D[b] = frame(end - knee, bend) @ frame(self.tail[b] - self.head[b], out).T; P[c] = end; D[c] = F
