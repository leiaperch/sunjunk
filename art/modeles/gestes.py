"""Briques de mouvement communes : prises en main, foulée, fente. Mètres, avant = +X, gauche = +Y."""
from corps import *

def aim(z, up=(1, 0, 0)):
    """Repère d'arme : Z suit la direction donnée, X reste au plus près de up."""
    z = unit(np.array(z, float)); x = np.array(up, float); x = unit(x - z * z.dot(x)); return np.column_stack([x, np.cross(z, x), z])

def held(name, at, turn, grip=(0, 0, 0), world=False):
    """Arme tenue : le point grip de l'arme est placé en at, dans le repère du torse ou du sol."""
    def f(sk):
        D, O = (np.eye(3), np.zeros(3)) if world else sk.chest
        R = D @ turn; pose = (R, O + D @ np.array(at, float) - R @ np.array(grip, float)); sk.props[name] = pose; return pose
    return f

def on(weapon, point, axis, fingers, pole, radius=.02, curl=75, slide=0.):
    """Main fermée sur un manche. axis : côté du pouce, dans l'arme ; fingers et pole : dans le repère du torse."""
    def f(sk, D, S, s):
        R, O = weapon(sk); k = SIDES[s]; A = unit(R @ np.array(axis, float)); F = D @ np.array(fingers, float); F = unit(F - A * A.dot(F))
        rest = sk.palm(s); turn = np.column_stack([A, k * np.cross(F, A), F]) @ rest.T
        size = np.linalg.norm(sk.tail[f'hand.{s}'] - sk.head[f'hand.{s}'])
        return {'anchor': O + R @ np.array(point, float), 'off': rest[:, 2] * size * 1.05 + rest[:, 1] * (radius + size * .30), 'axes': (A, np.cross(F, A)), 'range': (180, 38),
                'pole': D @ np.array(pole, float), 'curl': curl, 'turn': turn}
    return f

def free(at, curl=45, pole=(-.8, .4, -.4), local=(0, 0, 0), world=False):
    """Main libre, position depuis l'épaule ; y positif s'éloigne du corps."""
    def f(sk, D, S, s):
        m = vec(1, SIDES[s], 1); return {'at': np.array(at, float) * m if world else S + D @ (np.array(at, float) * m), 'pole': D @ (np.array(pole, float) * m), 'curl': curl, 'local': (local[0] * m[1], local[1], local[2] * m[1])}
    return f

def flat(at, normal, fingers, curl=12, pole=(-.8, .4, -.4), world=False):
    """Main ouverte : normale de paume et direction des doigts imposées."""
    def f(sk, D, S, s):
        m = vec(1, SIDES[s], 1); k = SIDES[s]; F = unit(np.array(fingers, float) * m); N = np.array(normal, float) * m; N = unit(N - F * F.dot(N)); A = k * np.cross(N, F)
        Q = np.eye(3) if world else D
        return {'anchor': np.array(at, float) * m if world else S + D @ (np.array(at, float) * m), 'off': np.zeros(3), 'axes': (Q @ N, Q @ F), 'range': (30, 25), 'hint': (.3, 1., 1.),
                'pole': D @ (np.array(pole, float) * m), 'curl': curl, 'turn': Q @ np.column_stack([A, N, F]) @ sk.palm(s).T}
    return f

def hands(p, L, R):
    p['hand.L'] = lambda sk, D, S: L(sk, D, S, 'L'); p['hand.R'] = lambda sk, D, S: R(sk, D, S, 'R'); return p

def hang(at=(.11, .12, -.945), curl=42, bend=(0, -6, 0)):
    """Bras relâché le long du corps, coude à peine plié. at : fraction de la longueur du bras, depuis l'épaule."""
    def f(sk, D, S, s):
        far = sum(np.linalg.norm(sk.tail[f'{n}.{s}'] - sk.head[f'{n}.{s}']) for n in ('upper', 'fore')); k = SIDES[s]; spot = np.array(at, float) * vec(1, k, 1) * far
        return {'at': S + D @ spot, 'pole': D @ vec(-1, .28 * k, -.1), 'curl': curl, 'local': (bend[0] * k, bend[1], bend[2] * k)}
    return f

def leg(sk): return sum(np.linalg.norm(sk.tail[f'{n}.L'] - sk.head[f'{n}.L']) for n in ('thigh', 'shin'))

def stride(sk, ph, speed, period, stance, x0=.04, knee=1., narrow=.05, back=1., toe_out=5, fore=.05):
    """Pieds d'une foulée : à l'appui, le pied recule exactement à la vitesse de course."""
    reach = speed * period * stance / 2; L = leg(sk) / .65; out = {}
    for s, k in SIDES.items():
        q = (ph + (0 if s == 'L' else .5)) % 1; base = sk.head[f'foot.{s}']
        if q < stance:
            u = q / stance; x = x0 + reach * (1 - 2 * u); lift = max(0, (u - .55) / .45)
            pitch = -9 * max(0, 1 - u / .2) + 38 * lift ** 1.5; z = .10 * L * lift ** 1.6; toe = -38 * lift ** 1.5
        else:
            u = (q - stance) / (1 - stance)
            x = x0 + spline([(0, -reach), (.18, -reach - .10 * L * back), (.55, fore), (.85, reach + .07 * L), (1, reach)], u)[0]
            z = L * spline([(0, .10), (.28, .28 * back), (.55, .235 * knee), (.80, .12 * knee), (1, 0)], u)[0]
            pitch = spline([(0, 38), (.25, 72 * back), (.55, 30), (.85, -13), (1, -9)], u)[0]; toe = spline([(0, -38), (.2, 6), (1, 0)], u)[0]
        out[f'foot.{s}'] = {'at': vec(x, base[1] - k * narrow, base[2] + z), 'turn': (k * toe_out, pitch, 0), 'toe': toe, 'open': 10}
    return out

def lunge(sk, t, end, step, leave, land, back, wide=.03, set_back=-.12, heel=30, push=.3):
    """Appuis d'une frappe : le pied gauche avance de step puis revient, le droit pousse sur la pointe."""
    L, R = sk.head['foot.L'], sk.head['foot.R']; m = (leave + land) / 2; r = (back + end) / 2
    x, z, p = spline([(0, (0, 0, 0)), (leave, (0, 0, 0)), (m, (step * .45, .13, -4)), (land - .01, (step, 0, -4)), (land + .02, (step, 0, 0)), (back, (step, 0, 0)), (r, (step * .5, .07, 8)), (end, (0, 0, 0))], t)
    h = spline([(0, 0), (land - .05, 0), (push, heel), (back, heel * .7), (r, 0), (end, 0)], t)[0]; a = math.sin(math.radians(h)); ball = np.linalg.norm(sk.tail['foot.R'] - sk.head['foot.R'])
    return {'foot.L': {'at': vec(L[0] + .05 + x, L[1] + wide, L[2] + z), 'turn': (4, p, 0), 'open': 12},
            'foot.R': {'at': vec(R[0] + set_back + ball * (1 - math.cos(math.radians(h))) * .6 + a * .03, R[1] - wide, R[2] + ball * .86 * a), 'turn': (-22, h, 0), 'toe': -h, 'open': 22}}

def stand(sk, front='L', dx=.08, wide=.03, out=(8, 24)):
    p = {}
    for s, k in SIDES.items():
        a = sk.head[f'foot.{s}']; f = s == front
        p[f'foot.{s}'] = {'at': vec(a[0] + (dx if f else -dx), a[1] + k * wide, a[2]), 'turn': (k * out[0 if f else 1], 0, 0), 'open': 16}
    return p
