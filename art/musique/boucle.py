"""Découpe une boucle de mesures entières, cale le raccord à l'échantillon près et l'exporte en OGG normalisé."""
import subprocess
import numpy as np

SR = 44100
HOP = 441
FADE = 0.12
OUT = '../../jeu/Assets/Musique/'
# fichier brut, sortie, tempo, mesures, départ en centièmes de seconde
LOOPS = (('mares', 'Mares', 126, 10, 66), ('casse', 'Casse', 136, 12, 858), ('monstre', 'Monstre', 150, 16, 64), ('duel', 'Duel', 144, 12, 81))

for name, out, bpm, bars, start in LOOPS:
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', name + '-brut.mp3', '-ac', '2', '-ar', str(SR), '-f', 'f32le', '-'],
                         capture_output=True, check=True).stdout
    x = np.frombuffer(raw, dtype='f4').reshape(-1, 2)
    mono = x.mean(1)
    begin, length = start * HOP, round(bars * 240 / bpm * SR)
    k = int(FADE * SR)
    reference = mono[begin:begin + 8000]
    reach = range(-1500, min(1500, len(mono) - begin - length - max(k, 8000)))
    offset = max(reach, key=lambda o: float(np.dot(reference, mono[begin + length + o:begin + length + o + 8000])))
    length += offset
    angle = np.linspace(0, np.pi / 2, k)[:, None]
    loop = x[begin:begin + length].copy()
    loop[:k] = x[begin:begin + k] * np.sin(angle) + x[begin + length:begin + length + k] * np.cos(angle)
    level = subprocess.run(['ffmpeg', '-hide_banner', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-af', 'loudnorm=print_format=summary', '-f', 'null', '-'],
                           input=loop.tobytes(), capture_output=True).stderr.decode('utf8', 'ignore')
    lufs = float(next(l for l in level.splitlines() if 'Input Integrated' in l).split()[2])
    gain = min(10 ** ((-16 - lufs) / 20), 0.84 / float(np.abs(loop).max()))
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '3', OUT + out + '.ogg'],
                   input=(loop * gain).astype('f4').tobytes(), check=True)
    print(out, 'durée %.3f s' % (length / SR), 'décalage', offset, 'entrée %.1f LUFS' % lufs, 'gain %.2f' % gain)
