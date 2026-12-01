# Balance plan (draft, Nov 30): edit freely

Phase 2, item 3 ("hits-to-kill balance pass"). Edit the numbers, strike what you don't want, and mark decisions with
**OK** or **NO**. Once it's settled I'll apply it (builders, Items.md / Enemies.md, change logs) and delete this file.

**Goal:** every item you pick up should change fights in a way you can *feel*: one hit fewer, an attack you can now
punish, a room that's survivable. A +20% that never changes a hit count is invisible.

---

## 1. Fix the model first: damage tiers changed

The "Hits to kill" lines in `Enemies.md` assume **0–5 stacked Sharp Claws** (10 / 13 / 15 / 18 / 20 / 23). Since the
one-copy-per-run switch, the slash damage a player can actually have is:

| Build | Slash |
|---|---|
| Nothing | **10** |
| Bottle Shard (+20%) | **12** |
| Sharp Claws (+35%) | **14** |
| Both | **16** |
| Cursed Mask (×2) on top of the above | 20 / 24 / 28 / 32 |

Plus **×2** on a sneak attack and on a staggered enemy, for every build.

- [ ] Rewrite every "Hits to kill" line as **10 · 12 · 14 · 16** (+ staggered, + elite).

## 2. Enemy HP ladder

A small set of HP steps, chosen so that **each damage item drops a hit, and having both drops another** wherever possible:

| Step | Hits at 10 · 12 · 14 · 16 | Feel |
|---|---|---|
| 20 | 2 · 2 · 2 · 2 | fodder: never changes, on purpose |
| 24 | 3 · 2 · 2 · 2 | light: any damage item = 2 hits |
| 36 | 4 · 3 · 3 · 3 | standard: any damage item = 3 hits |
| 48 | 5 · 4 · 4 · 3 | sturdy: one item −1, both −2 |
| 56 | 6 · 5 · 4 · 4 | heavy: each item −1, Sharp Claws −2 |

Proposed HP (current → new), hits at 10 · 12 · 14 · 16:

| Enemy | Now | Hits now | **New** | Hits new | Note |
|---|---|---|---|---|---|
| Bat Roost | 15 | 2 · 2 · 2 · 1 | **15** | same | keep |
| Caterpillar Crawler | 20 | 2 · 2 · 2 · 2 | **20** | same | fodder |
| Crow Bomber | 20 | 2 · 2 · 2 · 2 | **20** | same | fodder |
| Sniper Crow | 25 | 3 · 3 · 2 · 2 | **24** | 3 · 2 · 2 · 2 | |
| Heartwood Borer | 30 | 3 · 3 · 3 · 2 | **24** | 3 · 2 · 2 · 2 | short pop-out windows |
| Spore Puff | 30 | 3 · 3 · 3 · 2 | **24** | 3 · 2 · 2 · 2 | rooted; or 36 if it dies too fast |
| Flying Squirrel | 35 | 4 · 3 · 3 · 3 | **36** | same | |
| Ronin Rat | 40 | 4 · 4 · 3 · 3 | **36** | 4 · 3 · 3 · 3 | the classic example |
| Tongue Frog | 40 | 4 · 4 · 3 · 3 | **36** | 4 · 3 · 3 · 3 | |
| Wasp Nest | 40 | 4 · 4 · 3 · 3 | **36** | 4 · 3 · 3 · 3 | |
| Weaver Spider | 45 | 5 · 4 · 4 · 3 | **48** | same | |
| Pillbug Roller | 45 | 5 · 4 · 4 · 3 | **48** | same | |
| Bark Beetle | 50 | 5 · 5 · 4 · 4 | **48** | 5 · 4 · 4 · 3 | |
| Leaf Mantis | 50 | 5 · 5 · 4 · 4 | **48** | 5 · 4 · 4 · 3 | |
| Shellback Snail | 55 | 6 · 5 · 4 · 4 | **56** | same | |
| Termite Soldier | 60 | 6 · 5 · 5 · 4 | **56** | 6 · 5 · 4 · 4 | |
| Amber Slug | 60 | 6 · 5 · 5 · 4 | **56** | 6 · 5 · 4 · 4 | |
| Quill Brute | 160 | 16 · 14 · 12 · 10 | **144** | 15 · 12 · 11 · 9 | tank; stagger matters more than hits |
| Nest Mother (boss) | 400 | 40 · 34 · 29 · 25 | **?** | | see §5 |

Elites stay ×1.8 HP (e.g. 36 → 65: 7 · 6 · 5 · 5).

- [ ] Your call: any enemy that should break the ladder on purpose?
- [ ] HP is set in the **builders** in `GreyboxSetup.cs` (re-running *Build Enemies* resets prefabs), not the prefabs.

## 3. Enemy damage and floor scaling

Today every enemy hit does **1 mask** (5 masks), on every floor.

- [ ] Floors 1–3 (Canopy): keep 1 mask for everything? **(proposed: yes)**
- [ ] Trunk: 2-mask hits only on the slow, readable, unparryable attacks (Brute stampede, Borer lunge?), or scale
  through *more enemies per room* instead? **(proposed: more enemies and elites, not more damage, for now)**
- [ ] Elite chance (5% + 2%/floor): fine, or a flat 10% from floor 3?

## 4. Item economy over a run

Rough items **by the boss** (3 Canopy floors): treasure 3 + spoils 3 + challenge ~1.5 + secret ~0.7 + shop 0–2
≈ **8–10 items**.

- [ ] Is ~9 items by Boss 1 the target? (Fewer = each pick matters more; more = builds come together sooner.)
- [ ] Damage items: at 75% Common on floor 1, how often does a run have *no* damage item by the boss? I can simulate
  this from the loot table (cheap).
- [ ] Shop prices (15 / 30 / 55) vs shinies per floor: can you usually afford one item per shop?

## 5. Boss 1: the Nest Mother

400 HP = 40 base slashes, ~29 with Sharp Claws, ~25 with both (ignoring stagger ×2).

- [ ] Target fight length? (proposal: **60–90 s** for a player with ~9 items.) Then I set HP from the measured
  damage per second rather than slash counts.
- [ ] Should her stagger window be the main damage source (rewards parries)?

## 6. Effect items, single copy

Effect items were tuned assuming copies would stack, so some feel weak with one. Flagged so far:

- [ ] **Phantom Step:** attacks now hit through it; still worth a pick without Shadow Dash?
- [ ] **Inner Ki / Scavenger:** heals cost 66 Ki; do they speed it up enough to notice?
- [ ] **Whetstone:** effect damage only: on which builds does it matter?
- [ ] Go through every effect item once: "would I notice this in one room?" If not: raise it, give it a second
  effect, or cut it. (I'll list each with its single-copy number for you to mark.)

## 7. Other stats you should feel

- [ ] **Attack speed** (Quick Paws, Coffee Bean): does it fit one more slash into each punish window (Rat, Mantis)?
- [ ] **Knockback** (Heavy Paws +60%): does it push a Rat off a 3-wide platform? Into thorns?
- [ ] **Parry window** (Keen Eyes +0.06 s): does it make the fastest tell (Mantis counter, Borer lunge) reliable?

## 8. Tooling (cheap, recommended)

- [ ] `Tools/balance_table.py`: reads enemy HP from the builders and prints hits-to-kill at 10 / 12 / 14 / 16 (+ elite,
  staggered). Run it after any change, so Enemies.md never goes stale again.

## 9. Order of work

1. You edit this file.
2. I apply the HP ladder + fix the Hits-to-kill lines + the table script.
3. You run *Build Enemies*, then playtest a few Canopy runs (notes in Enemies.md ▸ Testing notes).
4. Then damage / economy / boss / effect items, one at a time, with a playtest between each.
