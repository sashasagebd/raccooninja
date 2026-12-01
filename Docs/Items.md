# Items: running balance list

One section per item with everything about it. Update an item's section whenever its values change, and add a line
to the change log at the bottom. Design reasoning (rarity rules, effect rules) stays in `GameDesign.md` §6.

**Where the numbers live:** `CreateUpgrades()` in `Assets/_Project/Scripts/Editor/GreyboxSetup.cs` (stat items, card
text, "works with" hints) and each effect's asset in `Assets/_Project/Data/Upgrades/Effects/` (effect items, editable
in the Inspector). Re-run *Raccooninja ▸ Build Upgrade Items* after changing the builder.

**Pogo rule (Nov 28):** you can pogo off an **enemy once** before touching the ground again (Springy Tail: twice).
Pogo orbs, spikes and everything else always bounce. Pogos, mushrooms and orbs refresh air jumps, **not the dash**.

**Baseline:** slash 10 damage · 5 masks · Ki bar 100, +5.5 per hit, +10 per parry; **a full bar heals a mask on its
own** (auto-heal, Dec 2026; no Focus heal) · damage rounds half up (12.5 → 13). "Slash" below means your current slash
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
| Shop | The **firefly shopkeep** (Nov 29): press Up next to it, its 3 items open as cards with prices (Common 15, Uncommon 30, Legendary 55); one you've since picked up isn't offered | The floor's odds |
| Boss (planned) | Choose 1 of 3, Legendary-leaning | — |

**Measured (Dec 2, from the Nov 30 recorded Canopy run):** 9 items + a Legendary by the Nest Mother, about **3 items
per floor**, so ~30 per 12-floor run (the 25–35 target in GameDesign §6 is met).
**Movement abilities are items (Dec 2026 direction):** Cloud Step, Wall Runner's Wraps and future movement items live in
the normal pool; bosses don't award abilities. Picks from that run: Gambler's Dice, Magpie's Eye, Ki Burst, Thick Fur,
Wall Runner's Wraps, Raccoon's Rummage, Bottle Shard, Long Claws, Lantern Moth, then a Legendary (Moon Mirror or Thousand
Claws offered). Tail Whip was offered twice and skipped.

**Active items (Nov 29):** an active item sits in your one **item slot** and is used with **E / B / gamepad left
shoulder**. It recharges by **winning fights** (pips at the bottom left; new ones arrive charged). Picking up a second
active item **swaps**: the old one is dropped where you stand (walk off and back over it to swap again). In the Dev
Sandbox (no rooms) it recharges one pip every 4 s.

Floor odds: Common 75% → 35%, Legendary 1% → 8.5% (floors 1 → 6), Uncommon the rest.

**Status:** ✅ fine so far · 🧪 needs testing · ⚠️ flagged · ❌ cut

**Contents** (65 items)
- Common (24): Sharp Claws, Bottle Shard, Long Claws, Quick Paws, Coffee Bean, Heavy Paws, Trash-Lid Armor,
  Ripe Persimmon, Whetstone, Thick Fur, Fleet Feet, Keen Eyes, Inner Ki, Momentum Sandals, Magpie's Eye, Scout's Map,
  Springy Tail, Heel Drop, Glider Leaf, Arrow Cutter, Scavenger, Wall Cling Claws, Gambler's Dice, Firefly Jar
- Uncommon (29): Shadow Dash, Smoke Trail, Phantom Step, Cloud Step, Shockwave, Mirror Shell, Counter-Slash,
  Exploit Weakness, Thorn Mantle, Wall Slam, Static Whiskers, Ember Claws, Claw Wave, Temple Bell, Sap Claws,
  Raccoon's Rummage, Lantern Moth, Ki Burst, Wall Runner's Wraps, Tail Whip, **Smoke Bomb Pouch (active)**,
  Bouncy Bones, Acorn Stash, Duelist's Ribbon, Firecracker Pelt, Domino Tile, Rubber Band, Trophy Fangs,
  Stampede Horns
- Legendary (12): Thousand Claws, Moon Mirror, Bamboo Spear, Ripple Charm, Nine Tails, Cursed Mask,
  **Grappling Tail (active)**, Meteor Dive, Counter Stance, Spirit Jar, Taiko Drum, Amber Coffin
- Planned, not built: Thunder Acorn (Legendary, Pogo), Trash Panda Pact (Legendary, economy); see the end
- Cut (Nov 28): Lucky Bottle Cap, Ringtail Talisman, Momentum (relied on long pogo chains)
- Cut (Nov 30): Acorn Cap (pogo height), Shadow Riposte (parry → dash)

---

# Common

## Sharp Claws
**Common · General · ✅**
- **Effect:** +35% slash damage
- **Slash damage:** 10 → 14 (with Bottle Shard too: 16)
- **Works with:** Claw Wave, Thousand Claws

## Bottle Shard *(new)*
**Common · General · 🧪**
- **Effect:** +20% slash damage and **+5% move speed** (Nov 30: speed added to try)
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
- **Effect:** +20% move speed (Nov 30: was +15%)
- **Cap:** soft max +50% total move speed

## Arrow Cutter *(new Dec 2; replaced Whirlwind Guard)*
**Common · 🧪**
- **Effect:** your slash **cuts enemy projectiles apart** (bolts, spores, quills, webs, sap globs: the ones marked
  slashable). Without it the slash passes through shots (the parry blocks them instead).
- **Works with:** Long Claws, Bamboo Spear (more reach to catch shots)

## ~~Whirlwind Guard~~ *(cut Dec 2)*
The base parry covers every side again, so it did nothing.

## Grappling Tail *(new)*
**Legendary · Shadow · ACTIVE · 🧪**
- **Effect:** item button: your tail latches onto the nearest **rope, plank or enemy** ahead (up to 8 tiles, in line
  of sight) and **yanks you to it** (refreshes your air jump and dash). Light walking enemies (threat ≤ 3) get **yanked
  to you** instead. Recharges in **1.2 s** (a timer, not fights).
- **Works with:** Wall Cling Claws, Momentum Sandals, Shadow Dash

## Glider Leaf *(new)*
**Common · Pogo · 🧪**
- **Effect:** hold Jump while falling to **glide** (fall at most 2.2/s); side air currents push you **twice as far**.
  A leaf shows over your head while gliding.
- **Works with:** Cloud Step, Grappling Tail, Momentum Sandals, Meteor Dive

## Wall Cling Claws *(new)*
**Common · Shadow · 🧪**
- **Effect:** in the air, hold toward a wall (or Up under a ceiling) to **hang there**, up to **1.5 s per airtime**
  (resets on landing); you can creep along ceilings, and **wall jump** off walls. Grabbing on gives your air jump back.
  Down or letting go drops you.
- **Works with:** Wall Runner's Wraps, Momentum Sandals, Grappling Tail

## Momentum Sandals *(new)*
**Common · Shadow · 🧪**
- **Effect:** **+1 dash in the air** (2 before you land).

## Meteor Dive *(new)*
**Legendary · Pogo · 🧪**
- **Effect:** **Down + Dash** in the air: plunge straight down (invulnerable) and land in a **shockwave**:
  100% slash +10% per tile fallen (max 250%), radius 2 +0.2 per tile (max 5). Lands on floors, planks or enemies.
- **Works with:** Shockwave, Glider Leaf, Cloud Step, Acorn Stash

## Bouncy Bones *(new)*
**Uncommon · Pogo · 🧪**
- **Effect:** enemies you pogo off are **stunned for 0.5 s** (knocked down, no damage bonus).
- **Works with:** Springy Tail, Heel Drop, Exploit Weakness

## Acorn Stash *(new)*
**Uncommon · Pogo · 🧪**
- **Effect:** every pogo drops an **acorn bomb** that bursts on the first enemy or floor: 60% slash, radius 1.6.
- **Works with:** Springy Tail, Shockwave, Whetstone

## Firefly Jar *(new)*
**Common · 🧪**
- **Effect:** a tiny **firefly follows you** and lights the way; loose shinies fly to you from **3 tiles**; the firefly
  shopkeep is family: **20% off**.
- **Works with:** Magpie's Eye, Raccoon's Rummage, Gambler's Dice

## Magpie's Eye *(new)*
**Common · 🧪**
- **Effect:** **+1 shiny** per enemy you kill; **elites** you kill leave a one-item totem (the floor's odds).
- **Works with:** Scavenger, Raccoon's Rummage

## Gambler's Dice *(new)*
**Common · 🧪**
- **Effect:** **once per floor**, reroll an item choice: a **Reroll** button (R / gamepad North) on the cards of shops,
  totems and treasure swaps the whole offer for new items. Passive (not the active slot), so it never replaces your
  active item.

## Scout's Map *(new)*
**Common · 🧪**
- **Effect:** the minimap shows the **whole floor** (unvisited rooms and corridors dimmer), secret rooms included.

## Mirror Shell *(new; replaced Bramble Fan, Nov 29)*
**Uncommon · Riposte · 🧪**
- **Effect:** the parry also catches **enemy projectiles** and **sends them back**: the shot turns around, homes in on
  the nearest enemy (its shooter, usually) faster and without gravity, and hits for **200% slash** (bombs explode on
  enemies instead). You get the parry's Ki, hit-stop and invulnerability; on-parry items fire too.
- **How it works:** the base parry already blocks projectiles (they pop); Mirror Shell sends them back instead.
- **Works with:** Temple Bell, Counter Stance, Rubber Band

## Counter Stance *(new)*
**Legendary · Riposte · 🧪 · shelved**
- **Out of the pool (Dec 2026):** shelved with the auto-heal (a full Ki bar heals, so nothing else should drain it).
  Still built and in the Dev Sandbox; the item's *Shelved* box (set from `GreyboxSetup.ShelvedItems`) keeps it out of runs.
- **Effect:** **hold Parry** to keep the parry open while you have Ki (30 Ki/s). Anything that hits you
  is parried; after a parry it re-opens at once while you hold the button. Let go: the normal whiff recovery.
- **Works with:** Inner Ki, Duelist's Ribbon, Counter-Slash, Mirror Shell
- **Needs Ki:** it only holds while you have Ki, and a run starts at 0 Ki, so with an empty bar holding Parry is a
  normal parry (Nov 30: checked after "it didn't work" in a test; build Ki first, or Dev Sandbox *Infinite Ki*).

## Duelist's Ribbon *(new)*
**Uncommon · Riposte · 🧪**
- **Effect:** **+20% damage** (all your damage) for each parry in a row, up to +100%, until you get hit. A red ribbon on
  your back grows with the streak.
- **Works with:** Keen Eyes, Counter-Slash

## Keen Eyes
**Common · Riposte · ✅**
- **Effect:** +0.08 s parry window
- **Cap:** parry window max 0.36 s
- **Works with:** Counter-Slash, Temple Bell, Moon Mirror

## Inner Ki
**Common · Riposte · 🧪**
- **Effect:** +35% Ki gain (Dec 2026: was +75%, halved with the auto-heal)
- **Works with:** Scavenger (Ki orbs count as Ki gain)
- **Notes:** Ki is the heal now (a full bar heals a mask), so this is a healing item.

---

# Uncommon
*Effect items keep their first-copy values for now; the balance pass will decide which need a boost now that they
can't stack.*

## Shadow Dash
**Uncommon · Shadow · ✅**
- **Effect:** your dash is invulnerable, plus 0.15 s after it ends
- **How it works:** the raccoon turns translucent purple while shadow dashing. It doesn't pass through enemy bodies
  (that's Phantom Step).
- **Works with:** Phantom Step, Smoke Trail

## Smoke Trail
**Uncommon · Shadow · 🧪**
- **Effect:** dashing leaves smoke for 1 s that deals 30% slash every 0.25 s (3 per tick at base slash)
- **How it works:** clouds drop every 0.05 s while dashing. Each enemy is hurt at most once per tick. No knockback,
  doesn't interrupt AI.
- **Works with:** Exploit Weakness, Ripple Charm, Shadow Dash, Whetstone

## Phantom Step
**Uncommon · Shadow · ⚠️ flagged for balance (Nov 29)**
- **Effect:** dash through enemies, hitting each for 100% slash
- **How it works:** collision with enemies in your path is off during the dash; each is hit once. You ignore their
  **contact damage** until 0.15 s after, but their **attacks still hit**, charges included (parryable or not), so the
  dash has to be timed. With **Shadow Dash** (invulnerable dash) it's fully safe: that combo is meant to be strong.
- **Flag:** may feel weak on its own now that enemies attack often (charges, lunges, swoops). Ideas if so: more
  damage, a short invulnerability only while inside an enemy, or a Ki refund per enemy passed.
- **Fix (Nov 29):** it used to ignore every *unparryable* hit from passed enemies (e.g. a Beetle's charge) but not
  parryable ones; now it's contact damage only, as described.
- **Works with:** Shadow Dash, Whetstone

## Cloud Step
**Uncommon · Pogo · ✅**
- **Effect:** double jump
- **Works with:** Shockwave, Springy Tail

## Shockwave
**Uncommon · Pogo · 🧪**
- **Effect:** pogo bounces release a burst: 50% slash, radius 2
- **How it works:** slash pogos only (not mushroom bounce pads). Centered at your feet.
- **Works with:** Cloud Step, Exploit Weakness, Springy Tail, Quick Paws, Ripple Charm, Whetstone

## Springy Tail *(new)*
**Common · Pogo · 🧪**
- **Effect:** pogo off enemies **one more time** before you land (2 instead of 1)
- **How it works:** you can normally pogo off an enemy once per airtime (decided Nov 28); orbs, spikes and other
  things don't count toward it.
- **Works with:** Shockwave, Cloud Step

## Heel Drop *(new)*
**Common · Pogo · 🧪**
- **Effect:** the down-slash that **can't bounce you** (no enemy pogos left this airtime) deals **+50%** damage
  Value is a first guess.
- **How it works:** decided when the swing starts: in the air, enemy pogos left = 0. Enemies only (orbs and spikes
  still bounce you as usual). The hit lands with a bigger hit-stop, shake and an orange ring.
- **Works with:** Tail Whip, Shockwave, Heavy Paws, Sharp Claws

## Counter-Slash
**Uncommon · Riposte · ✅**
- **Effect:** a successful parry strikes the attacker for 100% slash (20 on the staggered attacker)
- **Works with:** Exploit Weakness, Keen Eyes, Temple Bell, Thorn Mantle, Wall Slam, Whetstone,
  Moon Mirror

## Exploit Weakness
**Uncommon · Riposte · ✅**
- **Effect:** staggered enemies take +25% damage (on top of the stagger's ×2)
- **How it works:** applies to all your damage (slashes and effects) against staggered enemies.
- **Works with:** Counter-Slash, Ember Claws, Shockwave, Smoke Trail, Static Whiskers, Temple Bell, Thorn Mantle,
  Wall Slam, Moon Mirror

## Scavenger
**Common · Riposte · 🧪**
- **Effect:** kills have a 30% chance to drop a Ki orb (+8 Ki; Dec 2026: was 15)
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
- **Works with:** Counter-Slash, Exploit Weakness, Keen Eyes, Whetstone, Moon Mirror

## Sap Claws *(new)*
**Uncommon · General · 🧪**
- **Effect:** enemies you slash move at **half speed for 1.5 s** (amber tint)
- **How it works:** walkers on the ground and flyers are slowed; an enemy mid-jump keeps its arc so jumps still land.
  A new hit refreshes it. Attack windups aren't slowed (only movement).
- **Works with:** Bamboo Spear, Claw Wave, Thousand Claws, Long Claws

## Raccoon's Rummage *(new)*
**Uncommon · General (loot) · 🧪**
- **Effect:** winning a fight has a **25% chance** to turn up a **find**: 3 shinies (1–2 each) 65% of the time, otherwise a
  **Ki orb (+10 Ki; Dec 2026: was 20)**. Breaking a **secret wall** always turns one up.
- **Trash pile:** once per floor, the **first fight you win** leaves a trash pile instead. Stand in it and press **Up** to
  dig out a **random Common item you don't own** (touch it to take it). Nothing left? 8 shinies instead.
- **Works with:** Scavenger, Inner Ki
- **Notes:** the first item about what you find, not how you fight.

## Lantern Moth *(new)*
**Uncommon · General (companion) · 🧪**
- **Effect:** a glowing moth follows you and lights the area (a warm 2D point light). Every **2 s** it zaps the nearest
  enemy within **6** for **20% slash** (effect damage).
- **Secret walls** within **9** of you **glow gold**, and the moth flies over to hover above the nearest one.
- **Works with:** Whetstone, Ripple Charm (its zaps can trigger on-hit items), Static Whiskers, Ember Claws
- **Notes:** the pitch's "enemies outline a beat early before spawning" part isn't built yet.

## Ki Burst *(new)*
**Uncommon · Riposte (Ki spender) · 🧪 · shelved**
- **Out of the pool (Dec 2026):** shelved with the auto-heal (a full Ki bar heals, so nothing else should drain it).
  Still built and in the Dev Sandbox; the item's *Shelved* box (set from `GreyboxSetup.ShelvedItems`) keeps it out of runs.
- **Effect:** **in the air at full Ki**, press **Focus**: spend **all your Ki** on a shockwave: **250% slash** in radius
  **3.5**, knockback 18, **stagger 1 s**, and a small hover. Holding Focus on the ground still heals, so Ki is a choice.
- **Tell:** at full Ki, blue sparks drift off you now and then (a burst is ready).
- **Works with:** Inner Ki, Scavenger, Cursed Mask (Ki per kill), Exploit Weakness, Whetstone, Cloud Step
- **Notes:** the pitch said "hold Focus at full Ki"; moved to the air so it never blocks a heal.

## Wall Runner's Wraps *(new)*
**Uncommon · Shadow (movement) · 🧪**
- **Effect:** in the air next to a wall: **hold toward it while falling to slide** (max 3 down), **press Jump to wall
  jump** (kick 9.5 away, 13.5 up; restores your double jump; 0.15 s before you can steer back). **Touching a new wall
  refreshes your dash.** Planks and enemies don't count as walls.
- **Works with:** Shadow Dash, Smoke Trail, Phantom Step, Nine Tails, Cloud Step
- **Notes:** rooms stay beatable without it (the room checker never assumes wall jumps). **Dec 2026:** the base kit now
  has **one wall jump per airtime** (trying it); the Wraps make it **unlimited**, plus the slide and dash refresh.

## Tail Whip *(new)*
**Uncommon · Pogo (attack change) · 🧪**
- **Effect:** your **air down-slash** becomes a **spinning tail whip**: a 3.4 × 2.8 hitbox **centered on you** (hits all
  around). It pogos off what a normal down-slash would (enemies, orbs, spikes); **not off walls and platforms** (removed
  Nov 30).
- **Works with:** Shockwave, Springy Tail, Long Claws (a bigger spin), Cloud Step

## Smoke Bomb Pouch *(new)*
**Uncommon · Shadow · ACTIVE · 🧪**
- **Effect:** **[E]** throw a smoke bomb in an arc ahead of you. It bursts on the first thing it hits (or after 1.6 s)
  into a **smoke cloud (radius 3) for 3 s**. Enemies caught in the burst **lose track of you for the whole 3 s** (they
  go to where they last saw you); anything that walks in is lost while inside and a beat after. Enemies in the smoke
  take **+50% damage** (all your damage).
- **Recharge:** 2 fights won.
- **Works with:** Exploit Weakness, Nine Tails, Phantom Step, Smoke Trail

## Firecracker Pelt *(new, Dec 2)*
**Uncommon · General (on kill) · 🧪**
- **Effect:** enemies you kill have a **35% chance to explode**: **150% slash** to every enemy within **2.5**, big
  knockback (16). An enemy killed by a blast rolls again at **70% of the previous chance** (35% → 24.5% → 17% …), so a
  chain fizzles out.
- **How it works:** effect damage, so Whetstone boosts it and Ripple Charm lets blast hits proc on-hit items. Only real
  enemies explode (not popped shots or amber blocks). An enemy that explodes leaves no Amber Coffin block.
- **Works with:** Domino Tile, Moon Mirror, Whetstone, Ripple Charm, Spirit Jar

## Domino Tile *(new, Dec 2)*
**Uncommon · General (overkill) · 🧪**
- **Effect:** damage left over after a kill **jumps to the nearest enemy within 6** (exactly the leftover amount), and
  keeps jumping while it keeps killing (up to 12 jumps).
- **How it works:** the leftover is after every multiplier (stagger ×2, Cursed Mask, charged spear…), so it isn't
  boosted again. Chain kills count as kills (Firecracker Pelt, Spirit Jar). Only kills of real enemies jump.
- **Works with:** Bamboo Spear, Heel Drop, Cursed Mask, Sharp Claws, Firecracker Pelt, Spirit Jar

## Rubber Band *(new, Dec 2)*
**Uncommon · General (projectiles) · 🧪**
- **Effect:** your waves and shots **bounce off walls up to 2 times**, **+30% damage per bounce**.
- **Covers:** Claw Wave, Thousand Claws' rings, Amber Coffin shards, shots you parry back (Mirror Shell, the Nest
  Mother's orbs; they re-aim at the nearest enemy after a bounce).
- **How it works:** after a bounce a wave can hit every enemy again and flies at least 5 more units.
- **Works with:** Claw Wave, Thousand Claws, Mirror Shell, Amber Coffin

## Trophy Fangs *(new, Dec 2)*
**Uncommon · General (grows over the run) · 🧪**
- **Effect:** each **different enemy type** you kill this run adds a fang: **+4% damage** (all your damage), **+15%**
  for a boss. Kinds killed before you had it don't count.
- **How it works:** about 20 types across the Canopy and Trunk, so a full run reaches roughly +80%. The HUD shows the
  count under the Ki bar; a new fang pops a message.
- **Works with:** Sharp Claws, Whetstone

## Stampede Horns *(new, Dec 2)*
**Uncommon · Shadow (sprint) · 🧪**
- **Effect:** **sprinting into an enemy launches it**: **80% slash**, a **0.6 s stagger**, and you keep running. Each
  enemy once per sprint.
- **How it works:** you get 0.25 s of invulnerability on impact so its body doesn't hurt you. The enemy flies (17
  sideways, 7 up, less for heavy enemies); hitting a wall counts as a **Wall Slam**, and any enemy it flies into takes
  80% and a 0.6 s stagger too.
- **Works with:** Wall Slam, Exploit Weakness, Fleet Feet, Heavy Paws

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

## Nine Tails *(new)*
**Legendary · Shadow · 🧪**
- **Effect:** every **dash leaves a shadow clone** where it started. The clone **copies your next 2 attacks** from where
  it stands (same direction and reach, **70% slash each**, knockback 10), then fades. Up to **3 clones**; each lasts **3 s**.
- **Works with:** Shadow Dash, Smoke Trail, Phantom Step, Quick Paws, Long Claws, Wall Runner's Wraps
- **Notes:** a Legendary for the Shadow build. Clone damage is effect damage (Whetstone, Exploit Weakness apply).

## Cursed Mask *(new)*
**Legendary · General (risk/reward) · 🧪**
- **Effect:** **max masks capped at 2** for the rest of the run (whatever else you own), **slash damage ×2** (multiplies
  everything else), **+5 Ki per kill** (Dec 2026: was 10).
- **Slash damage:** 10 → 20 (with Sharp Claws: 27).
- **Works with:** Sharp Claws, Bottle Shard, Thick Fur, Shadow Dash, Scavenger, Ki Burst; the bath and the Ki heal become
  survival tools
- **Notes:** the first item with a real cost. Mask items still add masks but can't go past 2.

## Spirit Jar *(new, Dec 2)*
**Legendary · General (grows as you kill) · 🧪**
- **Effect:** every kill stores a **wisp** that circles you (**max 8**). Each slash launches one at the nearest enemy
  within 11 (**homing, 60% slash**, flies through walls). A circling wisp **blocks one enemy shot**, then it's gone.
- **How it works:** wisps stay between rooms and floors, so you walk into fights with ammo. No enemy in range: the
  slash keeps its wisp. The HUD shows the count.
- **Works with:** Quick Paws, Coffee Bean, Whetstone, Taiko Drum, Firecracker Pelt, Domino Tile

## Taiko Drum *(new, Dec 2)*
**Legendary · General (combo) · 🧪**
- **Effect:** every slash hit on an enemy without getting hurt is a beat. **Every 5 beats: +10% damage and attack
  speed**, up to **+50% at 25 beats**. At full combo every slash also sends a **shockwave ring** (35% slash, radius 2).
  **Getting hit resets it** (a tearing drum sound).
- **How it works:** a drum on your back fills up; the HUD shows beats. The damage bonus covers all your damage.
- **Works with:** Keen Eyes, Duelist's Ribbon, Shadow Dash, Thick Fur, Quick Paws, Spirit Jar

## Amber Coffin *(new, Dec 2)*
**Legendary · General (a kill becomes a tool) · 🧪**
- **Effect:** enemies you kill set into **amber blocks for 5 s** (bosses don't). **Stand on them** (jump up through them,
  like a plank). **Any slash shatters** a block into **6 shards** (60% slash each); **pogoing** it shatters it too and
  bounces you freely (doesn't use your enemy pogos). The shards fly in a ring that always includes **straight up and
  straight down**, and each one turns toward an enemy within 50° of its line.
- **How it works:** the block is the enemy's size (0.9–2.2 wide). At most 6 at once (the oldest crumbles). It blinks in
  its last second. Enemy shots stop on blocks, and enemies knocked into one get Wall Slammed. Enemies that explode
  (Firecracker Pelt) leave none.
- **Works with:** Springy Tail, Shockwave, Acorn Stash, Cloud Step, Rubber Band (the shards bounce)

---

## Planned items (not built yet)
- **Thunder Acorn** (Legendary · Pogo): after 3 pogos in a row without touching the ground (enemies, orbs, mushrooms),
  your next down-slash calls lightning: 300% slash in a column below you, chaining to nearby enemies. A Pogo Legendary
  that rewards chaining orbs and mushrooms (enemy pogos are limited). Works with Springy Tail, Static Whiskers.
- **Trash Panda Pact** (Legendary · economy): shops stock one extra Legendary, but every purchase costs 1 max mask
  instead of shinies (never below 1); shinies you pick up become Ki instead. Pairs with Cursed Mask for a very risky
  run, or with mask items to afford it.
- **More active items** (now that the slot exists): caltrops, a decoy.
- **Future ideas (brainstorm Nov 29, waiting):** **Berserker Paint** (Legendary: below 2 masks, attacks 50% faster and
  kills heal ½ mask) · **Glass Claws** (Legendary: slash ×2.5, but any hit destroys it) · **Hermit's Shell**
  (Legendary: no dash; a short roll that parries what you roll through) · **Tamer's Whistle** (Legendary, active: the
  next enemy you stagger fights for you this room) · **Hornet Lure** (Uncommon: wasp nests and wasps are on your side).
  Other dash items (longer chains etc.) can come later; Momentum Sandals is just +1 air dash for now.

## Open balance questions
- **Phantom Step** (flagged Nov 29): attacks hit through it now; check it still feels worth taking without Shadow Dash.
- Hits-to-kill pass (tune enemy HP to breakpoints, see Enemies.md): next after the Isaac-style switch is tested.
- Effect items were tuned assuming copies could stack; some may need a stronger single value.
- About 2–3 items per floor (treasure + spoils + sometimes challenge/secret + shop): is that enough with one copy each?
- Ki: heals cost 66 now (Nov 29) and Ki Burst spends a full bar; re-check whether Inner Ki and Scavenger still feel weak.

## Testing notes
*(add notes here as you test: item, what felt off, idea)*

## Change log
- **Dec 2026:** **auto-heal** replaces the Focus heal: Ki bar 100 (was 99), a full bar heals 1 mask (0.4 s after a
  hit). Ki gain halved: hit 11 → 5.5, parry 20 → 10. Ki items halved: Inner Ki +75% → +35%, Scavenger orb 15 → 8,
  Rummage orb 20 → 10, Cursed Mask 10 → 5 per kill. **Ki Burst and Counter Stance shelved** (out of the pool).
- **Dec 2:** notes: measured ~3 items/floor; movement abilities are pool items (new direction).
- **Dec 2 (later):** base kit rework: the parry covers **every side** again and **blocks projectiles** (Mirror Shell
  now means "sends them back"). Slashing shots apart is the new Common **Arrow Cutter**. **Whirlwind Guard cut**.
  Still 65 items (24 / 29 / 12).
- **Dec 2:** 8 new items that make you feel stronger as you go: **Firecracker Pelt**, **Domino Tile**, **Rubber Band**,
  **Trophy Fangs**, **Stampede Horns** (Uncommon); **Spirit Jar**, **Taiko Drum**, **Amber Coffin** (Legendary). 65
  items (24 / 29 / 12). New HUD counters under the Ki bar (Trophy Fangs, Spirit Jar, Taiko Drum).
- **Nov 30 (later):** rarity spread: **8 Uncommons → Common** (Springy Tail, Heel Drop, Glider Leaf, Whirlwind Guard,
  Scavenger, Wall Cling Claws, Gambler's Dice, Firefly Jar). Now 24 Common / 24 Uncommon / 9 Legendary: on floors 1–3 a
  given Common shows up about 2.2× as often as a given Uncommon (was 4.4×), and every build has Commons (Pogo had none).
- **Nov 30:** cut **Acorn Cap** and **Shadow Riposte** (assets, effect and icons deleted; the `PogoHeight` stat stays for
  pogo orbs). **Tail Whip** no longer bounces off walls and platforms. **Fleet Feet** +15% → +20% move speed. **Bottle
  Shard** also gives +5% move speed. 57 items.
- **Nov 29 (later):** Phantom Step ignores only contact damage from enemies you pass (attacks, including charges, hit);
  flagged for balance.
- **Nov 29 (later):** 14 new items: movement (**Grappling Tail** (active, timed recharge), **Glider Leaf**, **Wall Cling
  Claws**, **Momentum Sandals**), pogo (**Meteor Dive**, **Bouncy Bones**, **Acorn Stash**), parry (**Mirror Shell**
  replaces Bramble Fan, **Counter Stance**, **Duelist's Ribbon**), economy/utility (**Firefly Jar**, **Magpie's Eye**,
  **Gambler's Dice**, **Scout's Map**). 59 items. Placeholder icons for all.
- **Nov 29 (later):** parry is directional (covers the way you face). New Uncommons **Whirlwind Guard** (all-around
  parry) and **Bramble Fan** (parry projectiles). 46 items.
- **Nov 29 (later):** new Uncommon **Heel Drop** (+50% damage on the down-slash that can't pogo you). 44 items.
- **Nov 29:** 8 new items: Raccoon's Rummage, Lantern Moth, Ki Burst, Wall Runner's Wraps, Tail Whip, Smoke Bomb Pouch
  (first **active item**: new item button E/B/LB, one slot, recharges on fights won), Nine Tails, Cursed Mask. 43 items.
  Thunder Acorn and Trash Panda Pact kept as planned.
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
