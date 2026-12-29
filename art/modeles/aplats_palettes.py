"""Palettes des champions. tons : (couleur vue, couleur peinte, zone ou None, part d'ombre gardée). garde : zone laissée telle quelle (visage)."""
import numpy as np
def box(x=(-9, 9), y=(-9, 9), z=(-9, 9), side=False):
    def inside(p):
        a = p[..., 1] if side else np.abs(p[..., 1])
        return (p[..., 0] > x[0]) & (p[..., 0] < x[1]) & (a > y[0]) & (a < y[1]) & (p[..., 2] > z[0]) & (p[..., 2] < z[1])
    return inside
def both(*zones): return lambda p: np.logical_or.reduce([z(p) for z in zones])
def none(p): return np.zeros(p.shape[:2], bool)

HEROES = {
    'roz': {'garde': box(x=(.075, 9), y=(-1, .06), z=(.255, .38)), 'cheveux': ('9c4a30',), 'tons': [
        ('ec701c', 'ff8c1e', box(z=(-.06, .27)), .65), ('ad3616', 'ff8c1e', box(z=(-.06, .27)), .65),
        ('ee896a', 'f2a27c', both(box(z=(-9, .3)), box(x=(.03, 9), z=(.2, .4))), .4), ('9f5144', 'f2a27c', both(box(z=(-9, .26)), box(x=(.03, 9), z=(.2, .4))), .4),
        ('3a2a2c', '9c4a30', box(z=(.24, 9)), .8), ('241a20', '9c4a30', box(z=(.24, 9)), .8), ('54403e', '9c4a30', box(z=(.27, 9)), .8),
        ('9a3a22', 'ff4f9a', box(x=(-9, .03), y=(-1, .07), z=(.33, .42)), .4),
        ('3e6268', '2ba398', box(z=(-.42, -.02)), .65), ('334c57', '2ba398', box(z=(-.42, -.02)), .65), ('4d7b78', '2ba398', box(z=(-.42, -.02)), .65), ('232a3e', '2ba398', box(z=(-.42, -.1)), .65),
        ('9d3775', 'ff4f9a', box(z=(-9, -.38)), .5), ('e8a821', 'ffc928', box(z=(-9, .02)), .5), ('d7b391', 'fff0d2', both(box(z=(-9, -.42)), box(x=(.02, 9), y=(-1, .07), z=(.14, .222))), .3), ('8a8797', 'b9b4dc', box(x=(.05, 9), y=(-1, .07), z=(-.12, .2)), .4), ('c9a79c', 'b9b4dc', box(x=(.08, 9), y=(-1, .07), z=(-.14, -.03)), .4)]},
    'magpie': {'garde': box(x=(.035, 9), y=(-1, .056), z=(.25, .375)), 'cheveux': ('262c72',), 'meches': ('262c72', (.0, 0, .35), .118, ('1fc3e6',)), 'tons': [
        ('355289', '2c5fd2', box(z=(-9, .27)), .7), ('212f5a', '2c5fd2', box(z=(-9, .27)), .7), ('5975a1', '2c5fd2', box(z=(-9, .27)), .7),
        ('c49936', 'ffc92b', box(z=(-9, .25)), .5), ('a77b2c', 'ffc92b', box(z=(-9, .25)), .5), ('cfad5f', 'ffc92b', both(box(z=(-9, .062)), box(z=(.1, .25)), box(y=(.11, 9), z=(-9, .25))), .5), ('d0b687', 'ffc92b', both(box(z=(-.4, .055)), box(y=(.11, 9), z=(-.4, .25))), .5), ('765429', 'ffc92b', box(z=(-9, .25)), .5),
        ('a06d5e', 'dc9c7c', both(box(z=(-9, .1), y=(.13, 9)), box(y=(-1, .11), z=(.045, .1)), box(z=(-9, -.36)), box(z=(.2, .4))), .4), ('c49080', 'dc9c7c', both(box(z=(-9, .1), y=(.13, 9)), box(y=(-1, .11), z=(.045, .1)), box(z=(-9, -.36)), box(z=(.2, .4))), .4), ('7a4a40', 'dc9c7c', both(box(z=(-9, .1), y=(.13, 9)), box(y=(-1, .11), z=(.045, .1)), box(z=(.2, .4))), .4),
        ('8a8a90', 'b9b4dc', box(x=(.02, 9), y=(-1, .03), z=(.03, .25)), .3),
        ('17191a', '262c72', box(z=(.22, 9)), .8), ('2c2e30', '262c72', box(z=(.22, 9)), .8), ('0a0b0c', '262c72', box(z=(.22, 9)), .8),
        ('c8c4c0', 'f4f0ff', box(z=(-9, -.42)), .3)]},
    'carom': {'garde': both(box(x=(.02, 9), y=(-1, .052), z=(.28, .395)), box(y=(-.15, -.075), z=(-.085, .015), side=True, x=(.0, 9))), 'cheveux': ('5e2f58',), 'tons': [
        ('3c3053', '463c9c', box(z=(-9, .072)), .65), ('4f405d', '463c9c', box(z=(-9, .072)), .65), ('322959', '463c9c', box(z=(-9, .072)), .65), ('2a2140', '463c9c', box(z=(-9, .072)), .65),
        ('d44881', 'ff5a9d', box(z=(.062, .31)), .65), ('e35e7e', 'ff5a9d', box(z=(.062, .31)), .65), ('8a254e', 'ff5a9d', box(z=(.062, .31)), .65), ('e8907a', 'ff5a9d', box(y=(.05, 9), z=(-.0, .26)), .65), ('7a3a40', 'ff5a9d', box(y=(.12, 9), z=(.02, .2)), .65),
        ('2a1e24', '5e2f58', box(z=(.29, 9)), .8), ('4a2c30', '5e2f58', both(box(z=(.385, 9)), box(x=(-9, .0), z=(.28, 9)), box(y=(.06, 9), z=(.28, 9))), .8), ('5b2d32', '5e2f58', both(box(z=(.395, 9)), box(x=(-9, -.03), z=(.28, 9))), .8),
        ('9a7a2c', 'ffc92b', both(box(x=(-9, .0), z=(.28, 9)), box(y=(.05, 9), z=(.26, .4))), .4), ('9a4a34', 'ff8c3a', box(x=(-9, .02), z=(.41, 9)), .4), ('2f4a3c', '2fd0a8', box(x=(-9, -.035), z=(.28, .47)), .4),
        ('5b2d32', '96563a', both(box(y=(.15, 9), z=(-.14, .02)), box(x=(-.03, 9), z=(.24, .395))), .4), ('a7604b', '96563a', both(box(y=(.15, 9), z=(-.14, .02)), box(x=(-.03, 9), z=(.24, .395))), .4),
        ('e8bb2e', 'ffc92b', box(z=(-.05, .08)), .4), ('c8e01c', 'c8f02a', box(y=(.12, 9), z=(0, .2)), .1), ('46fad9', '38e8dc', box(y=(.12, 9), z=(0, .2)), .1),
        ('9a94a4', 'c9c6ea', both(box(x=(.05, 9), y=(-1, .06), z=(-.03, .08)), box(x=(.02, 9), y=(-1, .012), z=(.14, .27)), box(z=(-9, -.42))), .4), ('d0ac9b', 'f4e6f0', box(z=(-9, -.42)), .3), ('9d3a6a', 'ff5a9d', box(z=(-9, -.43)), .5)]},
    'drip': {'garde': box(x=(.025, 9), y=(-1, .06), z=(.235, .372)), 'cheveux': ('2fd09c',), 'tons': [
        ('8b1d39', 'f0323f', both(box(y=(-1, .13), z=(-.362, .06)), box(y=(-1, .085), z=(-.36, .25))), .65), ('b9293c', 'f0323f', both(box(y=(-1, .13), z=(-.362, .06)), box(y=(-1, .085), z=(-.36, .25))), .65), ('5f1830', 'f0323f', both(box(y=(-1, .13), z=(-.362, .06)), box(y=(-1, .085), z=(-.36, .25))), .65),
        ('e7987e', 'f4ac86', both(box(z=(.17, .39)), box(y=(.12, 9), z=(-.2, .39)), box(y=(.088, 9), z=(.07, .26)), box(z=(-9, -.36))), .4), ('bd727b', 'f4ac86', both(box(y=(.12, 9), z=(-.2, .26)), box(y=(.088, 9), z=(.07, .26)), box(z=(.2, .38))), .4), ('b06a58', 'f4ac86', both(box(y=(.12, 9), z=(-.2, .26)), box(y=(.088, 9), z=(.07, .26)), box(z=(.2, .38))), .4), ('b06a78', 'ffb3bf', box(z=(-.41, -.345)), .3), ('723351', 'ffb3bf', box(z=(-.41, -.352)), .3), ('541a2e', 'ffb3bf', box(z=(-.41, -.362)), .3),
        ('3c9574', '2fd09c', both(box(y=(-1, .045), z=(.36, 9)), box(z=(.415, 9))), .8), ('456867', '2fd09c', both(box(y=(-1, .045), z=(.36, 9)), box(z=(.415, 9))), .8), ('7fae58', '8fd64a', box(y=(.03, 9), z=(.26, .415)), .4), ('5a8a50', '8fd64a', box(y=(.03, 9), z=(.26, .415)), .4),
        ('44363c', '4d42b8', both(box(y=(-1, .13), z=(-.02, .15)), box(y=(-1, .14), z=(.15, .27))), .7), ('2e2429', '4d42b8', both(box(y=(-1, .13), z=(-.02, .15)), box(y=(-1, .14), z=(.15, .27))), .7), ('5c4a4c', '4d42b8', box(y=(-1, .15), z=(.05, .27)), .7),
        ('44363c', '3fe0b4', box(y=(.18, 9), z=(-.2, .16)), .7), ('2e2429', '3fe0b4', box(y=(.18, 9), z=(-.2, .16)), .7), ('5c4a4c', '3fe0b4', box(y=(.18, 9), z=(-.2, .16)), .7),
        ('44363c', 'ffcb2b', box(z=(-9, -.375)), .7), ('2e2429', 'ffcb2b', box(z=(-9, -.375)), .7), ('6a5048', 'ffcb2b', box(z=(-9, -.375)), .7),
        ('6cc136', '7be03a', box(z=(-.36, .24)), .1), ('48a0b8', '39c3f0', box(z=(-.36, .24)), .1), ('d8a020', 'ffb52e', box(y=(-1, .15), z=(-.36, .1)), .1), ('46d4a8', '3fe0b4', box(y=(-1, .15), z=(-.1, .16)), .1),
        ('9a9aa4', 'cfcbe6', box(x=(.03, 9), y=(-1, .09), z=(.1, .22)), .3)]},
}

def tones(table):
    """Tons d'une arme : {couleur peinte: couleurs vues}, sans zone."""
    return [(seen, paint, None, .4) for paint, many in table.items() for seen in many.split()]

HEROES['lance'] = {'garde': none, 'tons': tones({
    'b9b4dc': '918c99 79768e c8bcb0 9b8d8f', '3b2a78': '514a55 3a343e', 'ff5a9d': 'ce7d93 a26f87 823f53', '2fc4dc': '74a0b5 5eb8be',
    '8a5cf0': '857fb1 a47ec3', 'ffc92b': 'f0cd48 a5843b'})}
HEROES['aimant'] = {'garde': none, 'tons': tones({
    '2a1d5c': '131316 2e2334 341f1e 501e1c', 'c9c6ea': '98979c', '28b4e8': '378eae', '2f6fd8': '395f89', 'ffc92b': 'e8bd2c',
    'ff4a3d': '8c392b e15247', 'ff8c1e': 'aa6d17', 'ff5a9d': 'ca5779', 'b07cf0': 'a67b9c', '8fd64a': '8a8752'})}
HEROES['peinture'] = {'garde': none, 'tons': tones({
    'ffc92b': 'd8ae3e 7c642a', '8a5cf0': '8d7ac0 3c3768 7f7799', '5fe0a8': '98caad 7c9788 525853', 'f0323f': '86232c 51121c c94b4a',
    'c9c6ea': '8c9190', '3b2a78': '2d3134', 'ff4f9a': 'cf529b', 'ff8c1e': 'd9772e'})}

def machine(p): return (p[..., 2] > .03) & (p[..., 0] < .21) & (p[..., 0] > -.12)
def skin(p): return ~((p[..., 2] > .12) & (p[..., 0] < .16) & (p[..., 0] > -.10))
def horn(p): return (p[..., 0] > .18) & (np.abs(p[..., 1]) > .04)
def eyes(p): return (p[..., 0] > .36) & (np.abs(p[..., 1]) > .02) & (np.abs(p[..., 1]) < .075) & (np.abs(p[..., 2] - .005) < .028)
HEROES['lezard'] = {'garde': eyes, 'tons': [
    ('84cd19', 'a4ea1e', skin, .5), ('5faf1e', '6fd42a', skin, .5), ('509524', '4dbb35', skin, .5), ('3f7926', '35a544', skin, .5), ('375d23', '2a9250', skin, .5), ('2f441c', '2a9250', skin, .5), ('393f25', '2a9250', skin, .5), ('454921', '35a544', skin, .5), ('6c9229', '4dbb35', skin, .5),
    ('f0cb38', 'ffcb2b', horn, .5), ('825a1b', 'ff9a24', horn, .4), ('e9e2c8', 'fff3d0', horn, .3),
    ('526264', '2aa9b8', machine, .5), ('4d8580', '2fc9c0', machine, .5), ('45373a', '7a52e0', machine, .5), ('9a4a4a', 'ff4f9a', machine, .4), ('b06a50', 'ff4f9a', machine, .4), ('8f8f92', 'b9a8ff', machine, .4)]}


def seen(paint, many, zone=None, soul=.4): return [(s, paint, zone, soul) for s in many.split()]
def minus(a, b): return lambda p: a(p) & ~b(p)

# Bumper
def _puff(p):
    """Bras et dos de Bumper : 1 bleu, 0 jaune, -1 couleur lue dans la texture."""
    x, y, z = p[..., 0], np.abs(p[..., 1]), p[..., 2]; s = .5 * y - .866 * z
    arm = (z < .31) & (y > np.where(z > .13, .108, .125 + (.13 - z) * .45))
    mitt = (z < -.032) | ((y < .247) & (z < .006) & (x > -.01))
    blue = np.where(s < -.042, True, np.where(s < .044, False, np.where(s < .106, True, mitt)))
    back = (x < -.03) & ~arm & (z > -.1) & (z < .3)
    return np.where(arm, blue, np.where(back, (z > .045) & (z < .13), -1)).astype(int)
def _suit(p): return box(z=(-.355, .368))(p) & (_puff(p) < 0)
HEROES['bumper'] = {'garde': box(x=(.022, 9), y=(-1, .058), z=(.336, .432)), 'cheveux': ('c79cf0',), 'tons':
    seen('ffcb2b', 'dab679 a27748', lambda p: _puff(p) == 0, .4) + seen('4fc3f7', '9dbccf 5a6884', lambda p: _puff(p) == 1, .4) + seen('ffcb2b', 'edc35a dab679 cd9944 a27748 b09172 b8a68c 8a6a4a', _suit, .5) + seen('4fc3f7', '9dbccf 758eb0 858c97 5a6884 8fa6c0', _suit, .5)
    + seen('c79cf0', 'c5aecb 987a95 8a7090 6a5570', both(box(z=(.418, 9)), box(x=(-9, -.004), z=(.36, 9))), .7)
    + seen('f3b18e', 'd99a80 a5705e c08070', both(box(x=(-.035, 9), z=(.325, .43)), box(z=(-.40, -.35))), .4)
    + seen('f6f1ff', 'aca2b0 8a84a1 c8c0cc 6a6478', box(z=(-9, -.386)), .4)}

# Glare
def _arm(p): return (np.abs(p[..., 1]) > .102 + np.maximum(0, .2 - p[..., 2]) * .2 + np.maximum(0, p[..., 2] - .15) * .27) & (p[..., 2] < .245) & (p[..., 2] > -.2)
HEROES['glare'] = {'garde': both(box(x=(.03, 9), y=(-1, .054), z=(.255, .377)), box(x=(.035, 9), y=(-1, .06), z=(.362, .41))), 'cheveux': ('3242b4',), 'tons':
    seen('8b52ea', '7654a6 492b72 5e3d8c 2e2040', minus(box(y=(-1, .18), z=(-.345, .265)), _arm), .6)
    + seen('c98058', 'd28270 c27a7d 7e3e45 7d3931 a05a4c 9b5834', both(_arm, box(x=(-.02, 9), y=(-1, .068), z=(.19, .39)), box(z=(-.45, -.408))), .15)
    + seen('ffc92b', '9b5834 7d3931 d29045 b8762c 663e30', minus(box(y=(-1, .13), z=(-.418, .032)), _arm), .5)
    + seen('3242b4', '3a4279 291e49 1c1a38 4c5490', both(box(x=(-9, .02), z=(.18, 9)), lambda p: box(y=(.03, .099), z=(.185, 9))(p) & (np.abs(p[..., 1]) < .08 + np.maximum(0, p[..., 2] - .215) * .6), box(z=(.41, 9))), .8)
    + seen('1fd0b8', '188f94 40b8ac 106068', box(x=(.0, 9), y=(-1, .05), z=(.0, .235)), .5)
    + seen('ff8c1e', 'c87038 9a5030', box(y=(-1, .03), z=(.425, .46)), .4)
    + seen('d9d2f4', 'bba8b9 7a6993 9a88a8', lambda p: np.abs(p[..., 2] - .37 - .5 * p[..., 0]) < .017, .4)
    + seen('f6f1ff', 'bba8b9 7a6993 663e56 d8d0dc', box(z=(-9, -.425)), .4)}

# Lido : les rayures suivent la hauteur sur le torse et l'axe du bras sur les manches.
_BAND, _SLEEVE = .0525, .050
def _sleeve(p): return (np.abs(p[..., 1]) > .116 + (p[..., 2] - .17) * .15) & (p[..., 2] > .1)
def _along(p): return .68 * np.abs(p[..., 1]) - .73 * p[..., 2]
def _neck(p):
    y, z = np.abs(p[..., 1]), p[..., 2]
    return (y < .078) & np.where(p[..., 0] > -.03, (y / .072) ** 2 + ((z - .337) / .062) ** 2 < 1, z > .326) | (z > .336)
def _swim(p): return ~_neck(p) & np.where(_sleeve(p), _along(p) < -.015, (p[..., 2] > -.179 - .1 * p[..., 0]) & (np.abs(p[..., 1]) < .15))
def _blue(p):
    z = p[..., 2]; torso = (np.mod((z - .204) / _BAND, 1) < .47) & (z > -.165); sleeve = (np.mod((-.034 - _along(p)) / _SLEEVE, 1) < .5) & (_along(p) < -.034)
    return np.where(_sleeve(p), sleeve, torso) & _swim(p)
def _bare(p): return ~_swim(p) & (p[..., 2] < .366 + np.maximum(0, p[..., 0] + .02) * 1.3)
HEROES['lido'] = {'garde': box(x=(.028, 9), y=(-1, .047), z=(.337, .424)), 'tons':
    [('ec6f6e', 'ff5f5a', minus(_swim, _blue), .12), ('574f97', '3f5be0', _blue, .12)]
    + seen('d98b62', 'd97963 c2646c 8d3b46 e1a578 ad5a68 6a3038', lambda p: _bare(p) & box(z=(-.445, .43))(p), .5)
    + seen('ffcb2b', 'e1a578 d8a860 a87848 8a6a50', both(box(z=(.425, 9)), box(x=(-9, .005), z=(.363, 9)), box(y=(.045, 9), z=(.385, 9))), .4)
    + seen('3b2a78', '5f4377 403050 2c2238', both(box(x=(-9, .03), z=(.39, .475)), box(z=(.442, .475))), .2)
    + seen('2fd6cc', '6eb5a7 3a8a88 90d8c8', box(x=(.03, 9), z=(.435, .48)), .5)
    + seen('9fe52e', 'a7b853 878544 5c4930 3a3020', box(z=(-9, -.422)), .5)}

# Mizzle
def _hand(p): return (np.abs(p[..., 1]) > .205) & (p[..., 2] < -.022 - (.275 - np.abs(p[..., 1])) * .6)
HEROES['mizzle'] = {'garde': box(x=(.035, 9), y=(-1, .052), z=(.25, .35)), 'cheveux': ('3fe0ac',), 'tons':
    seen('3fe0ac', '81c3a4 437064 2c4a44 60988a', both(box(z=(.345, 9)), box(x=(-9, .045), z=(.25, 9)), box(y=(.05, 9), z=(.25, 9))), .8)
    + seen('ffc61a', 'df9f26 eab11b cc801c f4c83c e4aa56 ae601c 873c0d f0d890', minus(box(z=(-.135, .262)), _hand), .5)
    + seen('f2a585', 'e19889 9e4552 c07868', both(_hand, box(x=(.0, 9), y=(-1, .055), z=(.19, .36))), .45)
    + seen('8d55ea', '6b499d 492257 5a3a80 3a2048', box(y=(-1, .135), z=(-.33, -.085)), .5)
    + seen('ff3f93', 'bb2e67 9e3050 7a2040 d85080', box(z=(-9, -.312)), .5)}

for _n, _c in dict(roz='f2a27c', magpie='dc9c7c', carom='96563a', drip='f4ac86', bumper='f3b18e', glare='c98058', lido='d98b62', mizzle='f2a585').items(): HEROES[_n]['peau'] = _c

# Réglages propres à teintes.py : zones de peau resserrées, préférence légère (5e valeur) là où la lumière mauve brouille les teintes.
def _roz_skin(p):
    x, y, z = p[..., 0], np.abs(p[..., 1]), p[..., 2]
    return ((y > .15) & (.34 * y - .94 * z > .085)) | ((y < .14) & (z < -.008)) | ((y < .095) & (x > -.02) & (z > .19) & (z < .4)) | (z < -.36)
HEROES['roz']['tons'] = [(t[0], t[1], _roz_skin, t[3]) if t[1] == 'f2a27c' else t for t in HEROES['roz']['tons']]
HEROES['roz']['garde'] = box(x=(.055, 9), y=(-1, .062), z=(.215, .38))
_swim_in = lambda p: _swim(p) | (((np.abs(p[..., 1]) / .072) ** 2 + ((p[..., 2] - .337) / .062) ** 2 > .74) & (p[..., 2] < .325) & (p[..., 0] > -.03))
_swim_wide = _swim_in
_swim_in = lambda p: _swim_wide(p) & (np.abs(p[..., 1]) < .21)
_skin_out = lambda p: _bare(p) & ~(_swim_in(p) & (p[..., 2] > .2) & (np.abs(p[..., 1]) < .1))
HEROES['lido']['tons'] = [t for t in HEROES['lido']['tons'] if t[1] not in ('ff5f5a', '3f5be0', 'd98b62')] + [('ec6f6e', 'ff5f5a', _swim_in, .5, lambda p: ~_blue(p)), ('b0608a', 'ff5f5a', _swim_in, .5, lambda p: ~_blue(p)), ('574f97', '3f5be0', _swim_in, .5, _blue), ('8a78b8', '3f5be0', _swim_in, .5, _blue)] + seen('d98b62', 'd97963 c2646c 8d3b46 e1a578 ad5a68 6a3038', _skin_out, .5)
