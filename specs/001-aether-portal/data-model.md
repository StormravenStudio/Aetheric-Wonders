# Data model: Aether Portal (MVP)

What the mod keeps track of, and the rules on it. Reasons are in [research.md](research.md). "Saved" means written to the save game.

## Portal altar (`Building_PortalAltar : MapPortal`)

3x3, solid, one per map (including blueprints and frames).

| Field | Saved | Rules |
|---|---|---|
| `openingProgress` | yes | 0 to `openingUnits`. Never falls |
| `opened` | yes | Turns true once, when the progress is full. Never goes back |
| `charge` | yes | 0 to the full charge. Kept when nothing comes in. Set to 0 when a trip begins |
| `upgradeStep` | yes | 0 to 3. Only goes up, by one |
| `upgradeWork`, `upgradeMaterials` | yes | The step being built. Materials are given back if it is cancelled or the altar is lost |
| `magesMayCharge` | yes | On by default |
| `manaToKeep` | yes | 0 to 0.9, 0.2 by default |
| recent income | yes | Hourly totals for the last day, for the estimate |

**States**, worked out from the fields and never stored:

| State | When | Can be switched on |
|---|---|---|
| Unavailable | aether is switched off, or the bridge is missing, and no trip is open | no |
| Not opened | `opened` is false | no |
| Charging | opened, not full, something came in during the last hour | no |
| Nothing charging it | opened, not full, nothing came in | no |
| Ready | opened and full | yes, if no other trip is open |
| Open | the current trip belongs to this altar | no |

- Progress and charge only change in the states Not opened, Charging and Nothing charging it.
- If the cooldown option is lowered, a charge above the new maximum counts as full.
- An open trip isn't affected by aether being switched off (FR-008).

## Trip (`PortalTrip`, kept by `GameComponent_Portal`)

At most one is open in the whole game.

| Field | Saved | Rules |
|---|---|---|
| `altar`, `portalBack`, `destination` | yes, as references | |
| `openedTick`, `closesTick` | yes | `closesTick` is fixed at opening, so changed options don't affect it |
| `lengthTicks` | yes | How long the trip was at opening, for warning a trip shorter than a day at half its time |
| `warned` | yes | One warning per trip, at half a day left. A trip shorter than a day warns at half its time |
| `lastEncounterTick` | yes | No new encounter within an hour of it |
| `surprise` | yes, as the picture's name | Picked once, when the trip begins (FR-031). Empty for the black hole. A name that is no longer in the list also shows the black hole, without an error |
| `tethered` | yes, as references | The creatures that vanish when the trip ends (FR-041). An encounter adds them as they arrive. Empty in an older save |
| `closing` | no | Guards against closing twice |

**Lifecycle:** none → opening (map being made) → open → closed.

- **Opening:** pick the tile, make the world object and map, place the portal back, take the charge, send the letter. If any part fails, undo it all and keep the charge.
- **Closing**, always through one method, whatever the cause (time, player, altar lost, a map lost):
  1. Stop group and haul jobs at both ends.
  2. Tell the encounters, so that ghosts drop their loot and fade, and remove the living tethered creatures at both ends. What they carry is dropped first.
  3. Remove the portal back.
  4. Tell the destination, which starts its camp countdown.
  5. Tell the player who is stranded, and whether creatures vanished with the portal.
- **Order matters:** nobody is moved during closing. Everyone stays on the map they are on.

**Surprises** (FR-031) are set on the altar's Def, in `AltarLayersExtension`: `surpriseChance` (0.1) and a list `surprises`, each with a `name`, a `graphic` and a `weight`. When a trip begins, `surpriseChance` decides whether there is one, then the weights decide which. A weight of 0 never comes up by chance, for a picture that isn't finished; if every weight is 0 there is never a surprise. The graphic has the altar's own size, see-through outside the ring, and is drawn just above the black hole.

## Portal back (`Building_PortalBack : MapPortal`)

2x2, can be walked over, can't be damaged, moved, claimed or deconstructed. Belongs to one trip and is removed with it. Saves only the reference to its altar.

## Destination (`PortalDestination : MapParent`)

| Field | Saved | Rules |
|---|---|---|
| `tripOpen` | yes | True from opening to closing |
| `animalsGivenUp` | yes | Set by the player, after confirming. Only possible when no colonist or slave is there |

Removed when all are true: the trip is closed, no pawn blocks removal, no transporter is on its way, and no colony animal is there (or they were given up).

## Who can travel (`TravellerRules`)

One place decides, for the window, the right-click option and the group job.

| Pawn | Allowed | How |
|---|---|---|
| Colonist, slave | yes | walks |
| Downed colonist or slave, baby, child who can't walk | yes | carried |
| Colony animal that can be led | yes | led or carried by the group |
| Prisoner, guest, quest lodger | no | "only your own people can go through" |
| Mechanoid, golem, vehicle | no | "too unstable for machines" |

Final wording is in the Keyed file.

## Encounter (`EncounterDef`, `EncounterWorker`)

Fields are in [contracts/encounter-def.md](contracts/encounter-def.md). Nothing is saved for an encounter except its on/off switch, in the mod settings, by `defName`. A Def that isn't in the settings yet counts as on.

## Ghost thief (`Pawn_GhostThief`, `CompGhostThief`)

| Field | Saved | Rules |
|---|---|---|
| `cloaked` | yes | Starts true. Goes false once, for good |
| `resilience` | yes | 400 to start with. Falls only while uncloaked |
| `target` | yes | The stack it is heading for. Free for another ghost only while the stack holds more than the ghosts already heading for it will take |
| `lootValue` | yes | Picked once on arrival, within the options' range. A ghost from an older save has none and picks when it first needs it |
| `altar` | yes | Where it leaves |
| loot | yes, in the pawn's inventory | Part of one stack: whole items worth at most `lootValue`, at least one. Drawn floating in front of the ghost |

**Lifecycle:** arrives → heads for its target → carries loot → leaves through the portal (the loot is gone, the player is told what).

**How it moves** (research R13) follows from `cloaked` alone:

| | Cloaked: glides | Cloak broken: walks |
|---|---|---|
| Way | straight line, cell by cell, at its move speed | the game's own pathfinding |
| Walls, rock, other solid things | goes through | stopped |
| Doors | goes through, stays closed | opens every one |
| `cloakBreakers` (aether walls, doors, autodoors) | the cloak breaks, and it comes out on the far side | like any wall or door |
| Which goods it can choose | all that are discovered | those it can reach |

| Event | Result |
|---|---|
| The cloak breaks | it is put on a free cell if it is in something solid, drops the glide and walks on, with the same target if it can reach it |
| Its target is gone | picks another, or leaves with empty hands |
| Nothing to do while in something solid | glides to the nearest free cell and waits there |
| No way to the target or the portal (cloak broken) | waits nearby and tries again. Never attacks |
| `resilience` reaches 0 | drops its loot and fades away |
| The portal closes | drops its loot and fades away |
| Removed in any other way | drops its loot first |

## Mod settings

| Setting | Default | Range |
|---|---|---|
| Cooldown | 5 days | 1 to 20 |
| Time open | 3 days | 1 to 10 |
| Charge from pumps and pipes | 100% | 10% to 500%. Multiplies only the aether taken from pipes (pumps and reservoirs) |
| One switch per `EncounterDef` | on | |
| Ghosts at once, one number per wealth step | 2, 3, 5, 6, 8 (XML) | 1 to 20. Saved by the step's wealth, and only where it differs from the XML, so new defaults reach players who changed nothing |
| What one ghost takes | 300 to 700 silver (XML) | lowest and highest, 50 to 5,000. The lowest can't pass the highest |

The ghosts' options are shown under their switch, while it is on.

With a button for going back to the defaults.

**Measured pump strength** (FR-026a) is part of the loaded game, not of the settings, and is not saved: after a load it is measured again. For each pump def it keeps the latest samples of the base mod's `CompAetherPump.LastStepTransferred` (one every 15 ticks, the newest 4,000, about a day; at least 3,000 before it counts) from pumps on a network with an altar that are active, moved something, have something on their network able to take aether (otherwise they vent at a different rate) and stand in air of at least 0.3 density. A pump def's strength is the **median** of its samples divided by that def's baseline (in XML: standard 0.2, Medieval 0.2, Neolithic 0.1375; research, "Pump step spread"). Pump defs with no baseline are ignored. The shown strength is the average over the measured pump defs, and the suggestion is 100% divided by it, kept within 10% to 500%.

## Numbers for balancing

All in the altar's Def, the ghost's Def or the `EncounterDef`s. First guesses:

| Number | Value |
|---|---|
| Altar | 400 stone blocks, 100 unrefined magicyte, 75 silver, 24,975 work (shown as 2500 for stone) |
| First opening | 1,700 units |
| Full charge | 3,400 units at 5 days |
| Mana | 520 units for 1.0 of mana |
| Meditation | 0.0144 units a tick |
| Upgrade 1 | 150 stone blocks, 150 unrefined magicyte |
| Upgrade 2 | 200 stone blocks, 250 unrefined magicyte, 6 mana crystals |
| Upgrade 3 | 250 stone blocks, 400 unrefined magicyte, 15 mana crystals |
| Upgrade work, steps 1 to 3 | 4,000, 6,000, 8,000 |
| Upgrade factor on odds, steps 0 to 3 | elementals 1, 0.7, 0.45, 0.25; ghosts 1, 0.6, 0.3, 0.05 |
| Average days between visits without upgrades, at 0, 3 and 10 days open | ghosts 5.6, 3.4, 2 (about 20% a day over a trip); elementals 25, 14.5, 7 (about 5%) |
| Ghosts at once, by colony wealth | below 50,000: 2; from 50,000: 3; from 150,000: 5; from 300,000: 6; from 500,000: 8 |
| What one ghost takes | 300 to 700 silver |

Upgrade crystals can be any of the five kinds.
