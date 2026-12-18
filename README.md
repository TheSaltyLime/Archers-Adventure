# Archers Adventure

A single-player Windows action game built with .NET 10 and WPF. Choose a medieval
archer, swordsman, or wizard who explores huge, procedurally generated maps and ventures into dark caves
to find a princess, and escorts her home past bats, monsters and bosses.

[**Download the latest release**](https://github.com/TheSaltyLime/Archers-Adventure/releases/latest).
Download the Windows x64 zip, extract it, and run `ArchersAdventure.exe`.
The download includes the .NET runtime; no separate installation is needed.
See the [changelog](CHANGELOG.md) for recent updates.

## Features

- **Character selection** for a fresh level-1 game, with distinct animated characters, weapons, sounds, and class-specific power-ups. Your choice carries into every later level, cave, castle, shop, and checkpoint.
- **Endless levels** on fresh 16,000-unit maps with trees, rocks, walls that grow into mazes, landmarks and hazards
- **Seasonal trees**: evergreen pines, spreading oaks, colorful maples, and white-barked birches.
  Levels cycle through spring, summer, autumn, and winter; leaves flutter down from
  broadleaf trees, with heavier leaf fall and ground litter in autumn. Winter brings
  bare branches and snow on evergreens. Tree species and seasons stay consistent on reload.
- **Caves** (six per map) with unique entrances, underground maps with crystals and enemies - the princess is always in one of them
- **Enemies**: bats (normal, armored, scout, elite) plus slimes, spiders, wraiths and golems that unlock as you level up, each with its own attack
- **Bosses** every 5th level, in the form of any unlocked monster, with special attacks
- **Castle** on every overworld (gold square on the minimap): explore three connected rooms and defeat four armored guards to unlock the boss room. Its powerful boss fires aimed volleys and a charged radial blast. Earn bonus gold once; guard and boss damage survive leaving and checkpoint reloads.
- **Princess escort**: touch the princess to have her follow your route around obstacles. Bring both characters into the blue home zone to win.
- **Detailed characters and scenery**, with shaded archer clothing, armor, stonework, and a natural overworld without field grid lines
- **Power-ups**: speed, rapid fire, shields, frost arrows and 16-arrow bursts
- **Shop** hut every 5th level (on the surface or inside a cave) with a shopkeeper selling unlimited upgrades for gold
- **Minimap**, breadcrumb trail, guide arrows to the princess, home and shop
- **Saving** of progress and the current field, three difficulties, and sound effects

## Controls

| Input | Action |
| --- | --- |
| W / A / S / D | Move |
| Left mouse button | Attack toward the cursor |
| Space | Attack the way you are facing |
| E | Interact with encounters, terrain, or the shopkeeper |
| Q | Use purchased class skill |
| Shift | Archer dodge roll, swordsman forward block, or collision-safe wizard blink |
| I | Open / close equipment and inventory (pauses play) |
| Esc | Open / close the pause menu; closes equipment first if open |
| Tab | Toggle the large map |
| B | Toggle breadcrumbs |
| M | Toggle sound |

The pause menu offers **Continue** (or press Esc again) and **Restart at level 1**.
Restart generates a fresh level-1 field with your current character, gold, upgrades,
and equipment, keeping unlocked progression. Continuing from a paused shop returns
to the shopkeeper without resuming combat.

Defenses have short cooldowns shown on the HUD. Archer rolls grant brief protection
and faster movement; swordsmen block hits from their facing half-plane for 0.9 seconds;
wizards blink along their last movement direction without crossing terrain.
Optional encounter sites offer a 20-second watchpost defense, prisoner escort
to home, 15-second cursed shrine challenge, or 4-second treasure excavation. Each
site has distinct detailed artwork, and rescued prisoners appear outside their cages.
Approach a site to see its instructions, then press the interact key (E by default) to begin.
For timed encounters, stay inside the marked 900-unit radius; leaving resets the
timer and returning starts it again. Once started, the bottom-right panel shows progress
and warnings even when the site is offscreen. Being caught cancels unfinished encounters.
Completed encounters award gold once and are saved.
Shrines slow movement and seal defenses during the challenge, then drop epic armor.
Bosses enter new phases near two-thirds and one-third health, with wider volleys,
faster specials, and escape lanes in radial attacks. Ground markers and an audible
warning announce specials; targeted attacks lock their destination when charging begins.

Inventory can be sorted by slot, quality, level, or sale value. Selecting owned or
shop armor compares it with the currently worn piece and previews the resulting
clamped armor multipliers. Mark favorites to protect them from individual and bulk
sales; **Sell all unworn, unfavorited** never sells equipped or protected items.

After buying Q at a shop, choose one of two mutually exclusive 350-gold branches:
archer **Sniper volley** (longer, narrower, stronger) or **Frost fan** (wider, weaker,
long stun); swordsman **Fault line** (long forward fissure) or **Glacial ring**
(wider, weaker, long stun); wizard **Burning ground** (3-second lingering damage)
or **Chain detonation** (up to 8 nearby defeated enemies explode). Branch purchases
save before applying and reset with session upgrades or class changes; half their
cost is included in class-switch refunds.

Press **F3** for rolling CPU update/draw-submission p95, frame interval p95/max,
and per-frame update/draw allocation diagnostics. These exclude GPU/compositor time.
Run `dotnet run --project Tests\WorldChecks\WorldChecks.csproj -c Release -- --stress-checks`
for a deterministic crowded-combat diagnostic; timing output is not an FPS guarantee.

Simulation runs at 60 fixed steps per second independently of rendering, with at
most eight catch-up steps per rendered frame. Excess stall time is discarded rather
than creating an unbounded backlog, and F3 reports that time. Projectile collisions
use a rebuilt enemy spatial grid on large encounters; every enemy still updates,
including actors outside the viewport.

Open **Esc > Settings and controls** to choose Low/Medium/High decorative effects,
reduced motion, an 85%-135% menu scale, and custom gameplay keys. Low quality removes
decorative leaves, trails, and skill particles, never attacks or warnings. Reduced
motion also freezes ambient animation. Menu scale does not resize the world.
Click an action then press a letter, arrow, Space, Tab, Enter, or Shift; duplicate
bindings are rejected. Esc and F3 remain reserved. Changes apply only after a
successful save; Back discards unapplied changes, and Restore defaults is available.

## Biomes

New surface fields cycle through five biomes in three-level bands: forest (1-3),
swamp (4-6), snow (7-9), ruins (10-12), and volcanic (13-15), then repeat.
Seasonal trees remain, and each biome changes the ground palette, terrain details,
and part of the enemy mix without unlocking monsters ahead of their normal levels.

- **Forest:** ranger camps grant a shield charge, then recover for 20 seconds.
- **Swamp:** bogs slow players and enemies. Interact to raise a safe crossing for 20 seconds.
- **Snow:** ice patches add momentum and gradual turning; movement drifts briefly after release.
- **Ruins:** activate runes for +25% attack damage for 10 seconds, alerting nearby enemies.
- **Volcanic:** vents show an orange warning before a red eruption. Interact to seal them for 20 seconds.

Use your interact key (default E) near terrain features. Terrain positions, cooldowns,
and volcanic timing persist in checkpoints. Previously saved fields keep their layout;
new encounters and terrain are generated on new fields. Optional objectives appear
as cyan dots on the minimap.

## Characters

Choose a character before starting a fresh game at level 1. Resuming any checkpoint,
including level 1, keeps the saved character; Continue never opens character selection.
To choose a different character, use **Start at level 1** from the checkpoint screen
or **Change class** at a shop.
Older saves without a character choice retain the archer.

| Character | Weapon and attack | Orange / Purple / Frost pickups |
| --- | --- | --- |
| Archer | Longbow; fast ranged arrows | Rapid fire / 16-arrow burst / Frost arrows |
| Swordsman | Sword and shield; a forward cleave that can hit multiple nearby enemies | Flurry / 360-degree Whirlwind / Frost blade |
| Wizard | Crystal staff; fireballs with a small splash radius | Quick cast / 16-spell Arcane Nova / Frost magic |

Green grants haste to every class; blue grants a protective shield (an arcane ward
for the wizard). Orange accelerates attack wind-up and recovery; purple enhances
the next attack and begins appearing at level 3. Frost extends the stun from weapon
hits. Sword attacks cannot reach through terrain, and fireballs stop at walls.
The swordsman's carried shield is equipment artwork; blue pickups provide its
hit-absorbing protection. Knights move slightly more slowly than archers, and
wizards slightly more slowly again. Walking animates the legs and clothing, while
attacking raises the staff toward the aim direction or starts a varied sword combo.
Holding attack mixes overhead chops, crosswise cuts, diagonal slashes, and backhands,
including reverse-side cuts. Sword swings have wind-up, follow-through, and smooth
recovery, with a lead-foot step, weight shift, torso turn, and a raised shield guard.
The gripping hand and sword share the same animation transform, keeping the
hand locked around the hilt throughout every cut.
A short pause returns the swordsman to the opening overhead cut. These variations
keep the same damage, reach, and attack timing. The walking cycle includes a planted
stance, lifted stepping foot, and restrained body sway.
Hero artwork includes shaded leather boots and equipment, stitched cloth and folds,
faceted steel armor, and finer facial details. Inferno has an arcing, ember-trailing
fireball and a rolling fire-and-smoke blast; Earthshatter sends dust and stone fragments
along branching ground cracks; Piercing Volley shows individual fletched arrows.
These visual effects do not change skill damage, range, or cooldowns.
Static scenery and the shop interior are cached; falling leaves use a fixed,
small particle budget per visible tree rather than accumulating over time.

## Armor and inventory

Press **I** or use **Equipment** to open the paused equipment screen. It shows
your character preview, worn gear, total modifiers, and each item's benefits and
drawbacks. Select a piece and choose **Equip** or **Unequip**. All classes can use
all armor, with one piece each for **head, chest, hands, and feet**. Each slot
changes your character's appearance; style determines the armor color and quality
adds trim details. Gauntlets move with the gripping hand and weapon.

Enemies have a 23% chance to drop armor, and bosses always drop a piece (up to
80 uncollected pieces per map). Walk over a drop to collect it. Your inventory
holds **16 pieces total, including worn armor**. When full, loot stays on the
ground and a message tells you to sell unused pieces. Surface ground loot is
included in checkpoints; like other cave contents, uncollected interior loot
does not carry through an app restart.

Items roll common, fine, or epic quality. Power scales with the defeated creature's
level (the current field level, with bonuses for elite enemies, golems and bosses).
Vanguard armor trades movement for attack power; Swift armor trades attack power
for movement; Duelist armor trades skill power/recovery for attack speed; Mystic
armor does the reverse. Skill power affects Earthshatter/Volley damage, Inferno's
radius, and skill cooldown recovery. Movement armor also scales projectile speed.
Combined multipliers are bounded between 35% and 300% so penalties cannot stop
movement or attacks entirely.

At a shopkeeper, choose **Buy / sell armor and equipment** to browse four
level-scaled pieces (one per slot). Stock refreshes at the next shop level, not
when reopening the screen. Select unused armor to sell for a third of its buy
value; unequip it first. Buying, selling, and equipping save before applying the
change. Armor ownership and equipment persist across levels, class switches,
starting at level 1, and app restarts, unlike session gold and purchased upgrades.

## Build and run

```powershell
dotnet run --project ArchersAdventure.csproj
```

Run the world logic checks with:

```powershell
dotnet run --project Tests\WorldChecks\WorldChecks.csproj
```

## Gameplay details
Each map has six caves, and the princess is always in one of them. Follow the arrow
beside the player toward her cave and walk into its mouth to enter a dark,
underground map with stalagmites, glowing crystals, cave bats and loot. Touch the
princess, then lead her back to the glowing exit light to return to the surface
(other caves are decoys). Then follow the blue arrow back to the
blue home where you started. If you are caught, the princess returns to her cave.
Escort her into the home zone to win, and select **Continue** to play
the next level; her cave is chosen at random each round. She follows behind along
your footsteps, including corners, and rejoins you at map transitions and checkpoint reloads.
Rocks are also re-rolled.

New enemies join the bats as you level up: slimes (level 3+) leave slowing
puddles, spiders (6+) shoot webs that slow you, wraiths (9+) float through
walls and fire phasing bolts, and golems (12+) stomp out rings of shockwaves.
Every fifth level's boss is a giant bat or a giant version of any unlocked monster,
with its own special attack: slime splatter, a web fan, phasing bolt rings, or a
big shockwave ring. Campfires are animated and crystals are faceted and glowing. Each level opens
with a card showing the enemy types you will face; press Start to begin.

Stationary rocks are placed randomly when a game starts. Move around them to
reach the princess; the starting position and princess always have clear space.

Bat enemies roam the field at varying speeds (each has its own). Once one enters
your screen it alerts you and chases you around obstacles until it catches you or
you rescue the princess. Armored bats have silver armor, move more slowly and need
two arrow hits to stun; green scout bats are faster but stay stunned longer.
Rare gold-armored elite bats are tougher and give a larger reward. If one
touches you, you respawn at home; if you were escorting the princess, she
returns to her cave.
Chasing bats shoot aimed projectiles when they have a clear shot; rocks and walls
block them. A hit has the same effect as being caught by a bat, and shields can
absorb a projectile. Enemies move faster and fire more quickly as levels rise;
Hard difficulty also speeds up their shots.

Click or hold the left mouse button to attack toward the cursor,
or press or hold Space to attack the way you are facing. Holding either attacks
again whenever the weapon recovers. The archer's arrows damage bats and normally stun them (greyed out) for
4 seconds; stunned enemies cannot catch you. Bats disappear when their health
runs out, awarding gold; damaged bats show a health bar. Arrows fly over rocks but are stopped by walls (from level 5 they bounce off walls and keep flying until they leave the field), and the bow reloads for
0.6 seconds between shots.

Escorting the princess home completes the level. Press Continue for the next level (one
more enemy, enemies 2% faster, and you get +3% speed and fire rate), or Quit.
From level 2 on, brown walls (about twice as long as a rock, often chained into
longer walls, corners and passageways) block you and your arrows. They are
placed so the princess is always reachable and no area is sealed off. Each level
also swaps some rocks for more walls; by level 20 the rocks are gone and the
field is a maze.

Choose Easy, Normal, or Hard in the **Next Field** selector. The choice changes
enemy numbers, movement speed, and projectile speed/rate when a new field is
generated; it does not change a field already in progress. Fields cycle through
different color themes. From level 2, glowing hazard patches slow the player
while standing in them. Every fifth level features a huge 20-health boss bat
that starts near the princess, flies through rocks and walls, and is worth 100 gold.
It fires a three-projectile fan and periodically charges a purple blast that
spreads in every direction and passes through obstacles. Watch for the charging
warning and dodge or use a shield. The boss recovers from stuns more quickly
than ordinary bats.
Defeat it before escorting the princess home to complete the level; its health bar appears
at the top of the field, and a red marker shows its position on the minimap.
Floating damage numbers and a burst effect show
successful hits and defeats.

Small glowing circles are scattered across the map and move every new game.
Green gives 8 seconds of faster movement; orange gives 8 seconds of faster
attacks (Rapid Fire, Flurry, or Quick Cast). For ranged characters it also
increases projectile speed. Blue gives a shield that absorbs
one enemy contact, pushes nearby bats away and stuns them for 4 seconds; another
shield pickup refreshes its charges. An expanding ring shows the shield's effect; rocks and walls can
limit the knockback.
Pale cyan gives 8 seconds of frost-enhanced weapon attacks, which stun enemies for 8 seconds
instead of 4. Arrows and spells released during the boost stay frosty in flight.
From level 3, purple circles also appear: pick one up and your next shot
fires a ring of 16 arrows or spells, or performs a full-circle sword Whirlwind.
Getting tagged without a shield
removes all active power-ups; the per-level bonuses stay.

The minimap reveals terrain as you explore; blue marks the base, red marks the
princess (purple) and white marks you. The princess and home remain visible even in unexplored
areas. Each new level has a fresh, 16,000-unit-wide map.
Twenty-four landmarks (towers, ponds, ruins, campfires, obelisks and groves) are
scattered across it for navigation; explored ones show as colored squares on the
minimap. Saved fields from older, smaller versions are not compatible.
Press **Tab** to toggle the larger map. Press **B** to toggle breadcrumbs that
show the outward route after you find the princess; being tagged resets the trail.

Collect coins (5 gold) and treasure chests (30 gold), defeat bats, and return
the princess home to earn gold. Completing level N awards 30 + 5 × N gold. At the end
of each level you can no longer upgrade. Instead, every 5th level (5, 10, 15, ...) a shop
hut appears, either on the surface or inside one of the caves. Follow the purple
shop arrow to its hut or cave; in another cave or castle it points toward the exit.
Walk through the hut door into a safe room (no enemies), press **E** next to the shopkeeper, and spend
gold on session upgrades: weapon damage +1, movement speed +5%, attack rate +5%,
or one extra shield charge per rank. Walk out of the door to leave. Upgrades are
unlimited; each rank costs 20 gold more than the last (starting at 40).
The shop also sells one class skill for 500 gold. Press **Q** to use it in your
last movement direction; each skill has a 15-second cooldown. The wizard's
Inferno tosses a fireball that expands and defeats enemies in a large area.
The archer's Piercing Volley damages enemies ahead at long range, while the
swordsman's Earthshatter damages enemies all around them. Terrain stops the
fireball and blocks the other skills; Inferno's blast reaches enemies through
cover. The castle boss remains protected until its room is unlocked.
The skill is a session upgrade and resets when the app closes.
Being tagged or entering another map cancels the active skill effect, but keeps
its cooldown.
Shops also let you switch class without restarting the level. Switching removes
all purchased upgrades and the class skill, refunding half their cumulative
purchase cost (including earlier, cheaper ranks). Unspent gold and collected
power-ups are retained; extra shield charges from purchased ranks are removed.
The new class carries through caves, castles, later levels, and saved checkpoints.
Speed and fire-rate upgrades stack with the existing level and power-up bonuses.
Movement upgrades, level speed bonuses, and haste also accelerate your arrows and
spell projectiles so you cannot outrun them. Inferno's toss speeds up with those
bonuses too; its blast radius, expansion time, and cooldown stay unchanged.
Gold and upgrades survive being tagged. Gold and purchased upgrades reset when
the app closes. If you resume with a shield, it retains at
most one charge.

Difficulty and the highest unlocked level are saved on this
computer. The current field is also saved every 10 seconds, when progress
changes, and when the game closes. Saves run in the background in order; closing
waits for pending saves. Choose Resume to continue the saved field, including
your princess escort, power-ups, enemies, treasure, and exploration. After completing a
level, Resume starts the highest unlocked level with a new map. Existing
level-only checkpoints remain supported. Starting at level 1 retains gold,
current-session upgrades, and the highest unlocked level but replaces the saved field.
If saving fails, the game warns you and disables saving and shop purchases for
that session.
