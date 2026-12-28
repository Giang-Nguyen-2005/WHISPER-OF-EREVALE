"""Turns the ElevenLabs candidates (generate_elevenlabs.py) into game clips: trimmed, level-matched, music cut to a clean loop.
Run from the project root: python Tools/Audio/make_eleven.py. The clips go to Assets/_Game/Audio/Eleven; the CC0 clips stay in Audio/Game."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_sounds as m
from make_sounds import cut, save
m.OUT = 'Assets/_Game/Audio/Eleven'
SRC = 'Downloads/elevenlabs/'
def e(name): return f'{SRC}{name}.mp3'

def shot(name, seconds, high, body=1.):
    # Two recordings and one of them a little lower: three variants of one voice. Less deep bass, so a fast gun does not boom.
    for i, (take, pitch) in enumerate([(1, 1.), (2, 1.), (1, .94)]):
        p = e(f'{name}_c{take}'); save(f'{name}_{i + 1}', seconds, cut(p, pitch=pitch, high=high, low=9000), cut(p, pitch=pitch, high=900, low=7000, gain=.35), fade=.6)

def effects():
    shot('ShotRicochet', .18, 230); shot('ShotPin', .22, 190); shot('ShotReturn', .22, 230); shot('ShotAwakened', .12, 260)
    save('ReloadStart', .24, cut(e('ReloadStart_c1'), low=8000), fade=.3)
    save('ReloadEnd', .6, cut(e('ReloadEnd_c1'), .03, .14, low=8000, gain=.5), cut(e('ReloadEnd_c1'), .195, .4, low=8000, at=.3), fade=.3)  # The slide is .3 s in.
    save('EnemyHit_1', .08, cut(e('EnemyHit_c2'), pitch=.75, low=3000)); save('EnemyHit_2', .08, cut(e('EnemyHit_c2'), pitch=.62, low=3000))
    save('EnemyDeath_1', .3, cut(e('EnemyDeath_c1'), low=6000)); save('EnemyDeath_2', .3, cut(e('EnemyDeath_c2'), low=5000)); save('EnemyDeath_3', .3, cut(e('EnemyDeath_c1'), pitch=.85, low=5000))
    save('Pickup', .2, cut(e('Pickup_c1'), low=7000))
    save('LanceHit_1', .28, cut(e('LanceHit_c1'), low=5000, gain=.5), cut(e('BossSlam_c1'), pitch=1.7, high=120, gain=1.))
    save('LanceHit_2', .28, cut(e('LanceHit_c2'), low=5000, gain=.5), cut(e('BossSlam_c1'), pitch=1.9, high=120, gain=1.))
    save('PlayerHurt_1', .25, cut(e('PlayerHurt_c2'), high=120)); save('PlayerHurt_2', .25, cut(e('PlayerHurt_c1'), high=120))
    save('LevelUp', .7, cut(e('LevelUp_c2'), low=7000)); save('CardPick', .35, cut(e('CardPick_c1'), .26, low=7000))
    save('FlameBurst', .6, cut(e('FlameBurst_c1'), .2, high=100)); save('IceShatter', .4, cut(e('IceShatter_c1'), .2, low=8000)); save('Lightning', .32, cut(e('Lightning_c1'), low=6500))
    save('GravityOpen', .9, cut(e('GravityOpen_c1'), drive=5))
    save('BossAppear', 1.6, cut(e('BossAppear_c1'), drive=8)); save('BossSlam', .5, cut(e('BossSlam_c1'), drive=2.5))
    save('BossEnrage', 1.4, cut(e('BossEnrage_c1'), high=80)); save('BossDeath', 1.6, cut(e('BossDeath_c1'), drive=3))

def features(x):
    n, hop = 2048, 441; mono = x.mean(1); idx = np.arange(0, len(mono) - n, hop)
    s = np.log1p(200 * np.abs(np.fft.rfft(mono[idx[:, None] + np.arange(n)] * np.hanning(n), axis=1))[:, 2:240]); return s - s.mean(0)

def music(source, name, shortest, last, rms, longest=1e9, lows=1.):
    # Finds two places at least `shortest` seconds apart that sound alike for 2.5 s, and joins them there with a short blend.
    x = m.load(e(source))
    if lows < 1: x = x * lows + m.sosfilt(m.butter(1, 220, 'high', fs=44100, output='sos'), x, axis=0) * (1 - lows)  # Small speakers cannot play a drone this deep.
    f = features(x)[:int(last * 100)]; f /= np.linalg.norm(f, axis=1, keepdims=True) + 1e-9; w = 250; best = (-1, 0, 0)
    for gap in range(int(shortest * 100), min(int(longest * 100), len(f) - w - 20)):  # Same distance apart = one diagonal, so a running sum is enough.
        same = np.concatenate([[0], np.cumsum((f[:-gap] * f[gap:]).sum(1))]); mean = (same[w:] - same[:-w]) / w
        k = 20 + int(np.argmax(mean[20:]))
        if mean[k] > best[0]: best = (mean[k], k, k + gap)
    score, a, b = best; a, b, r = a * 441, b * 441, 6615; mono = x.mean(1); ref = mono[a:a + 22050]
    fit = [float(np.dot(ref, mono[b + d:b + d + 22050]) / np.linalg.norm(mono[b + d:b + d + 22050])) for d in range(-900, 901, 3)]; b += range(-900, 901, 3)[int(np.argmax(fit))]
    y = x[a:b].copy(); t = np.linspace(0, np.pi / 2, r)[:, None]
    y[-r:] = y[-r:] * np.cos(t) + x[a - r:a] * np.sin(t)  # Ends in what comes before the start, so the loop runs on.
    y *= rms / np.sqrt((y ** 2).mean()); top = np.abs(y).max(); y = y if top < .9 else np.tanh(y / .9) * .9
    m.write(name, y); m.used[name] = [e(source)]
    print(name, 'from', round(a / 44100, 2), 'to', round(b / 44100, 2), 'length', round((b - a) / 44100, 2), 'likeness', round(score, 3), 'waveform match', round(max(fit) / np.linalg.norm(ref), 2), 'peak', round(float(np.abs(y).max()), 2))

if __name__ == '__main__':
    effects(); music('MusicMenu_c1', 'MusicMenu', 40, 57, .10); music('MusicDarkA_c1', 'MusicBattle', 53.2, 74, .10, 53.5, .12); music('MusicDarkB_c1', 'MusicBoss', 47.9, 69, .10, 48.1, .12)
    lines = ['# Sounds made with ElevenLabs', '', 'Generated with ElevenLabs (Starter plan) on 28 Dec 2026; the words used are in `Tools/Audio/generate_elevenlabs.py`. Trimmed, filtered and level-matched by `Tools/Audio/make_eleven.py`.',
             'Starter needs no attribution. The music terms allow this plan for personal and small indie games; the music may not be released on streaming services.', '', '| Game file | Made from |', '|---|---|']
    lines += [f"| {n} | {', '.join(os.path.basename(p) for p in ps)} |" for n, ps in m.used.items()]
    open(m.OUT + '/CREDITS.md', 'w', encoding='utf8', newline='\n').write('\n'.join(lines) + '\n')
