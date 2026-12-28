"""Cuts, layers and level-matches the downloaded CC0 recordings into the clips the game uses.
Run from the project root: python Tools/Audio/make_sounds.py   (needs numpy, scipy, opencv; sources in Downloads/audio-src)
Nothing is synthesised: every clip is made of the recordings named in its line. The list is also written to CREDITS.md."""
import os, wave, numpy as np, cv2
from scipy.signal import butter, sosfilt, resample
SRC, OUT, RATE = 'Downloads/audio-src', 'Assets/_Game/Audio/Game', 44100
GUNS = SRC + '/x1/Prepared SFX Library/'
used, cache = {}, {}

def load(path):
    if path in cache: return cache[path]
    c = cv2.VideoCapture(path, cv2.CAP_MSMF, [cv2.CAP_PROP_AUDIO_STREAM, 0, cv2.CAP_PROP_VIDEO_STREAM, -1, cv2.CAP_PROP_AUDIO_DATA_DEPTH, cv2.CV_32F])
    parts = []
    while c.grab():
        n, base = int(c.get(cv2.CAP_PROP_AUDIO_TOTAL_CHANNELS)), int(c.get(cv2.CAP_PROP_AUDIO_BASE_INDEX))
        parts.append(np.stack([c.retrieve(flag=base + k)[1].ravel() for k in range(n)], 1))
    x, rate = np.concatenate(parts).astype(float), int(c.get(cv2.CAP_PROP_AUDIO_SAMPLES_PER_SECOND))
    if rate != RATE: x = resample(x, int(len(x) * RATE / rate))
    cache[path] = x
    return x

def cut(path, start=0., length=None, pitch=1., low=None, high=None, gain=1., at=0., trim=True, drive=0.):
    """One layer: part of a recording, optionally slower or faster, filtered, and placed `at` seconds into the clip."""
    x = load(path).mean(1)[int(start * RATE):]
    if length: x = x[:int(length * RATE * pitch)]
    if trim:  # Drop the silence in front, so the sound starts with the action.
        loud = np.abs(x) > np.abs(x).max() * 0.06
        x = x[max(0, int(np.argmax(loud)) - 44):]
    if pitch != 1.: x = np.interp(np.arange(0, len(x) - 1, pitch), np.arange(len(x)), x)
    if low: x = sosfilt(butter(2, low, 'low', fs=RATE, output='sos'), x)
    if high: x = sosfilt(butter(2, high, 'high', fs=RATE, output='sos'), x)
    if drive: x = sosfilt(butter(2, 90, 'high', fs=RATE, output='sos'), np.tanh(x / np.abs(x).max() * drive))  # Adds overtones: a deep roar must also be heard on laptop speakers.
    x = x / (np.abs(x).max() + 1e-9) * gain
    return np.concatenate([np.zeros(int(at * RATE)), x]), path

def loudness(x):
    x = sosfilt(butter(2, 220, 'high', fs=RATE, output='sos'), x)  # Small speakers and ears barely register the deep part.
    w = int(.05 * RATE)
    return max(np.sqrt((x[i:i + w] ** 2).mean()) for i in range(0, max(1, len(x) - w), w // 2))

def save(name, seconds, *layers, fade=.4):
    """Mixes the layers, fades the end, and brings every clip to the same loudness. Differences between events live in SoundLibrary."""
    x = np.zeros(int(seconds * RATE))
    for y, _ in layers: n = min(len(x), len(y)); x[:n] += y[:n]
    last = np.nonzero(np.abs(x) > np.abs(x).max() * .004)[0][-1] + 1; x = x[:last]
    f = int(len(x) * fade); x[-f:] *= np.linspace(1, 0, f) ** 1.5; x[:22] *= np.linspace(0, 1, 22)
    x *= min(.14 / loudness(x), .95 / np.abs(x).max())
    peak = np.abs(x).max()
    if peak > .85: x = np.tanh(x / .85 * 1.1) / np.tanh(peak / .85 * 1.1) * .85  # Rounds off lone spikes.
    write(name, x[:, None]); used[name] = sorted({p for _, p in layers})

def write(name, x):
    os.makedirs(OUT, exist_ok=True)
    with wave.open(f'{OUT}/{name}.wav', 'wb') as f:
        f.setnchannels(x.shape[1]); f.setsampwidth(2); f.setframerate(RATE); f.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())

def gun(p): return GUNS + p
def rpg(p): return f'{SRC}/x3/{p}.ogg'

def shots(name, near, near_at, mid, mid_at, seconds, low, body):
    # A close microphone gives the crack, a farther one a short tail; the same shot played slower adds weight.
    for i, (a, b, pitch) in enumerate([(0, 0, 1.), (1, 1, 1.), (0, 1, .95)]):
        save(f'{name}_{i + 1}', seconds, cut(gun(near), near_at[a] - .02, .4, pitch, low), cut(gun(near), near_at[a] - .02, .4, pitch * .5, 420, gain=body),
             cut(gun(mid), mid_at[b] - .02, .4, pitch, low * .6, gain=.3, at=.004), fade=.6)

def main():
    # Guns: three voices for three ammo cards, plus the fast Awakening gun.
    shots('ShotRicochet', 'Bersa/F_47P.wav', (.33, 4.41), 'Bersa/F_41P.wav', (.43, 4.80), .20, 6500, .55)
    shots('ShotPin', '1911/A_42P.wav', (.94, 5.0), '1911/A_34P.wav', (2.2, 6.66), .25, 5200, .8)
    shots('ShotReturn', 'Smith & Wesson 642/V_27P.wav', (.81, 6.21), 'Smith & Wesson 642/V_22P.wav', (.67, 5.5), .24, 5800, .7)
    for i, t in enumerate((.31, 3.5, 6.73)):
        g = gun('Carl Gustav M45/G_31P.wav'); save(f'ShotAwakened_{i + 1}', .13, cut(g, t - .02, .3, 1, 6000), cut(g, t - .02, .3, .5, 450, gain=.5), fade=.6)
    # Reload: magazine out at the start; magazine in and slide at the end. The slide is SLIDE seconds into ReloadEnd.
    r = f'{SRC}/2-reload/gunreload1.wav'
    save('ReloadStart', .26, cut(r, .05, .26, 1, 7000), fade=.25)
    save('ReloadEnd', .72, cut(r, .79, .40, 1, 7000, gain=.45, trim=False), cut(r, 1.24, .32, 1, 7000, gain=1., at=.45, trim=False), fade=.2)
    # Player
    save('Dash_1', .26, cut(rpg('blade_03'), pitch=.6, low=2800), cut(rpg('misc_02'), pitch=1.3, gain=.35, low=500))
    save('Dash_2', .26, cut(rpg('blade_02'), pitch=.6, low=2800), cut(rpg('misc_02'), pitch=1.4, gain=.35, low=500))
    save('LanceHit_1', .28, cut(rpg('blade_01'), low=6000), cut(rpg('misc_02'), pitch=1.2, gain=.9))
    save('LanceHit_2', .28, cut(rpg('blade_01'), pitch=.9, low=6000), cut(rpg('wood_03'), pitch=.8, gain=.6, low=2500))
    save('PlayerHurt_1', .32, cut(rpg('wood_03'), pitch=.75, low=3500), cut(rpg('misc_02'), gain=.8))
    save('PlayerHurt_2', .32, cut(rpg('wood_03'), pitch=.68, low=3500), cut(rpg('misc_02'), pitch=1.1, gain=.8))
    save('GuardBlock', .5, cut(rpg('metal_01'), low=6000), cut(rpg('spell_01'), pitch=1.3, gain=.35))
    save('PlayerDeath', 1.0, cut(rpg('misc_02'), pitch=.6), cut(rpg('metal_02'), pitch=.45, low=1800, gain=.6))
    save('Awaken', 1.1, cut(rpg('spell_01'), pitch=.7), cut(rpg('spell_fire_04'), low=5000, gain=.6), cut(rpg('item_gem_04'), gain=.3, at=.1))
    # Enemies
    save('EnemyHit_1', .09, cut(rpg('item_wood_02'), pitch=.8, low=3000)); save('EnemyHit_2', .09, cut(rpg('wood_02'), pitch=.7, low=3000))
    save('EnemyHit_3', .09, cut(rpg('misc_03'), pitch=.9, low=3000))
    save('EnemyDeath_1', .26, cut(rpg('creature_misc_01'), low=4500)); save('EnemyDeath_2', .30, cut(rpg('creature_misc_05'), low=4000))
    save('EnemyDeath_3', .30, cut(rpg('creature_slime_03'), low=4000))
    save('EnemyShot', .35, cut(rpg('spell_fire_07'), pitch=1.2, low=3500))
    save('SurgeWarning', 1.0, cut(rpg('creature_roar_03'), pitch=.85, drive=6), cut(rpg('metal_02'), pitch=.5, low=2500, gain=.35))
    save('EliteAppear', .8, cut(rpg('creature_roar_01'), pitch=.9, drive=6), cut(rpg('metal_03'), pitch=.7, low=3500, gain=.4))
    save('EliteWarning', .35, cut(rpg('metal_03'), pitch=1.25, low=5000)); save('EliteDeath', .9, cut(rpg('creature_die_01'), pitch=1.3, drive=6), cut(rpg('stones_04'), low=3500, gain=.5))
    # Bosses
    save('BossAppear', 1.9, cut(rpg('creature_roar_02'), pitch=.85, drive=6), cut(rpg('creature_roar_03'), pitch=.6, gain=.7, at=.15, drive=6), cut(rpg('stones_02'), pitch=.6, low=2500, gain=.4))
    save('BossWarning', .5, cut(rpg('metal_02'), pitch=.85, low=5000), cut(rpg('metal_02'), pitch=1.13, low=5000, gain=.7, at=.12))
    save('BossAttack', .7, cut(rpg('spell_fire_06'), pitch=.8, low=5000), cut(rpg('misc_02'), gain=.7))
    save('BossSlam', .7, cut(rpg('misc_02'), pitch=.7), cut(rpg('stones_04'), pitch=.7, low=4000, gain=.7))
    save('BossEnrage', 1.7, cut(rpg('creature_roar_03'), pitch=.7, drive=6), cut(rpg('spell_fire_05'), low=5000, gain=.5))
    save('BossDeath', 2.2, cut(rpg('creature_roar_02'), pitch=.7, drive=6), cut(rpg('stones_03'), pitch=.7, low=3500, gain=.5, at=.3), cut(rpg('misc_02'), pitch=.5, gain=.8, at=.1))
    # Skills
    save('FlameBurst', .6, cut(rpg('spell_fire_06'), low=5000), cut(rpg('misc_02'), gain=.5))
    save('SolarBurst', 1.3, cut(rpg('spell_fire_04'), pitch=.8, low=5000), cut(rpg('misc_02'), pitch=.55, gain=1.))
    save('FrostWind', .8, cut(rpg('spell_fire_03'), pitch=1.3, low=6500, high=900)); save('Blizzard', 1.4, cut(rpg('spell_fire_03'), low=6000, high=700), cut(rpg('stones_02'), pitch=1.4, gain=.3, low=6000))
    save('IceShatter', .45, cut(rpg('stones_01'), pitch=1.35, low=7000)); save('Lightning', .4, cut(rpg('spell_02'), low=6000), cut(rpg('misc_02'), pitch=.8, gain=.7))
    save('GravityOpen', .9, cut(rpg('spell_01'), pitch=.55, low=2500)); save('GravityCollapse', .7, cut(rpg('misc_02'), pitch=.6), cut(rpg('spell_01'), pitch=.8, low=3000, gain=.5))
    save('SkyLance', .8, cut(rpg('blade_02'), pitch=.6, low=5000), cut(rpg('misc_02'), pitch=.7, gain=.9, at=.08)); save('EchoBurst', .4, cut(rpg('spell_01'), pitch=1.4, low=5000), cut(rpg('misc_02'), gain=.6))
    # Rewards and menus
    save('Pickup', .16, cut(rpg('item_gem_01'), low=5000)); save('LevelUp', .8, cut(rpg('item_gem_04'), low=6000), cut(rpg('spell_01'), pitch=1.2, low=4000, gain=.6))
    save('CardPick', .55, cut(rpg('book_01'), pitch=1.2, low=6000, gain=.5), cut(rpg('spell_01'), pitch=1.5, low=5000)); save('ChestOpen', .7, cut(rpg('lock_01'), low=6000), cut(rpg('item_coins_02'), low=6000, gain=.7, at=.12))
    save('Victory', 1.8, cut(rpg('spell_01'), low=5000), cut(rpg('item_coins_04'), low=5500, gain=.6, at=.25), cut(rpg('item_gem_04'), gain=.6, at=.1, low=6000))
    save('Defeat', 1.5, cut(rpg('metal_02'), pitch=.38, low=1500), cut(rpg('misc_02'), pitch=.5, gain=.7))
    save('MenuMove', .06, cut(rpg('wood_02'), low=4500)); save('MenuConfirm', .3, cut(rpg('item_misc_04'), low=6000)); save('MenuBack', .16, cut(rpg('wood_01'), pitch=.85, low=5000))
    save('MenuDeny', .22, cut(rpg('wood_05'), pitch=.8, low=2500)); save('Purchase', .5, cut(rpg('item_coins_02'), low=6000))
    music()
    print(len(used), 'clips')
    credits()

def music():
    # 288 beats of 60/152 s: cut the few silent milliseconds an MP3 adds, so the loop has no gap, and blend the join.
    p = f'{SRC}/6-battle/jrpg_battle_loop.mp3'; x = load(p); n = round(288 * 60 / 152 * RATE)
    start = int(np.argmax(np.abs(x).max(1) > .12)); start = min(start, len(x) - n); y = x[start:start + n].copy()
    k = min(start, 220)
    if k > 0: r = np.linspace(0, 1, k)[:, None]; y[-k:] = y[-k:] * (1 - r) + x[start - k:start] * r
    y *= .55 / np.abs(y).max(); write('MusicBattle', y); used['MusicBattle'] = [p]
    print('battle loop: start', start, 'length', len(y) / RATE)
    import shutil; q = f'{SRC}/5-forest/forest_2.ogg'; shutil.copyfile(q, OUT + '/MusicMenu.ogg'); used['MusicMenu'] = [q]

PAGES = {'1-firearm': ('The Free Firearm Sound Library', 'Ben Jaszczak et al. (submitted by bart)', 'https://opengameart.org/content/the-free-firearm-sound-library'),
         '2-reload': ('Gun reload sounds', 'SpringySpringo', 'https://opengameart.org/content/gun-reload-sounds'),
         '3-rpg': ('80 CC0 RPG SFX', 'rubberduck', 'https://opengameart.org/content/80-cc0-rpg-sfx'),
         '5-forest': ('Cathedral in the forest (ambient loop)', 'congusbongus', 'https://opengameart.org/content/cathedral-in-the-forest-ambient-loop'),
         '6-battle': ('JRPG Epic Rock Battle Theme #1', 'HydroGene', 'https://opengameart.org/content/jrpg-epic-rock-battle-theme-1')}
def credits():
    folder = lambda p: {'x1': '1-firearm', 'x3': '3-rpg'}.get(p.split('/')[2], p.split('/')[2])
    lines = ['# Sound and music credits', '', 'All sources are CC0 1.0 (public domain), as shown on their pages on 28 Dec 2026. Credit is not required; it is given anyway.', '',
             '| Source | Author | Page |', '|---|---|---|'] + [f'| {a} | {b} | {c} |' for a, b, c in PAGES.values()]
    lines += ['', 'Edits: cut to length, silence removed, layered, filtered, pitch and level adjusted by `Tools/Audio/make_sounds.py`. `MusicMenu.ogg` is unchanged.', '', '| Game file | Made from |', '|---|---|']
    lines += [f"| {n} | {', '.join(os.path.basename(p) for p in ps)} ({PAGES[folder(ps[0])][0]}) |" for n, ps in used.items()]
    open(OUT + '/CREDITS.md', 'w', encoding='utf8', newline='\n').write('\n'.join(lines) + '\n')

if __name__ == '__main__': main()
