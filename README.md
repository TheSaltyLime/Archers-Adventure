# Archers Adventure

A single-player Windows action game built with .NET 10 and WPF. Choose a medieval
archer, swordsman, or wizard who explores huge, procedurally generated maps and ventures into dark caves
to find a princess, and escorts her home past bats, monsters and bosses.

[**Download the latest release**](https://github.com/TheSaltyLime/Archers-Adventure/releases/latest).
Download the Windows x64 zip, extract it, and run `ArchersAdventure.exe`.
The download includes the .NET runtime; no separate installation is needed.

## Features

- **Character selection** for a fresh level-1 game, with distinct animated characters, weapons, sounds, and class-specific power-ups. Your choice carries into every later level, cave, castle, shop, and checkpoint.
- **Endless levels** on fresh 16,000-unit maps with trees, rocks, walls that grow into mazes, landmarks and hazards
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
| E | Talk to the shopkeeper |
| Tab | Toggle the large map |
| B | Toggle breadcrumbs |
| M | Toggle sound |

## Characters

Choose a character before starting a fresh game at level 1. Resuming any checkpoint,
including level 1, keeps the saved character; Continue never opens character selection.
To choose a different character, use **Start at level 1** from the checkpoint screen.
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
attacking swings the sword downward from a raised wind-up, with a follow-through
and smooth recovery, or raises the staff toward the aim direction. The swordsman's
walking cycle includes a planted stance, lifted stepping foot, and restrained body sway.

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
hut appears, either on the surface or inside one of the caves. Walk through its
door into a safe room (no enemies), press **E** next to the shopkeeper, and spend
gold on session upgrades: weapon damage +1, movement speed +5%, attack rate +5%,
or one extra shield charge per rank. Walk out of the door to leave. Upgrades are
unlimited; each rank costs 20 gold more than the last (starting at 40).
Speed and fire-rate upgrades stack with the existing level and power-up bonuses.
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
