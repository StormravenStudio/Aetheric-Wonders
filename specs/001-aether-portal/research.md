# Research: Aether Portal (MVP)

Phase 0 of the [plan](plan.md). It builds on [base-mod-notes.md](base-mod-notes.md) and [early-charging-notes.md](early-charging-notes.md). Read on 2026-12-24 in the game's 1.7 code and Defs, and in the installed base mod 1.7.2.118. **Everything here was read, not tried in the running game.** What has to be measured or proven first is listed at the end.

## R1. Crossing: build on the game's own portal classes

**Decision:** The altar and the portal back are both subclasses of the game's `MapPortal`. We override `IsEnterable`, `GetOtherMap`, `GetDestinationLocation`, `OnEntered` and `GetGizmos`.

**Why:** The game already has everything around it in Core, with no DLC needed: the right-click "Enter" option, the enter job, the group job, and hauling of items, downed pawns, babies and animals to the other side (`EnterPortal`, `HaulToPortal`, `LordJob_LoadAndEnterPortal`). That is the code most likely to lose a pawn if we wrote it ourselves.

**Things to handle in our subclasses:**

- `MapPortal.OnEntered` uses `exit`, which is a pocket map exit. Ours isn't one, so we override the method fully and call `Notify_ThingAdded` ourselves.
- After `OnEntered`, the enter job sets `inventory.UnloadEverything` to true whenever the other map isn't a pocket map. On the far side, travellers would then unload their packs onto the ground. Our portal remembers who has just crossed and clears the flag on its next tick, on the far side only. At home, unloading is what we want.
- `PortalContainerProxy` calls `GetOtherMap` when something is delivered. If the portal has closed by then, we return our own map and a cell beside us, so the delivery lands on the side it is on. This also covers "no crossing is ever half done".
- `GetDestinationLocation` returns a standable cell beside the other end, never the solid altar itself.
- On closing, we clear `leftToLoad` (null-checked, because `CancelLoad` doesn't) and end the group job. The haul job then ends through `WasLoadingCanceled`, and the enter job through `IsEnterable`.
- Fleeing pawns and visitors only use portals to leave when they are on a pocket map. Our far map isn't one, so raiders and guests won't walk into the altar.

**Who may go:** The game's dialog also lists prisoners, guests and mechanoids. We open our own window instead (`Dialog_SendThroughPortal`), with the same widgets and our filter.

**The one Harmony patch:** The right-click option comes from `FloatMenuOptionProvider_EnterMapPortal`, which also offers entry to mechanoids and has no hook per pawn. A postfix on its `GetSingleOptionFor`, for our two buildings only, replaces the option with a disabled one that says why. It patches RimWorld's code, not the base mod's.

**Alternatives considered:** Our own jobs and group job (much more code in the riskiest place). A pocket map (it isn't on the world map, so nobody could walk home).

## R2. The far map: a world object of our own

**Decision:** `PortalDestination`, a `MapParent` with its own `WorldObjectDef`, modelled on the game's `Camp`: the same map generator (the default one), the same 200x200 size and `WorldObjectCompProperties_FormCaravan`. The map is made with `GetOrGenerateMapUtility` when the portal opens.

**Why:** A camp is exactly "as if a caravan had stopped there". The form-caravan component gives the walk home for free. We need our own class because `Camp` disappears as soon as no colonist is on it, and the spec also wants the map kept while the portal is open or a colony animal is there.

- `ShouldRemoveMapNow` is false while the trip is open, while `AnyPawnBlockingMapRemoval` (it includes downed colonists, slaves and corpses of colonists), while a transporter is on its way, or while a colony animal is there and hasn't been given up.
- "Give up the animals left here" is a button on the world object, with a confirmation that names them.
- The map has to exist at opening, because the message names the land and temperature and the portal back must be there. Generation runs in a long event. If it fails, the charge is given back and the world object is removed.
- The game's camps attract raids after some days (`TimedDetectionRaids`). We include it, but start its countdown only when the portal closes. An open portal's dangers are then only the ones the customer approved, and staying for good is no safer than any camp.
- Game over: `GameEnder` counts colonists on every map and in caravans. Nothing to do.

## R3. Choosing the destination

**Decision:** Pick random tiles on the altar's own planet layer. Accept one if `TileFinder.IsValidTileForNewSettlement` is true, it is not water-covered (the game lets a colony settle on sea ice, but US1-8 and SC-001 say "not water"), nothing else is on it, and `WorldReachability.CanReach` finds a route from home. After 2,000 misses, go through every tile once and pick at random from the valid ones. If there are none, the portal doesn't open, the altar says why and the charge is kept.

**Why:** These are the game's own rules for settling and for caravans, so they match "any place where the game would let a colony settle". `RandomSettlementTileFor` isn't suitable: it favours some climates and logs an error when it fails. An altar in orbit finds nothing, because routes never cross layers, and that is the edge case the spec describes.

**The arrival spot:** a 2x2 area that is standable, dry and unroofed, in a room of at least 600 cells that reaches the map's edge (the rule caravans use), searched from the middle outwards.

## R4. Two assemblies, so that a base mod update can't take us down (FR-029)

**Decision:** Two DLLs in `Assemblies/`:

- `AethericWonders.dll` has the whole feature and **no reference to the base mod's assembly**. It talks to an interface of its own, `IBaseModBridge`.
- `AethericWonders.Bridge.dll` references `TorannMagic.dll` and `TorannMagic.Core.dll` and implements that interface. It also has `CompAetherIntake`, which implements the base mod's `IAetherPipeConsumer`.

**Why:** The game calls `GetTypes()` on every mod assembly and drops the **whole** assembly if one type can't be loaded (`ModAssemblyHandler.AssemblyIsUsable`). If the base mod renamed `IAetherPipeConsumer`, a single-assembly mod would vanish, and with it every altar, trip and stranded traveller in the save. With two, only the bridge is lost.

- The bridge registers itself at startup and adds `CompAetherIntake` to the altar's Def in code. The XML never names a bridge class, so a missing bridge causes no XML errors.
- Every bridge call is wrapped. The first failure in an area (aether, mana, suppressors, elementals) is logged once and that area is marked unavailable. A changed member shows up as `MissingMethodException` when the calling method is first compiled, so each call sits in its own small method that isn't inlined.
- What each lost area means for the player is in [contracts/bridge.md](contracts/bridge.md).
- Checked 2026-12-24 (T010), base mod 1.7.2.119, without Combat Extended: with both DLLs the game loads with no error or warning of ours, so the bridge loading first is fine. With `AethericWonders.Bridge.dll` removed it loads with no errors and our one warning that the link is missing. The stock Pickle step for a mod's warnings misses ones logged at startup, so SC-007 also searches the log for our prefix.

**Alternatives considered:** Reflection for everything (a class can't implement an unknown interface without generating code at run time). One assembly (see above).

## R5. Charging

**Decision:** The altar holds a charge in units of aether. Three sources add to it:

| Source | How | First guess |
|---|---|---|
| Pipes and reservoirs | `CompAetherIntake.AcceptFluidFromPipe`, every slot equally | About 935 units a day from one standard pump, 800 of them pure mana; fewer when steps are skipped (365 and 260 before the base mod's 1.7.2.121) |
| Mages | Our own job and `WorkGiver` in the base mod's `TM_Magic` work type, modelled on its mana siphon | 520 units for 1.0 of mana |
| Psycasters | Anyone with a psylink who meditates within 4 cells of the altar | 0.0144 units a tick |

A full charge is **3,400 units** at the default five days, and scales with the cooldown option.

- **Mages:** they start only at full mana and pay 0.01 a second until they reach the share they keep. One visit gives about 0.8 of mana. A basic mage comes back every 1.34 days and needs about 9.5 days for a full charge; an experienced one gives three times as much but comes back only after nearly four days, and needs about 7.5 to 8 ("Measured again"). Both stay well behind one pump, so there is no daily limit per mage.
- **Psycasters:** at this rate, 16 hours of meditation a day (576 units) stays below one pump, and eight hours a day fills the altar in about 12 days. Two ways in. The altar counts any psylinked pawn doing the game's own meditation nearby, whatever its focus. A right-click order, "Meditate at the altar", starts our own job (a subclass of `JobDriver_Meditate`), which checks only for a psylink. Focus types never decide anything, which is what the customer asked for.
- **A meditation focus on the altar:** we add the game's `CompProperties_MeditationFocus`, only with Royalty active, so that psycasters choose the altar by themselves in their meditation hours when it suits them.
- **Time left** is worked out from what came in over the last day, or since charging began if that is shorter.
- **When the network asks:** `CanAcceptFromPipe` is false when the altar is full, open or not yet opened. The first opening is work by mages and psycasters (PRD 5.1), so pipes don't help with it.

## R6. The first opening

**Decision:** It uses the same two jobs, and fills a separate bar of **1,700 units** (about five days for one mage). When it is full, the altar counts as opened **and starts with a full charge**, so the first trip can begin at once.

**Why:** "Until the portal tears open for the first time" reads as the reward for the work. Opening it and then waiting another ten days would feel like a mistake. The spec doesn't say either way, so the playtest instructions mention it.

## R7. Ghost thieves

**Decision:** A pawn subclass, `Pawn_GhostThief`, with one component, `CompGhostThief`, for the cloak, damage and loot. It has its own small think tree, and a hidden, permanently hostile faction that is created when it is first needed (so existing saves work).

- **Cloaked means no damage:** `PostPreApplyDamage` absorbs everything. It runs before armour and hit locations, so it also holds with Combat Extended.
- **Nobody shoots at a cloaked ghost unprompted:** the game's `DutyDef` has a `threatDisabled` switch that all automatic targeting respects. The cloaked duty has it on, the uncloaked duty off. Ordered attacks still work. No code needed.
- **Silence grenades:** the game calls `Notify_Explosion` on things around an explosion, and `Pawn` lets a subclass override it. The ghost checks the damage type (`TM_AetherSilenceBlast`, by name), its distance against the explosion's radius, and that aether is switched on. This is better than watching the map for explosions (option 1 in the base mod notes), and needs no event from the base mod. Grenade radii are 3.6 and 3.8.
- **Field suppressors:** checked every 30 ticks, only while a cloaked ghost is on the map, through the bridge (`IsActive`, `EffectiveRadius`).
- **Mages:** a button on the cloaked ghost, which picks the nearest mage who can, and a line in its right-click menu for the selected mage (change C5; before that, a button on the mages). Either sends the mage up to the ghost, to break the cloak by touch, for 0.15 of mana (R13; before change C10, a short cast at up to 24 cells).
- **The void grenade's speed boost** only affects humanlike pawns. Our ghost isn't one.
- **Toughness:** once uncloaked, damage goes into a pool of our own (**400 points** to start with) instead of injuries. When it is empty, the ghost drops everything and fades away. A pool can't bleed, lose limbs or be downed, it behaves the same with Combat Extended, and the player can read what's left in its inspect text.
- **Loot** is carried in the pawn's own inventory, so the game saves it. Leaving the map in any way except through the portal drops it first.
- **Speed:** a stat factor from the component: 1.0 with empty hands, 0.45 with loot.
- **Look:** two graphics (see-through purple with the darker body inside, solid blue), in four views, chosen by a render node of ours and refreshed when the cloak breaks. A second node draws the stolen stack floating in front of the ghost. The cloaked graphic has partial transparency, so it needs a transparent shader, not a cutout one, which would lose the see-through effect.

**What they may steal:** a list in XML, checked against everything on the map that isn't worn, held or carried.

| Customer's words | Rule |
|---|---|
| Gold, silver | `Gold`, `Silver` |
| Unrefined magicyte | `RawMagicyte` |
| Ore | whatever mineable rock yields that is a raw resource (category `ResourcesRaw`), so no stone chunks or components. Worked out at startup, so modded ores count |
| Gems | `Jade`, and the category `TM_Magicyte` (the base mod's cut gems) |
| Leather, cloth | categories `Leathers` and `Textiles` |
| Magical crafting material | the five `TM_ManaCrystal_*`, `TM_Syrrium` |

Never: anything that is a weapon, apparel, book or building, or in `TM_Scrolls`, `TM_SkillBooks`, `TM_MagicEquipment`, `TM_MagicWeapons` or `TM_MagicImplants`. The exclusions win. The base mod's general category `TM_MagicItems` isn't used, because it also contains the scrolls, skill books, tonics and artifacts.

## R8. Encounters: how far XML can go

This answers the owner's question in PRD 5.9.

**Decision:** An `EncounterDef` (see [contracts/encounter-def.md](contracts/encounter-def.md)) holds everything about when, where and how often: odds by age, a factor for each upgrade step, which ends, the alert and the options label. A worker class does what happens. Both the options switch and the scheduling come from the Def, so the portal never changes when one is added.

| Encounter | Only XML? |
|---|---|
| Elementals | **Yes**, with the general worker `EncounterWorker_HostilePawns` (a list of pawn kinds with costs, and a faction) |
| Ghost thieves | XML for odds, numbers, speed and the theft list. **Code** for the cloak and the stealing |
| Visions (later) | Needs a second general worker for travellers, once. After that, each vision is XML |
| Raid (later) | The fighters are XML with the general worker. The warning and the three choices need code, once |
| Tentacle (later) | Code: a new creature with its own behaviour |

So any "these creatures come through and attack" encounter is one XML file. New behaviour needs a class. Only the two MVP workers are built now (constitution IV).

**Timing:** once an hour, each encounter that is allowed gets one roll from its average days between events. After one has started, none can start for the next hour, so two never begin together.

## R9. Elementals

**Decision:** Pawn kinds by name in our XML, made with the game's `PawnGenerator` for `TM_ElementalFaction`, with an assault job on the map they arrive on. The bridge then sets `validSummoning = true` and `Temporary = false`, as the base mod's own rift does. Without that they delete themselves.

**Strength:** the game's threat points for that map, never less than one lesser elemental (800) and capped in XML. A new colony gets exactly one lesser elemental. On the far side, the points come from the home colony.

## R10. Combat Extended

- The installed Workshop copy lists only RimWorld 1.6, but the owner has played with it on 1.7 and it worked (2026-12-24).
- **Decision:** build so that it doesn't matter. Ghost damage is decided before armour, elementals are the base mod's own, and we add nothing with ammo. If Combat Extended wants body data for our ghost, that goes on our own Def in `Patches/`, applied only when it is active.
- We test with it in its own isolated setup. T004 notes what it logs by itself there, so that it isn't taken for ours.
- **Recorded 2026-12-24 (T004):** in `_investigations/aether-portal-ce/`, `loads-cleanly` SC-007 (no errors at startup, no warnings from us) passes on 1.7.5041 with Combat Extended 16.7.4.0. So it logs no startup errors of its own there. Its warnings and in-play messages haven't been looked at.

## R11. Drawing

- **Altar:** the stone is the building's own graphic. The black hole, the glow and the crystals are separate layers drawn on top, so states can be combined without a picture for each. The back pair of crystals is drawn below the altar, the front pair above it. Sizes and positions come from the spec's Clarifications and live in XML.
- **Portal back:** a flat 2x2 building with the puddle, and the ripples as a separate layer that reaches past its footprint. Pawns walk over both.
- **Finding it:** an entry in the alert list on the right for as long as a trip lasts, showing the time left. One click takes the camera to the portal back, with nothing selected first. The altar has the same as a button.
- Placeholders come first. The altar, crystal and chain cut-outs from the approved mockup exist already.

## R12. State and existing saves

A `GameComponent` holds the one open trip and the past far maps. The game creates missing game components when an old save loads, so adding the mod to an existing save works. The altar keeps its own progress, charge, upgrade step and settings.

The altar closes the trip when it leaves the map for any reason. The game component also checks every 250 ticks that the altar and both maps still exist, which covers a colony that is abandoned.

## R13. Ghosts through walls, and tag (changes C9 to C11, 2026-12-30)

**T081, measured in the running game (2026-12-30, probe since removed):**

- **Setting `Position` cell by cell** through a wall, a closed door and rock works. The ghost is left alone, also when it stays inside for 2,500 ticks, and nothing is logged. A closed door stays closed. The drawing smooths the way by itself (at most 0.11 cells a frame, never backwards), so no drawn position of our own is needed.
- **Saving with a ghost inside a wall or rock destroys that wall or rock.** After loading, the ghost was in its cell and the wall and the rock were gone, with nothing logged. A door survived, but stood open. The likely cause, not looked up: on loading, the game doesn't put a building nobody can stand in on top of a pawn. See "Saving" below.
- **Doors:** `PawnKindDef.canOpenAnyDoor = true` opens every door tried (the game's door and autodoor among them, and the base mod's six aether doors), forbidden ones too. A lord with `CanOpenAnyDoor` does the same. `canOpenDoors` and `canOpenFactionlessDoors` are not enough.
- **Aether walls and doors:** all nine names exist, and each is the building found in its cell.

**Saving.** A ghost inside something solid must never be written to the save at that cell. While the ghost itself is being saved, and only then, the position written is the nearest free cell, and its real cell goes into the component. Nothing about the ghost in the running game changes: the field is swapped and put back, not `Position` set. After loading, once the map is complete and before the ghost's first tick, it is put back in its real cell if it is still cloaked and that cell is inside the map; otherwise it stays where it is. A closed door counts as solid here, so that it doesn't come back open.

**Gliding.** The game's pathfinder has no movement through walls to switch on. So a cloaked ghost doesn't use it: a toil of ours keeps the pather stopped and moves the ghost along the straight line to its goal, one cell at a time, setting its `Position` each time as many ticks have passed as its own move speed needs for that step (straight or diagonal).
- Gliding to a stack ends on the stack's cell, or beside it if that cell is solid. Gliding to the altar ends at the first cell that touches it.
- The line is worked out from where the glide starts. After loading, it starts again from where the ghost is, so nothing about the glide is saved but the cell (see "Saving").
- The ghost faces the way it goes.

**Alternatives considered:** a Harmony patch on the pathfinder (principle III: patch last, and it would touch every pawn). The game's flying pawns (they still go around walls). Teleporting (nothing to chase, so no tag).

**Aether walls and doors.** Before each step the glide looks at the building in the next cell. If its Def name is in `cloakBreakers`, the ghost is first put on the first free cell beyond it on its line, and then its cloak breaks. Free means walkable, discovered and not a door. If there is none up to the goal, it is the nearest free cell to the goal, or else to the ghost. This happens in one tick, so an uncloaked ghost never stands in the wall. On a diagonal step the two cells beside it count as well: if both are solid and one of them is a cloak breaker, the ghost has gone through it. Otherwise a room built without its corners would let it in cloaked.

**A cloak broken inside something solid** by a grenade or suppressor: the ghost's own next tick puts it on the nearest free cell before anything else happens. It is not done inside `BreakCloak`, because the explosion that calls it may still be going through the things around it.

**Walking.** When the cloak breaks, the running job ends, and the next one uses the game's normal movement. Every door opens for it through `canOpenAnyDoor` on its pawn kind, in XML. It counts while cloaked too, but then the ghost doesn't use the pather, so no door opens. No patch on doors.

**Tag.** The mage's job has one toil: go to the ghost with `PathEndMode.Touch`, and check every tick whether they are touching. Touching means that the ghost's cell is walkable and `CanReachImmediate` with `Touch` holds, which already rules out corners between walls. A closed door counts as solid here too. Then pay the mana and break the cloak, all in that tick. When there is no way, the mage goes to the nearest cell they can reach and tries again every 15 ticks. The game ends a job when a path fails, so the job overrides `Notify_PatherFailed` to wait instead. A ghost out of reach can be ordered against as well.

**Loot.** The ghosts' reservations go. Instead, a stack is open to a ghost while its count is higher than the sum of what the other ghosts heading for it will take. A ghost that finds less than expected takes what is there. `AnyOn` still decides whether the encounter can happen.

**Counts.** A curve would give numbers between the steps, so `countByWealth` becomes a list of steps. The settings hold only what the player changed.

**How often (change C12).** Only the curves in the two `EncounterDef`s change. Worked out from the hourly odds, for a three-day trip without upgrades:

| | Day 1 | Day 2 | Day 3 | At least once in the trip |
|---|---|---|---|---|
| Ghosts: average days 5.6 at 0, 3.4 at 3, 2 at 10 days open | 17% | 20% | 22 to 23% | about half |
| Elementals: 25 at 0, 14.5 at 3, 7 at 10 | 4% | 5% | 6% | about 1 in 7 |

The upgrade factors stay.

## To prove or measure first

In this order, before the parts that depend on them:

1. The mod loads with the base mod, with both DLLs, and also loads safely when the bridge is missing.
2. One pump through conduits, over five days, at normal and at top speed: is 1,300 right, and does game speed change it?
3. A reservoir touching the altar, with and without a ley-tap. If it hardly helps, it comes back as a design question.
4. One mage from empty to full, over several days.
5. What Combat Extended logs by itself on 1.7, without our mod.

## Measured (T036, 2026-12-25)

Three rounds with a temporary probe (since deleted; in the history up to e2d918f), test colony, every aether step run unless said. Units of charge per game day, against a full charge of 1,300. Mages were measured at 270 units for 1.0 of mana.

| Source | Per day | Full charge | Notes |
|---|---|---|---|
| Standard pump, 5 days | 400 (410, 449, 459, 382, 300) | 3.0 days | |
| Standard pump, 12 days | 365 (260 to 480) | 3.6 days | 260 a day is pure mana, the most a pump moves through pipes. The rest is other kinds of aether, which come and go |
| Standard pump, normal speed, 0.1 days | 224 | 5.8 days | 13% of the steps skipped. Too short to catch other kinds of aether |
| Standard pump, fast speed, 0.5 days | 134 | 9.7 days | 48% skipped; only pure mana came. The test game reached 107 ticks a second, not 180 |
| Standard pump, superfast, 1 day | 249 | 5.2 days | 49% skipped. Also 107 ticks a second, not 360, so real top speed may skip more |
| Medieval pump, 2 days | 351 | 3.7 days | |
| Neolithic pump, 2 days | 291 | 4.5 days | |
| Standard pump, test fast-forward, 1 day | 244 | 5.3 days | Half the aether steps are skipped, so US4 tests see less than real play |
| Reservoir, empty, 2 days | 103 (131, 76) | | Holds 0 throughout: it only passes on air above 130% density |
| Reservoir, holding 150, 2 days | 186 (262, 109) | | The 150 once, then the trickle |
| Reservoir and ley-tap, open mountain, empty, 3 days | 7 (17, 4, 0) | | Lower than without the tap; not explained |
| Reservoir and ley-tap, open mountain, holding 150 | 158 on day 1 | | Run cut off after day 1. Cavern tap not measured |
| Reservoir worked by hand, 0.8 days | 766 | 1.7 days | Set to siphon for 0.15 days (full each time), then back to buffer for 0.05 days: about 153 each round, four rounds |
| Experienced mage (3.00 mana, recovery 1.25), 3 days | 229; one visit of 688 | 5.7 days | One visit in 3 days, as they wait for full mana (about 2.2 days): near 300 a day over a long stretch |
| Psycaster, one order, 2 days | 283 on day 1, then 0 | | Not valid: the test pawn was also a mage, and 228 of it was mana |
| Psycaster without mana, one order, 1 day | 55 | | One order lasts 4 hours: 0.0055 a tick, as set |
| Basic mage (1.00 mana), 5 days | 178 | 7.3 days | About 222 a visit, one visit every 1.5 days, the first at once |

Not measured: a ley-tap in a closed mountain room, and the real game above 107 ticks a second.

Decided:

- **Full charge stays 1,300.** It is 3.6 days for a pump that skips nothing, and 5 to 10 at the play speeds measured. Raising it to make the first figure five would make real play much slower.
- **Skipped steps are not made up for.** They slow all of the base mod's aether buildings alike.
- **1.0 of mana gives 200 units, not 270.** Calculated: a basic mage alone needs 10 to 11 days, the experienced one 4 to 5. The first opening takes a basic mage about 4 to 5 days. An experienced mage can still beat one pump when many steps are skipped; whether that needs a daily limit is for the playtest.
- **Psycasters stay at 0.0055 a tick.** 16 hours a day is 220 units.
- **The reservoir needs no system of ours.** Left alone it adds its 150 once. Switched by hand between siphon and buffer it beats a pump, without conduits, so Mana storage is a real step before pumps. The altar's text on ways to charge it and the playtest instructions should say so.

## Measured again (2026-12-25, base mod 1.7.2.121)

The base mod was updated from 1.7.2.119 hours after the figures above, and one pump then filled the altar in 1.4 days. Measured again with the same probe (again deleted), every aether step run unless said. The table above stays as a record; for pumps, only this one counts.

| Source | Units a day | Full charge of 3,400 | Notes |
|---|---|---|---|
| Standard pump, 2 days, as in T036 | 935 (976, 895) | 3.6 days | 410 on the first day in T036 |
| Standard pump, 2 days, conduits as in the US4 steps | 939 (909, 970) | 3.6 days | So neither the steps nor the layout made the difference |
| Two standard pumps, 1 day | 1,778 | 1.9 days | |
| Standard pump, normal speed, 0.1 days | 801 | 4.2 days | No steps skipped (13% before). Pure mana only: 0.2 a step |
| Standard pump, superfast, 1 day | 764 | 4.5 days | 13% skipped (49% before) |
| Medieval pump, 1 day | 821 | 4.1 days | 351 before |
| Neolithic pump, 1 day | 550 | 6.2 days | 291 before |
| Reservoir worked by hand, 0.4 days | 767 | 4.4 days | As before. It fills to about 210 now, but passes on only about 150 in 0.05 days |
| Reservoir, holding 150, 0.5 days | 215 in all | | The 150 once, then a trickle |
| Basic mage, 2 days | 431 a visit | about 9.5 days, calculated | One visit every 1.34 days (1.5 before) |
| Experienced mage (3.00 mana, recovery 1.25), 2.6 days | 1,376 a visit | about 7.5 to 8 days, calculated | After the visit, mana came back at 0.6 to 0.75 a day, so visits are nearly four days apart. The 2.2 days in T036 were an estimate: that run also saw only one visit |

Decided:

- **The altar's four numbers go up together, by about 2.6:** first opening 1,700, full charge 3,400, 520 for 1.0 of mana, 0.0144 for a tick of meditation. The pump is back at the pace set in T036, charging by hand takes as long as before, and play now comes close to the five days the customer asked for.
- **3,400 and not more:** the days measured then give 3.5 to 4.5 days a charge, in the middle of SC-003's 3 to 5, so a pump's swings stay inside it both ways.
- **An experienced mage is clearly slower than a pump now** (FR-006), at every play speed measured. No daily limit per mage is needed.
- **A reservoir worked by hand no longer beats a pump.** It stands between mages and pumps, which is the order the customer described.
- **The base mod can change its flow again.** Nothing in the altar can detect that. The US4 tests show it, so they run before every release, and the four numbers are scaled together.

For the tests: a randomly made test pawn can keep the base mod's mage vocation (`TM_ClassDiscipline`) after its traits are removed. `TestPawns` has to clear that too, or a psycaster also channels.

## Pump step spread (T066, 2026-12-25)

A throwaway probe (deleted) sampled `CompAetherPump.LastStepTransferred` every 15 ticks for a day in the game.

| Case | Median | 90th percentile |
|---|---|---|
| Standard pump | 0.2 | 0.35 |
| Medieval pump | 0.2 | 0.225 |
| Neolithic pump | 0.1375 | 0.1375 |
| Two standard pumps | 0.2 | 0.35 |
| Standard pump, air at about 0.56 density | 0.2 | 0.35 |

The median is the pump's own limit and did not move with layout or thin air. The upper figures include the other kinds of aether, which come and go. So the readout uses the median.
