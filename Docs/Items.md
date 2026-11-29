# Items: running balance list

One section per item with everything about it. Update an item's section whenever its values change, and add a line
to the change log at the bottom. Design reasoning (rarity rules, effect rules) stays in `GameDesign.md` §6.

**Where the numbers live:** `CreateUpgrades()` in `Assets/_Project/Scripts/Editor/GreyboxSetup.cs` (stat items, card
text, "works with" hints) and each effect's asset in `Assets/_Project/Data/Upgrades/Effects/` (effect items, editable
in the Inspector). Re-run *Raccooninja ▸ Build Upgrade Items* after changing the builder.

**Baseline:** slash 10 damage · 5 masks · damage rounds half up (12.5 → 13). "Slash" below means your current slash
damage. Effect damage never triggers on-hit items (except through Ripple Charm).

**Status:** ✅ fine so far · 🧪 needs testing · ⚠️ flagged for rework · ❌ cut

**Contents** (29 items)
- Common (10): Sharp Claws, Quick Paws, Heavy Paws, Trash-Lid Armor, Whetstone, Thick Fur, Fleet Feet, Acorn Cap,
  Keen Eyes, Inner Ki
- Uncommon (16): Shadow Dash, Smoke Trail, Phantom Step, Cloud Step, Shockwave, Momentum, Counter-Slash,
  Exploit Weakness, Scavenger, Thorn Mantle, Wall Slam, Shadow Riposte, Static Whiskers, Ember Claws, Claw Wave,
  Temple Bell
- Legendary (3): Lucky Bottle Cap, Ringtail Talisman, Ripple Charm

---

# Common

## Sharp Claws
**Common · General · ✅**
- **First copy:** +25% slash damage
- **Each extra copy:** +25%
- **Slash damage by copies:** 0 → 10 · 1 → 13 · 2 → 15 · 3 → 18 · 4 → 20 · 5 → 23
- **Works with:** Claw Wave
- **Notes:** the main hits-to-kill lever (see the hits-to-kill line in each enemy's section of Enemies.md).

## Quick Paws
**Common · General · ✅**
- **First copy:** +20% attack speed
- **Each extra copy:** +20%
- **Cap:** attack cooldown can't go below about 0.2 s
- **Works with:** Claw Wave, Momentum, Shockwave

## Heavy Paws
**Common · General · ✅**
- **First copy:** +50% knockback
- **Each extra copy:** +25%
- **Works with:** Wall Slam (more knockback = more wall hits)

## Trash-Lid Armor
**Common · General · ✅**
- **First copy:** +1 max mask
- **Each extra copy:** +1

## Whetstone
**Common · General · 🧪**
- **First copy:** +15% damage for all item effects
- **Each extra copy:** +15%
- **Works with:** every damaging effect: Claw Wave, Counter-Slash, Ember Claws, Phantom Step, Shockwave, Smoke Trail,
  Static Whiskers, Temple Bell, Thorn Mantle

## Thick Fur
**Common · General · 🧪**
- **First copy:** +0.3 s invulnerability after being hit
- **Each extra copy:** +0.3 s
- **Works with:** Thorn Mantle

## Fleet Feet
**Common · Shadow · ✅**
- **First copy:** +12% move speed
- **Each extra copy:** +12%
- **Cap:** soft max +50% total move speed

## Acorn Cap
**Common · Pogo · 🧪**
- **First copy:** pogo bounces 12% higher
- **Each extra copy:** +12%
- **How it works:** bounce speed scales by √(1 + bonus)
- **Works with:** Cloud Step, Momentum, Shockwave (more airtime = longer chains)

## Keen Eyes
**Common · Riposte · ✅**
- **First copy:** +0.06 s parry window
- **Each extra copy:** +0.03 s
- **Cap:** parry window max 0.36 s
- **Works with:** Counter-Slash, Shadow Riposte, Temple Bell

## Inner Ki
**Common · Riposte · 🧪**
- **First copy:** +50% Ki gain
- **Each extra copy:** +50%
- **Works with:** Scavenger (Ki orbs count as Ki gain)
- **Notes:** Ki has few payoffs yet, so this may feel weak.

---

# Uncommon

## Shadow Dash
**Uncommon · Shadow · ✅**
- **First copy:** your dash is invulnerable, plus 0.15 s after it ends
- **Each extra copy:** +20% dash distance (same speed, longer dash)
- **How it works:** the raccoon turns translucent purple while shadow dashing. It doesn't pass through enemy bodies
  (that's Phantom Step).
- **Works with:** Phantom Step, Shadow Riposte, Smoke Trail
- **Notes:** the 0.15 s grace was added because the dash is only 0.16 s and attacks outlast it.

## Smoke Trail
**Uncommon · Shadow · 🧪**
- **First copy:** dashing leaves smoke for 1 s that deals 30% slash every 0.25 s
- **Each extra copy:** +15% per tick
- **At 1 / 2 / 3 copies (base slash):** 3 / 5 / 6 per tick
- **How it works:** clouds drop every 0.05 s while dashing. Each enemy is hurt at most once per tick, however many
  clouds overlap it. No knockback, doesn't interrupt AI.
- **Works with:** Exploit Weakness, Ringtail Talisman, Ripple Charm, Shadow Dash, Shadow Riposte, Whetstone

## Phantom Step
**Uncommon · Shadow · 🧪**
- **First copy:** dash through enemies, hitting each for 100% slash
- **Each extra copy:** +50%
- **At 1 / 2 / 3 copies (base slash):** 10 / 15 / 20
- **How it works:** collision with enemies in your path is off during the dash. Each enemy is hit once per dash. You
  ignore their **contact damage** until 0.15 s after, but their **attacks still hit**.
- **Works with:** Shadow Dash, Shadow Riposte, Whetstone

## Cloud Step
**Uncommon · Pogo · ✅**
- **First copy:** double jump
- **Each extra copy:** +15% air-jump height
- **Works with:** Acorn Cap, Momentum, Shockwave
- **Notes:** extra copies don't add jumps, because more jumps would skip platforming and ability gates.

## Shockwave
**Uncommon · Pogo · 🧪**
- **First copy:** pogo bounces release a burst: 50% slash, radius 2
- **Each extra copy:** +25% damage, +0.5 radius
- **At 1 / 2 / 3 copies (base slash):** 5 dmg, radius 2 · 8, 2.5 · 10, 3
- **How it works:** slash pogos only (not mushroom bounce pads). Centered at your feet.
- **Works with:** Acorn Cap, Cloud Step, Exploit Weakness, Momentum, Quick Paws, Ringtail Talisman, Ripple Charm,
  Whetstone

## Momentum
**Uncommon · Pogo · 🧪**
- **First copy:** each pogo in a chain makes down-slashes +5% stronger (chain caps at 10 pogos)
- **Each extra copy:** +3% per pogo
- **At a full 10-pogo chain:** down-slash 15 (1 copy) · 18 (2) · 21 (3)
- **How it works:** down-slashes only. The chain resets when you land (including on an immobilized enemy).
- **Works with:** Acorn Cap, Cloud Step, Quick Paws, Shockwave

## Counter-Slash
**Uncommon · Riposte · ✅**
- **First copy:** a successful parry strikes the attacker for 100% slash
- **Each extra copy:** +50%
- **At 1 / 2 / 3 copies (base slash):** 10 / 15 / 20, doubled on the staggered attacker (20 / 30 / 40)
- **How it works:** lands after the parry's stagger, so it always gets the ×2.
- **Works with:** Exploit Weakness, Keen Eyes, Ringtail Talisman, Shadow Riposte, Temple Bell, Thorn Mantle,
  Wall Slam, Whetstone

## Exploit Weakness
**Uncommon · Riposte · ✅**
- **First copy:** staggered enemies take +25% damage (on top of the stagger's ×2)
- **Each extra copy:** +15%
- **At 1 / 2 / 3 copies:** +25% / +40% / +55%
- **How it works:** applies to all your damage (slashes and effects) against staggered enemies.
- **Works with:** Counter-Slash, Ember Claws, Shockwave, Smoke Trail, Static Whiskers, Temple Bell, Thorn Mantle,
  Wall Slam
- **Notes:** a conditional multiplier (like Risk of Rain's Crowbar), so Uncommon, not Legendary.

## Scavenger
**Uncommon · Riposte · 🧪**
- **First copy:** kills have a 30% chance to drop a Ki orb (+15 Ki)
- **Each extra copy:** +10% chance
- **How it works:** the orb pops up, then homes in on you. Chance-based (Lucky Bottle Cap applies).
- **Works with:** Inner Ki, Lucky Bottle Cap

## Thorn Mantle
**Uncommon · Riposte · 🧪**
- **First copy:** when you take damage, thorns burst for 150% slash (radius 2.5) and stagger enemies hit for 0.4 s
- **Each extra copy:** +50% damage, +0.2 s stagger
- **Works with:** Counter-Slash, Exploit Weakness, Thick Fur, Whetstone

## Wall Slam
**Uncommon · Bridge (Riposte) · ✅**
- **First copy:** enemies you knock into walls are staggered for 0.6 s
- **Each extra copy:** +0.2 s
- **How it works:** the enemy has to hit the wall fast enough (once per knockback).
- **Works with:** Counter-Slash, Exploit Weakness, Heavy Paws, Ringtail Talisman

## Shadow Riposte
**Uncommon · Bridge (Shadow + Riposte) · 🧪**
- **First copy:** parrying refreshes your dash, and your next dash within 1 s is 50% longer
- **Each extra copy:** +25% longer
- **Works with:** Counter-Slash, Keen Eyes, Phantom Step, Shadow Dash, Smoke Trail, Temple Bell

## Static Whiskers
**Uncommon · General · 🧪**
- **First copy:** 20% chance on slash hit: lightning chains to 2 nearby enemies (within 4 units) for 40% slash
- **Each extra copy:** +1 target
- **How it works:** chance-based (Lucky Bottle Cap applies).
- **Works with:** Exploit Weakness, Lucky Bottle Cap, Ringtail Talisman, Ripple Charm, Whetstone

## Ember Claws
**Uncommon · General · 🧪**
- **First copy:** 15% chance on slash hit to ignite: 4 burn ticks of 15% slash over 2 s
- **Each extra copy:** +2 ticks
- **How it works:** re-igniting refreshes the burn. Chance-based (Lucky Bottle Cap applies).
- **Works with:** Exploit Weakness, Lucky Bottle Cap, Ringtail Talisman, Ripple Charm, Whetstone

## Claw Wave
**Uncommon · General · 🧪**
- **First copy:** every slash flings a crescent wave (6 units, passes through enemies, stops at walls) for 20% slash
- **Each extra copy:** +10%
- **At 1 / 2 / 3 copies (base slash):** 2 / 3 / 4
- **How it works:** fires on every slash, hit or miss.
- **Works with:** Quick Paws, Ripple Charm, Sharp Claws, Whetstone

## Temple Bell
**Uncommon · Riposte · 🧪**
- **First copy:** a successful parry rings a bell: 120% slash to every enemy within 3 units
- **Each extra copy:** +40% damage, +0.5 radius
- **At 1 / 2 / 3 copies (base slash):** 12 / 16 / 20 (the parried attacker is staggered, so it takes ×2)
- **Works with:** Counter-Slash, Exploit Weakness, Keen Eyes, Shadow Riposte, Whetstone

---

# Legendary

## Lucky Bottle Cap
**Legendary · General · ⚠️ flagged (may be cut)**
- **First copy:** every chance-based item rolls one extra time and keeps the best
- **Each extra copy:** +1 roll
- **Works with:** Ember Claws, Scavenger, Static Whiskers
- **Notes:** only matters with the 3 chance items. Don't build new things that depend on it.

## Ringtail Talisman
**Legendary · General · ⚠️ flagged (may be cut)**
- **First copy:** +1 stack to every other effect item you own
- **Each extra copy:** +1
- **How it works:** stat items aren't affected. It also boosts the other Legendaries.
- **Works with:** Counter-Slash, Ember Claws, Shockwave, Smoke Trail, Static Whiskers, Wall Slam
- **Notes:** a blunt "+1 to everything". Don't build new things that depend on it.

## Ripple Charm
**Legendary · General · 🧪**
- **First copy:** item effect damage can trigger on-hit items at a 0.5 proc coefficient (half chance)
- **Each extra copy:** +0.25 (max 1.0)
- **How it works:** a ripple-triggered hit can't ripple again (depth limit), so chains stay finite.
- **Works with:** Claw Wave, Ember Claws, Shockwave, Smoke Trail, Static Whiskers

---

## Open balance questions
- Hits-to-kill pass (tune enemy HP to breakpoints, see Enemies.md): **waiting for go-ahead.**
- Lucky Bottle Cap and Ringtail Talisman: rework or remove?
- Ki has few payoffs, so Inner Ki and Scavenger may feel weak.

## Testing notes
*(add notes here as you test: item, what felt off, idea)*

## Change log
- **Nov 28:** list created from the current build (29 items: 10 Common, 16 Uncommon, 3 Legendary). Reorganized into
  one section per item.
