# Tools (placeholder content generators)

Unity ignores this folder. These scripts made the placeholder art and sounds; tweak and re-run them, or replace their
output with hand-made assets (same file names) whenever you like.

Aseprite: `~/src/aseprite/build/bin/aseprite` (built from source). Run every script from a scratch folder, since they
write intermediate PNGs into the current directory.

## Sound effects: `Sfx/synth.py`
`python3 Tools/Sfx/synth.py Assets/_Project/Resources/Sfx` writes every effect as a WAV. Each entry in the `S` table is
one sound: a mix of voices (square/triangle/saw/sine/noise), with pitch slides and envelopes, plus a loudness factor.
The game plays them by file name (`Sfx.Play("slash")`), so a better `slash.wav` dropped in replaces the placeholder.

## Raccoon: `Art/Raccoon/`
- `base.py`: the original parts (head, body, scarf, legs, tail) and the idle.
- `anim.py`: poses every animation from those parts. Each `ANIMS` entry is (tag, frames with durations, loops?).
  Run `python3 anim.py`, which writes the layer PNGs, `manifest.json` and `anim_preview.png`. `python3 zoom.py run,attack`
  renders a big preview of chosen tags.
- `make_anim.lua` builds the .aseprite file:
  `aseprite -b --script-param dir=$PWD --script-param out=<project>/Assets/_Project/Art/Characters/Raccoon.aseprite --script make_anim.lua`

## Enemies: `Art/Enemies/`
- `enemies.py`: the idle sprites for all six enemies (`python3 enemies.py`).
- `enemy_anims.py`: extra poses (Ronin Rat windup/attack, Bark Beetle windup/charge, Crow Bomber drop) plus
  `anim_meta.json` for building them. `termite_charge.py` makes the Termite's charge.
- `make_enemy_tags.lua` builds one enemy file from its PNGs. Parameters are dir, name, out, w, h, frames, dur (comma
  list), pal (comma list of hex colors) and tags (`idle:1-2,windup:3-3`).

Code plays enemy tags by name (`EnemyBase.PlayAnim`), so a missing tag just keeps the idle.

## Props: `Art/Props/totem.py`
`python3 Tools/Art/Props/totem.py Assets/_Project/Art/Resources/Props` writes the item totem, `ItemTotem.png` and
`ItemTotem_Spent.png` (dark eyes). It's loaded at runtime from Resources, so no prefab is needed.

## Generation tests: `Tests/LayoutV3/`
Stress test for the V3 (corridor) generator, run outside Unity:
`cd Tools/Tests/LayoutV3 && DOTNET_ROLL_FORWARD=Major dotnet run -c Release`. It builds 10,000 floors per profile and checks
for overlaps, corridors meeting their exits, a main path that never goes up, two-way branches and required rooms.
It also writes `map0-2.txt`; `python3 draw.py` turns them into PNG pictures of example floors.
