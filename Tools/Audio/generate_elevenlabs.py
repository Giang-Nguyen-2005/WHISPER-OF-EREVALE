"""Generates candidate sounds with ElevenLabs into Downloads/elevenlabs. Nothing goes into the game from here.

    python Tools/Audio/generate_elevenlabs.py --key-file <file> [--key-name <NAME>] --check
    python Tools/Audio/generate_elevenlabs.py --key-file <file> [--key-name <NAME>] --max-credits 10000 [--only Shot,Music]

The key is read from its own file (NAME=value, or just the key) at run time and only sent as a header. It is never printed or stored.
"""
import argparse, json, os, re, urllib.error, urllib.request

API, OUT = 'https://api.elevenlabs.io', 'Downloads/elevenlabs'
SOUND_MODEL, MUSIC_MODEL = 'eleven_text_to_sound_v3', 'music_v2_5'
CREDITS_PER_SECOND = 40  # Only an estimate for the budget; the reply says what a sound really cost (10 so far).
MUSIC_CREDITS_PER_SECOND = 12.5  # Music replies give no cost: 0.15 USD a minute against 0.12 for effects, which cost 10 credits a second.

DRY = ' Dry, close, no echo, no reverb, no music, no voice.'
SHOT = 'A single soft punchy shot of a small fantasy hand gun in a 2D game, short and round, pleasant when repeated. '
# name: (words, seconds, candidates)
SOUNDS = {
    'ShotRicochet': (SHOT + 'Light and snappy.' + DRY, .5, 2),
    'ShotPin': (SHOT + 'A little deeper and heavier.' + DRY, .5, 2),
    'ShotReturn': (SHOT + 'A little airy, with a small whoosh.' + DRY, .5, 2),
    'ShotAwakened': (SHOT + 'Very short and light, with a faint magical sparkle.' + DRY, .5, 2),
    'ReloadStart': ('A small magazine slides out of a hand gun, one light mechanical click.' + DRY, .5, 1),
    'ReloadEnd': ('A small magazine clicks into a hand gun, then the slide snaps shut. Light and mechanical.' + DRY, .8, 2),
    'EnemyHit': ('One tiny soft thud, a small creature is hit.' + DRY, .5, 2),
    'EnemyDeath': ('A small creature pops and falls apart into dust, short and soft.' + DRY, .6, 2),
    'Pickup': ('One tiny bright crystal chime, a gem is picked up, gentle.' + DRY, .5, 2),
    'Dash': ('One quick soft whoosh of air, a fast dodge.' + DRY, .5, 2),
    'LanceHit': ('A magic spear hits a body, short sharp impact with a soft metal ring.' + DRY, .6, 2),
    'PlayerHurt': ('One dull body hit, clear and short, no voice.' + DRY, .5, 2),
    'LevelUp': ('A short warm rising chime, a small reward.' + DRY, 1., 2),
    'CardPick': ('A card is chosen, soft paper flick with a small magical chime.' + DRY, .7, 2),
    'FlameBurst': ('A small fire burst, soft whoosh and crackle, short.' + DRY, .8, 1),
    'IceShatter': ('A small piece of ice shatters, crisp and light.' + DRY, .6, 1),
    'Lightning': ('One short electric zap, light crackle.' + DRY, .6, 1),
    'GravityOpen': ('A deep soft magical hum opens, like air being pulled in.' + DRY, 1., 1),
    'BossAppear': ('A big monster gives a low growl, heavy but not loud.' + DRY, 1.8, 1),
    'BossSlam': ('A heavy fist slams into earth, low thud with a few small stones.' + DRY, .8, 1),
    'BossEnrage': ('A big monster gives an angry short roar.' + DRY, 1.5, 1),
    'BossDeath': ('A big monster gives a last falling growl and collapses.' + DRY, 2., 1),
}
CALM = 'Instrumental, simple small-scale fantasy, low-key, even volume from start to end, no choir, no big drums, no build-up, no intro, no ending, suits a loop. '
DARK = ('Instrumental background music for fighting monsters in a cursed land at night. Serious, dark, focused and a little uneasy, in a minor key. Restrained and even in volume from start to end. '
        'Not playful, not cheerful, not cute, not folk, no plucked strings, no flute, no hand claps. Also not epic: no choir, no brass, no big drums, no build-up, no intro, no ending. Suits a loop. ')
MUSIC = {
    'TestMusic': (CALM + 'Relaxed and steady at a medium walking tempo: light hand percussion, plucked strings, soft bass.', 12, 1),  # Shows what music costs.
    'MusicMenu': (CALM + 'Calm and slow: soft plucked strings and a quiet warm pad.', 60, 1),
    # The first two run tracks sounded too playful.
    'MusicDarkA': (DARK + 'Exactly 90 beats per minute in 4/4. The same four-bar pattern repeats all the way through: low bowed strings, a soft deep pulse, a dark warm pad, a few sparse low piano notes.', 75, 1),
    'MusicDarkB': (DARK + 'Exactly 100 beats per minute in 4/4. The same four-bar pattern repeats all the way through: a muted low synth bass pulse, quiet ticking percussion, a cold airy pad, a short low cello motif.', 75, 1),
    'MusicRunB': (CALM + 'Relaxed and steady at exactly 100 beats per minute in 4/4: the same simple four-bar pattern repeats all the way through, light hand percussion, plucked strings, soft bass, no breaks and no fills.', 75, 1),
    'MusicRun': (CALM + 'Relaxed and steady at a medium walking tempo: light hand percussion, plucked strings, soft bass.', 75, 1),
}


def read_key(path, name):
    if not name: return open(path, encoding='utf-8-sig').read().strip()  # A file with nothing but the key.
    for line in open(path, encoding='utf-8-sig'):
        found = re.match(r'\s*(?:export\s+)?' + re.escape(name) + r'\s*=\s*["\']?([^"\'\s#]+)', line)
        if found: return found[1]
    raise SystemExit('No key with that name in the file.')


def call(key, path, body=None):
    data = json.dumps(body).encode() if body is not None else None
    request = urllib.request.Request(API + path, data, {'xi-api-key': key, 'Content-Type': 'application/json'})
    try:
        with urllib.request.urlopen(request, timeout=600) as reply: return reply.read(), reply.headers
    except urllib.error.HTTPError as error:
        raise SystemExit(f'{path.split("?")[0]} refused: {error.code} {error.read()[:400].decode("utf8", "replace")}')


def subscription(key):
    plan = json.loads(call(key, '/v1/user/subscription')[0])
    left = plan['character_limit'] - plan['character_count']
    print('plan', plan.get('tier'), '| credits left', left, 'of', plan['character_limit'], '| resets (unix)', plan.get('next_character_count_reset_unix'),
          '| can go past the included credits:', plan.get('can_extend_character_limit'), plan.get('max_character_limit_extension'))
    return plan.get('tier'), left


def main():
    args = argparse.ArgumentParser()
    args.add_argument('--key-file', required=True); args.add_argument('--key-name', default='')
    args.add_argument('--check', action='store_true'); args.add_argument('--only', default=''); args.add_argument('--max-credits', type=int, default=0)
    args.add_argument('--plan', default=''); args.add_argument('--credits-left', type=int, default=0)  # Read off the website when the key may not see the account.
    args = args.parse_args(); key = read_key(args.key_file, args.key_name)
    tier, left = (args.plan, args.credits_left) if args.plan else subscription(key)
    if args.check: return
    budget, spent = min(args.max_credits, left // 2), 0
    os.makedirs(OUT, exist_ok=True); wanted = [w for w in args.only.split(',') if w]
    jobs = [(n, *v, False) for n, v in SOUNDS.items()] + [(n, *v, True) for n, v in MUSIC.items()]
    for name, words, seconds, count, music in jobs:
        if wanted and not any(name.startswith(w) for w in wanted): continue
        if music and tier == 'free': print(name, 'skipped: music needs a paid plan'); continue
        rate = MUSIC_CREDITS_PER_SECOND if music else CREDITS_PER_SECOND
        for i in range(count):
            target = f'{OUT}/{name}_c{i + 1}.mp3'
            if os.path.exists(target): continue  # Already paid for.
            if spent + seconds * rate > budget: raise SystemExit(f'Stopped at the budget: {spent} of {budget} credits used.')
            if music: body, path = dict(prompt=words, music_length_ms=seconds * 1000, force_instrumental=True, model_id=MUSIC_MODEL), '/v1/music'
            else: body, path = dict(text=words, duration_seconds=seconds, prompt_influence=.5, model_id=SOUND_MODEL), '/v1/sound-generation'
            sound, headers = call(key, path + '?output_format=mp3_44100_128', body)
            open(target, 'wb').write(sound)
            cost = headers.get('character-cost'); spent += int(cost) if cost else int(seconds * rate)
            print(target, len(sound), 'bytes, cost', cost, '| total', spent, 'of', budget, flush=True)


if __name__ == '__main__': main()
