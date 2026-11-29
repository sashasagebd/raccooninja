# Items: running balance list

One section per item with everything about it. Update an item's section whenever its values change, and add a line
to the change log at the bottom. Design reasoning (rarity rules, effect rules) stays in `GameDesign.md` §6.

**Where the numbers live:** `CreateUpgrades()` in `Assets/_Project/Scripts/Editor/GreyboxSetup.cs` (stat items, card
text, "works with" hints) and each effect's asset in `Assets/_Project/Data/Upgrades/Effects/` (effect items, editable
in the Inspector). Re-run *Raccooninja ▸ Build Upgrade Items* after changing the builder.

**Pogo rule (Nov 28):** you can pogo off an **enemy once** before touching the ground again (Springy Tail: twice).
Pogo orbs, spikes and everything else always bounce. Pogos, mushrooms and orbs refresh air jumps, **not the dash**.

**Baseline:** slash 10 damage · 5 masks · damage rounds half up (12.5 → 13). "Slash" below means your current slash
damage. Effect damage never triggers on-hit items (except through Ripple Charm).

## How you get items (Isaac-style, decided Nov 28)
- **One of each item per run.** An item you own is never offered again (totems, cards or shops).
  For now an item leaves the pool **only once taken**: skipped items can show up again. **This will change to "once
  shown" when there are more items** (Isaac's rule: anything that appears is gone for the run).
- **No copies, so no stacking.** Stat items got stronger single values to make up for it.

| Source | What you get | Rarity odds |
|---|---|---|
| Treasure room | **One item** on the totem: take it or leave it | The floor's odds |
| Reward fight ("Spoils", one per floor) | Choose 1 of **2** | The floor's odds |
| Challenge room | Choose 1 of **3** | As if 2 floors deeper |
| Secret room (half the time) | Choose 1 of **2** | As if 2 floors deeper |
| Shop | 3 items for shinies (Common 15, Uncommon 30, Legendary 55); one you've since picked up can't be bought | The floor's odds |
| Boss (planned) | Choose 1 of 3, Legendary-leaning | — |

Floor odds: Common 75% → 35%, Legendary 1% → 8.5% (floors 1 → 6), Uncommon the rest.

**Status:** ✅ fine so far · 🧪 needs testing · ⚠️ flagged · ❌ cut

**Contents** (35 items)
- Common (14): Sharp Claws, Bottle Shard, Long Claws, Quick Paws, Coffee Bean, Heavy Paws, Trash-Lid Armor, Ripe Persimmon,
  Whetstone, Thick Fur, Fleet Feet, Acorn Cap, Keen Eyes, Inner Ki
- Uncommon (17): Shadow Dash, Smoke Trail, Phantom Step, Cloud Step, Shockwave, Springy Tail, Counter-Slash,
  Exploit Weakness, Scavenger, Thorn Mantle, Wall Slam, Shadow Riposte, Static Whiskers, Ember Claws, Claw Wave,
  Temple Bell, Sap Claws
- Legendary (4): Thousand Claws, Moon Mirror, Bamboo Spear, Ripple Charm
- Cut (Nov 28): Lucky Bottle Cap, Ringtail Talisman, Momentum (relied on long pogo chains)

---

# Common

## Sharp Claws
**Common · General · ✅**
- **Effect:** +35% slash damage
- **Slash damage:** 10 → 14 (with Bottle Shard too: 16)
- **Works with:** Claw Wave, Thousand Claws

## Bottle Shard *(new)*
**Common · General · 🧪**
- **Effect:** +20% slash damage
- **Slash damage:** 10 → 12 (with Sharp Claws too: 16)
- **Works with:** Claw Wave
- **Notes:** a second damage item, so damage can still grow over a run without copies.

## Long Claws *(new)*
**Common · General · 🧪**
- **Effect:** +25% attack reach, in every direction (side, up and down; the hitbox grows away from you)
- **Works with:** Bamboo Spear (an even longer thrust), Sap Claws

## Quick Paws
**Common · General · ✅**
- **Effect:** +25% attack speed
- **Cap:** attack cooldown can't go below about 0.2 s
- **Works with:** Claw Wave, Shockwave, Thousand Claws

## Coffee Bean *(new)*
**Common · General · 🧪**
- **Effect:** +15% attack speed and +8% move speed
- **Works with:** Thousand Claws

## Heavy Paws
**Common · General · ✅**
- **Effect:** +60% knockback
- **Works with:** Wall Slam (more knockback = more wall hits)

## Trash-Lid Armor
**Common · General · ✅**
- **Effect:** +1 max mask

## Ripe Persimmon *(new)*
**Common · General · 🧪**
- **Effect:** +1 max mask and +0.2 s invulnerability after being hit

## Whetstone
**Common · General · 🧪**
- **Effect:** +25% damage for all item effects
- **Works with:** every damaging effect: Claw Wave, Counter-Slash, Ember Claws, Phantom Step, Shockwave, Smoke Trail,
  Static Whiskers, Temple Bell, Thorn Mantle, Thousand Claws, Moon Mirror

## Thick Fur
**Common · General · 🧪**
- **Effect:** +0.5 s invulnerability after being hit
- **Works with:** Thorn Mantle

## Fleet Feet
**Common · Shadow · ✅**
- **Effect:** +15% move speed
- **Cap:** soft max +50% total move speed

## Acorn Cap
**Common · Pogo · 🧪**
- **Effect:** pogo bounces 20% higher
- **How it works:** bounce speed scales by √(1 + bonus)
- **Works with:** Cloud Step, Shockwave, Springy Tail

## Keen Eyes
**Common · Riposte · ✅**
- **Effect:** +0.08 s parry window
- **Cap:** parry window max 0.36 s
- **Works with:** Counter-Slash, Shadow Riposte, Temple Bell, Moon Mirror

## Inner Ki
**Common · Riposte · 🧪**
- **Effect:** +75% Ki gain
- **Works with:** Scavenger (Ki orbs count as Ki gain)
- **Notes:** Ki has few payoffs yet, so this may feel weak.

---

# Uncommon
*Effect items keep their first-copy values for now; the balance pass will decide which need a boost now that they
can't stack.*

## Shadow Dash
**Uncommon · Shadow · ✅**
- **Effect:** your dash is invulnerable, plus 0.15 s after it ends
- **How it works:** the raccoon turns translucent purple while shadow dashing. It doesn't pass through enemy bodies
  (that's Phantom Step).
- **Works with:** Phantom Step, Shadow Riposte, Smoke Trail

## Smoke Trail
**Uncommon · Shadow · 🧪**
- **Effect:** dashing leaves smoke for 1 s that deals 30% slash every 0.25 s (3 per tick at base slash)
- **How it works:** clouds drop every 0.05 s while dashing. Each enemy is hurt at most once per tick. No knockback,
  doesn't interrupt AI.
- **Works with:** Exploit Weakness, Ripple Charm, Shadow Dash, Shadow Riposte, Whetstone

## Phantom Step
**Uncommon · Shadow · 🧪**
- **Effect:** dash through enemies, hitting each for 100% slash
- **How it works:** collision with enemies in your path is off during the dash; each is hit once. You ignore their
  **contact damage** until 0.15 s after, but their **attacks still hit**.
- **Works with:** Shadow Dash, Shadow Riposte, Whetstone

## Cloud Step
**Uncommon · Pogo · ✅**
- **Effect:** double jump
- **Works with:** Acorn Cap, Shockwave, Springy Tail

## Shockwave
**Uncommon · Pogo · 🧪**
- **Effect:** pogo bounces release a burst: 50% slash, radius 2
- **How it works:** slash pogos only (not mushroom bounce pads). Centered at your feet.
- **Works with:** Acorn Cap, Cloud Step, Exploit Weakness, Springy Tail, Quick Paws, Ripple Charm, Whetstone

## Springy Tail *(new)*
**Uncommon · Pogo · 🧪**
- **Effect:** pogo off enemies **one more time** before you land (2 instead of 1)
- **How it works:** you can normally pogo off an enemy once per airtime (decided Nov 28); orbs, spikes and other
  things don't count toward it.
- **Works with:** Shockwave, Cloud Step, Acorn Cap

## Counter-Slash
**Uncommon · Riposte · ✅**
- **Effect:** a successful parry strikes the attacker for 100% slash (20 on the staggered attacker)
- **Works with:** Exploit Weakness, Keen Eyes, Shadow Riposte, Temple Bell, Thorn Mantle, Wall Slam, Whetstone,
  Moon Mirror

## Exploit Weakness
**Uncommon · Riposte · ✅**
- **Effect:** staggered enemies take +25% damage (on top of the stagger's ×2)
- **How it works:** applies to all your damage (slashes and effects) against staggered enemies.
- **Works with:** Counter-Slash, Ember Claws, Shockwave, Smoke Trail, Static Whiskers, Temple Bell, Thorn Mantle,
  Wall Slam, Moon Mirror

## Scavenger
**Uncommon · Riposte · 🧪**
- **Effect:** kills have a 30% chance to drop a Ki orb (+15 Ki)
- **Works with:** Inner Ki

## Thorn Mantle
**Uncommon · Riposte · 🧪**
- **Effect:** when you take damage, thorns burst for 150% slash (radius 2.5) and stagger enemies hit for 0.4 s
- **Works with:** Counter-Slash, Exploit Weakness, Thick Fur, Whetstone

## Wall Slam
**Uncommon · Bridge (Riposte) · ✅**
- **Effect:** enemies you knock into walls are staggered for 0.6 s
- **How it works:** the enemy has to hit the wall fast enough (once per knockback).
- **Works with:** Counter-Slash, Exploit Weakness, Heavy Paws

## Shadow Riposte
**Uncommon · Bridge (Shadow + Riposte) · 🧪**
- **Effect:** parrying refreshes your dash, and your next dash within 1 s is 50% longer
- **Works with:** Counter-Slash, Keen Eyes, Phantom Step, Shadow Dash, Smoke Trail, Temple Bell

## Static Whiskers
**Uncommon · General · 🧪**
- **Effect:** 20% chance on slash hit: lightning chains to 2 nearby enemies (within 4 units) for 40% slash
- **Works with:** Exploit Weakness, Ripple Charm, Whetstone, Thousand Claws

## Ember Claws
**Uncommon · General · 🧪**
- **Effect:** 15% chance on slash hit to ignite: 4 burn ticks of 15% slash over 2 s
- **How it works:** re-igniting refreshes the burn.
- **Works with:** Exploit Weakness, Ripple Charm, Whetstone, Thousand Claws

## Claw Wave
**Uncommon · General · 🧪**
- **Effect:** every slash flings a crescent wave (6 units, passes through enemies, stops at walls) for 20% slash
- **How it works:** fires on every slash, hit or miss.
- **Works with:** Quick Paws, Ripple Charm, Sharp Claws, Bottle Shard, Whetstone

## Temple Bell
**Uncommon · Riposte · 🧪**
- **Effect:** a successful parry rings a bell: 120% slash to every enemy within 3 units (the parried attacker takes ×2)
- **Works with:** Counter-Slash, Exploit Weakness, Keen Eyes, Shadow Riposte, Whetstone, Moon Mirror

## Sap Claws *(new)*
**Uncommon · General · 🧪**
- **Effect:** enemies you slash move at **half speed for 1.5 s** (amber tint)
- **How it works:** walkers on the ground and flyers are slowed; an enemy mid-jump keeps its arc so jumps still land.
  A new hit refreshes it. Attack windups aren't slowed (only movement).
- **Works with:** Bamboo Spear, Claw Wave, Thousand Claws, Long Claws

---

# Legendary
*Build-defining items (decided Nov 28: Lucky Bottle Cap and Ringtail Talisman were cut and replaced by Thousand Claws
and Moon Mirror).*

## Thousand Claws *(new)*
**Legendary · General (slash builds) · 🧪**
- **Effect:** every 4th slash hit bursts into a ring of 8 claw waves flying out from you, 40% slash each
- **How it works:** counts slash hits (not effect hits, so it can't feed itself). Waves pass through enemies and stop
  at walls. Effect damage, so Whetstone boosts it and Ripple Charm lets it trigger on-hit items.
- **Works with:** Quick Paws, Coffee Bean, Sharp Claws, Whetstone, Ripple Charm, Static Whiskers, Ember Claws

## Bamboo Spear *(new)*
**Legendary · General (changes your attack) · 🧪**
- **Effect:** **side attacks become a spear thrust**: a long, thin hitbox (3.8 × 0.7 instead of 2.2 × 1.3) that
  doesn't push you back when it lands.
- **Charge:** hold attack to charge (0.6 s for full; a glint builds at the spear tip, flashes when full), let go to
  thrust. A tap is a quick jab at 100%; full charge does **250% damage**, 1.8× knockback and **lunges you forward**.
- **How it works:** up and down attacks are unchanged (so the pogo still works). Parrying, focusing or grabbing a rope
  cancels a charge.
- **Works with:** Long Claws, Sap Claws, Sharp Claws, Bottle Shard, Exploit Weakness, Heavy Paws
- **Notes:** Legendary because it changes how you fight; use the Dev Sandbox item list to try it.

## Moon Mirror *(new)*
**Legendary · Riposte · 🧪**
- **Effect:** a successful parry hits **every enemy on screen** for 150% slash and staggers them 0.8 s
- **How it works:** the stagger lands first, so the hit gets the stagger's ×2 (30 at base slash). Turns every parry
  into a room-wide opening.
- **Works with:** Keen Eyes, Exploit Weakness, Counter-Slash, Temple Bell, Whetstone

## Ripple Charm
**Legendary · General · 🧪**
- **Effect:** item effect damage can trigger on-hit items at a 0.5 proc coefficient (half chance)
- **How it works:** a ripple-triggered hit can't ripple again (depth limit), so chains stay finite.
- **Works with:** Claw Wave, Ember Claws, Shockwave, Smoke Trail, Static Whiskers, Thousand Claws
- **Notes:** was +0.25 coefficient per extra copy; with one copy it stays at 0.5.

---

## Open balance questions
- Hits-to-kill pass (tune enemy HP to breakpoints, see Enemies.md): next after the Isaac-style switch is tested.
- Effect items were tuned assuming copies could stack; some may need a stronger single value.
- About 2–3 items per floor (treasure + spoils + sometimes challenge/secret + shop): is that enough with one copy each?
- Ki has few payoffs yet, so Inner Ki and Scavenger may feel weak.

## Testing notes
*(add notes here as you test: item, what felt off, idea)*

## Change log
- **Nov 28:** list created from the current build (29 items). Reorganized into one section per item.
- **Nov 28:** **Isaac-style items:** one of each per run (leaves the pool once taken, for now), no stacking; treasure
  rooms hold one item, challenge/secret/spoils offer a choice with better odds for challenge and secret. Stat items
  strengthened (Sharp Claws 25→35%, Quick Paws 20→25%, Heavy Paws 50→60%, Whetstone 15→25%, Thick Fur 0.3→0.5 s,
  Fleet Feet 12→15%, Acorn Cap 12→20%, Keen Eyes 0.06→0.08 s, Inner Ki 50→75%). New: Bottle Shard, Coffee Bean,
  Ripe Persimmon, Thousand Claws, Moon Mirror. Cut: Lucky Bottle Cap, Ringtail Talisman.
- **Nov 28:** enemy pogos limited to one per airtime; new **Springy Tail** (Uncommon: +1 enemy pogo); **Momentum cut**
  (it relied on long pogo chains). Pogos, mushroom pads and orbs no longer refresh the dash.
- **Nov 28:** new **Long Claws** (Common, +25% reach), **Sap Claws** (Uncommon, slashed enemies at half speed 1.5 s),
  **Bamboo Spear** (Legendary, side attacks become a charge-up thrust). 35 items.
