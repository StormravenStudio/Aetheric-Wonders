# Test plan: Aether Portal (MVP)

For task T003 and every build run after it. The scenarios are in `Pickle/Features/`, written from [spec.md](spec.md) before any code.

| File | Story | Needs tasks.md phases | Scenarios (with outline rows) |
|---|---|---|---|
| `loads-cleanly.feature` | all | 2, then 3, 7, 8 | 7 |
| `us1-step-through.feature` | US1 | 3; surprises 4, 11 | 53 |
| `us2-clock-runs-out.feature` | US2, end of US1 | 3, 4 | 35 |
| `us3-build-and-tear-open.feature` | US3 | 3 to 5 | 20 |
| `us4-charging.feature` | US4 | 3 to 6 | 32 |
| `us5-elementals.feature` | US5 | 3, 4, 7; `@c13` 13 | 27 |
| `us6-ghost-thieves.feature` | US6 | 3, 4, 7, 8; `@phase13` 13 | 43 before phase 13, plus its new rows (`@t099`: 11) |
| `us7-make-it-safer.feature` | US7 | 3 to 9; FR-036 12; `@c12` 13 | 22 |
| `us8-set-to-taste.feature` | US8 | 3 to 10 | 29 |
| `looks.feature` | look check | each tagged `@phase3` to `@phase11` | 44 |

298 passed and 2 were skipped before phase 13 (tasks.md, run of 2026-12-28). Phase 13 adds scenarios to loads-cleanly, us6, us7, us8 and looks: run them with `-Filter @phase13`, or one part with `@c9`, `@c10`, `@c11`, `@c12`.

## Running

- Tags: `@royalty`, `@biotech`, `@ideology`, `@ce` need that DLC or mod; filter them out where it is missing. Everything else must pass with no DLC. `@slow` runs for game days. `@r6` marks the one scenario about the first opening also filling the first charge.
- **Slaves need Ideology**, so the slave round trip is its own `@ideology` scenario.
- **Allowed startup errors, all the base mod's own** (SC-007 is about errors from this mod; everything not listed here still fails):
  - (owner 2026-12-25) Without Ideology, one error for each of its speech sounds `TM_Speech_Ideoligious_Male` and `TM_Speech_Ideoligious_Female`. With Ideology, neither is allowed.
  - (confirmed by the QA Analyst against SC-007, 2026-12-27; owner told) With or without Ideology, at most two copies of the config error on its `TM_AetherConduit_Neolithic_Hidden`. Seen with the base mod 1.7.2.128, not at the last pass on 1.7.2.124. Its Def sets both `stuffCategories` and `constructEffect`; we may not patch it (FR-027). Remove this allowance when the base mod no longer logs it.
- **Combat Extended** runs on 1.7 (the owner has played with it). It needs its own mod list, hence `@ce`. Run `us5-*` and `us6-*` again in that setup: that is how US5-7 and US6-15 are covered in full. **[On hold: Combat Extended, owner 2026-12-25. Not tested, not passed. It replaces the "runs on 1.7" statement; `@ce` scenarios are also `@wip`.]**
- **No hand-made save:** the test code builds the master test save itself (see "Test map").
- **`@wip` on the surprises** (`@phase11` in us1 and looks): whoever builds T069 removes the tag from those scenarios and changes nothing else.
- **`@wip` in loads-cleanly:** the Def checks for phases 3, 7 and 8 are tagged `@wip`. Whoever builds the phase removes the tag from that scenario and changes nothing else.
- **Def names the tests expect:** `AW_PortalAltar`, `AW_PortalBack`, `AW_PortalDestination` (WorldObjectDef), `AW_Elementals`, `AW_GhostThief`, `AW_GhostThieves`. Only `AW_Elementals` comes from the documents (contracts/encounter-def.md).
- US4 is run in three parts, because an unattended command may last two hours at most: `-Filter @us4short` (22 scenarios, 25 runs, each under half a game day except the full reservoir at three quarters, about 17 minutes), `-Filter @us4longa` (5 scenarios, about 13 game days) and `-Filter @us4longb` (2 scenarios, about 18 game days). At the 214 ticks a second measured, the long parts take about 65 and 85 minutes.
- Look check: `-Filter @looks`. In a phase build, only the `@phaseN` tags up to that phase can pass.

## Coverage

"us1: US1-2" means the scenario in that file whose name starts with that number.

### Acceptance scenarios

| Spec | Test | Note |
|---|---|---|
| US1-1 | us1: US1-1 (2) | |
| US1-2 | us1: US1-2 (2) | slave only with Ideology |
| US1-3 | us1: US1-3 | loot is put in the pack on the far side by a step |
| US1-4 | us1: US1-4 | "until the portal closes": us2 closing scenarios |
| US1-5 | us1: US1-5, FR-013 | |
| US1-6 | us1: US1-6 (4), FR-012 | includes a prisoner carried by a drafted colonist (`@wip`, code review); vehicle: not covered, there are none without a vehicle mod. Quest lodger: not covered |
| US1-7 | **us2**: US1-7 | needs closing (phase 4) |
| US1-8 | us1: US1-8 (2) | |
| US1-9 | us1: US1-9 | "as if a caravan had stopped there": also manual M3 |
| US1-10 | us1: US1-10, FR-009; **us2**: US1-10 | "until the first has closed" needs phase 4 |
| US1-11 | us1: US1-11 | wording: manual M2 |
| US1-12 | us1: US1-12 | |
| US1-13 | us1: US1-13 (2) | the pick is sampled with weights set by the test; "each finished picture" means each weight above 0 |
| US1-14 | us1: US1-14 (2) | includes a saved name that is no longer in the list |
| US1-15 | us1: US1-15 | |
| US2-1 | us2: US2-1 | |
| US2-2 | us2: US2-2 (2) | |
| US2-3 | us2: US2-3 | |
| US2-4 | us2: US2-4 | sets out for home; arriving is the game's own caravan, manual M5 |
| US2-5 | us2: US2-5 (2) | |
| US2-6 | us2: US2-6; us1: SC-002 | |
| US2-7 | us2: US2-7 | |
| US2-8 | us2: US2-8 | |
| US2-9 | us2: US2-9 (2), FR-016 | |
| US3-1 | us3: US3-1, FR-001 | |
| US3-2 | us3: US3-2 | |
| US3-3 | us3: US3-3 (4) | ordered, by themselves, not without full mana, and with the switch off |
| US3-4 | us3: US3-4 (2) | `@royalty` |
| US3-5 | us3: US3-5 | |
| US3-6 | us3: US3-6 | |
| US3-7 | us3: US3-7 | |
| US3-8 | us3: US3-8 | |
| US3-9 | us3: US3-9 | "large amount": manual M7 |
| US4-1 | us4: US4-1 | |
| US4-2 | us4: US4-2 (2) | |
| US4-3 | us4: US4-3 (2) | |
| US4-4 | us4: US4-4 | |
| US4-5 | us4: US4-5 | |
| US4-6 | us4: US4-6 | fed through the intake, not through five real networks |
| US4-7 | us4: US4-7 | |
| US4-8 | us4: US4-8 (2) | |
| US4-9 | us4: US4-9 | |
| US4-10 to US4-12 | us4: US4-10, US4-11, US4-12 (2) | |
| US4-13 | us4: US4-13 (2) | `@royalty` |
| US4-14 | us4: US4-14 | mage and two pumps; a psycaster in the mix: us3 US3-4 only |
| US4-15 | us4: US4-15 (2) | the second: how much one full reservoir gives (`@wip`, T068) |
| US4-16 | us4: US4-16 (2) | |
| US5-1 to US5-4, US5-6 | us5: same numbers | |
| US5-5 (change C13) | us5: US5-5 (6 rows: both ends; closed early, time up, altar destroyed), downed, dead, FR-017 carried (2) | "the player is told": the closing message mentions that they vanished, and doesn't when nothing did |
| US5-8 | us5: US5-8 (2) | the elemental from elsewhere is put there by a step |
| US5-9 | us5: US5-9 (2) | |
| US5-10 | us5: US5-10 (2) | wording: manual M13 |
| FR-041, the XML setting | us5: FR-041 | switched off in memory |
| US5-7 | us5: US5-7 | `@ce`, plus the whole file in that setup |
| US6-1 to US6-14, US6-16 | us6: same numbers | |
| Review findings, T099 a to d, f | us6: T099a (5), T099b, T099c (2), T099d (2), T099f | `@t099`; (e) and (g): no scenario, see "Phase 13, Part E" |
| US6-6, FR-022 (which mage goes) | us6: US6-6 (3) | nearest; passed over without mana; two ghosts and two presses, and "already on the way". Downed, mental state, no path, other map: not covered |
| US6-17 to US6-19 | us6: same numbers | looks: `ghost-break-cloak-button`, `ghost-break-cloak-menu` |
| US6-15 | us6: US6-15 | `@ce`, plus the whole file in that setup |
| US6-20 | us6: US6-20 (4) | walls, rock, no door, closed door; the last through the real encounter |
| US6-21 | us6: US6-21 (11) | all nine aether walls and doors, an open one, and going outwards |
| US6-22 | us6: US6-22 (7) | game doors, aether doors, a forbidden one; walls stop it |
| US6-23 | us6: US6-23 (2) | grenade and suppressor; the ghost is stunned inside the wall so that it can't glide out first |
| US6-24 | us6: US6-24 (3) | in a wall, in rock, in a closed door (still there and closed) |
| C12 (how often, no upgrades) | us7: C12 (2) | simulated trips; rising with age and share of trips included |
| US6-25 | us6: US6-25 (3) | moving ghost, inside a wall, walled off |
| US6-26 | us6: US6-26 (10) | the colony's wealth is set by a step |
| US6-27 | us6: US6-27 (4), FR-040 | |
| US6-28 | us6: US6-28 (2) | |
| US8-11 | us8: US8-11 (3) | looks: `options-window-ghosts`, `-ghosts-off` |
| US8-12 | us8: US8-12 (4) | |
| US8-13 | us8: US8-13 | |
| US8-14 | us8: US8-14 (2) | "only what was changed is saved" (data-model): code review. A real restart: manual M10 |
| Loot shown in front of a ghost (customer's new look) | us6: US6-3 (3) | four directions; nothing when empty handed |
| US7-1 to US7-7 | us7: same numbers | US7-3 "clearly different" also by the look check |
| Upgrading while the portal is open (decided) | us7: the second US7-4 | odds use the step at each roll |
| US8-1 to US8-3 | us8: same numbers | |
| US8-4 | us8: US8-4 (2) | written to disk and read back; a real restart is manual M10 |
| US8-5, US8-6 | us8: same numbers | |
| US8-7 | us8: US8-7 (2) | nothing measured, and too few samples |
| US8-8 | us8: US8-8; us8: US8-8 US8-10 (real pump) | samples handed to the meter, except in the real run |
| US8-9 | us8: US8-9 | |
| US8-10 | us8: US8-10 (2), US8-8 US8-10 | only the real run shows that the measuring ignores the slider |
| FR-026a | us8: the FR-026a scenarios | range, what is not counted, own baselines, not saved, no readout; reservoirs left out: the real run. Skipped flow steps: not reproduced (the median covers them). Look: `options-window`, `options-window-pump-suggestion`. From the main menu: manual M11 |

### Edge cases

| Edge case | Test |
|---|---|
| No valid destination | us1: Edge (the finder is forced to find nothing). A real orbital colony: not covered (needs a DLC) |
| Altar destroyed, deconstructed, taken off the map | us2: Edge (3 rows) |
| Portal back attacked, moved, deconstructed | us1: Edge |
| On the way to the portal when it closes | us2: SC-002 Edge (going, returning, carrying) |
| Everyone away | us2: Edge |
| Colony lost or abandoned | us2: Edge (abandoned). "Lost" by every colonist dying at home: not covered |
| Arrival spot | us1: Edge (one real map per run; harsh maps: manual M3) |
| Animals that can't be led; modded animals | not covered (open question 5); modded animals manual M4 |
| Babies and small children | us1: Edge (2), `@biotech`; crying and giggling babies (2), `@biotech` |
| An adult in a mental state is still refused | us1: Edge |
| Ghost cut off: cloaked glides through, uncloaked waits | us6: the two "Edge - ... cut off from the portal" scenarios; US6-22 |
| Nothing free beyond an aether wall | us6: Edge (2: backed by rock, by wall). The last fallback, no free spot up to the goal: not covered |
| Cloaked ghost with nothing left to take, inside a wall | us6: Edge (see the report's ambiguity: wait or leave) |
| Goods in undiscovered places | us6: Edge |
| Order to a mage ends | us6: FR-022 (4) |
| Ghost loot dropped however it goes | us6: Edge SC-002, US6-8, US6-11 |
| Aether off with ghosts about | us6: Edge (2) |
| Both encounters at once | us6: Edge |
| Added to an existing save | us3: Edge (a copy of the master with every trace of this mod cut out) |
| Surprise with weight 0; all weights 0 | us1: US1-13 (2) |
| Saved surprise no longer in the list | us1: US1-14 (the unknown name) |

### Requirements not reached through a scenario above

| Spec | Test |
|---|---|
| FR-017 / SC-002 | us1 save and load before, during, after and mid-crossing; us2 closing mid-crossing, save and load after closing; us6 loot; us7 upgrade materials |
| FR-018 | us5: FR-018; us6: FR-018 |
| FR-019 (new encounter needs no portal change) | not covered: tests can't add XML. Code review |
| FR-027 | loads-cleanly: no patch on the base mod. No changed or copied files: code review |
| FR-029 | us4: `@fr029` (whole link lost). Single areas (mana, suppressors, elementals, aether) and a missing bridge DLL: manual, task T010 |
| FR-031 | us1: US1-13 to US1-15; looks: `altar-surprise-<name>`. Chance and list in XML, "no code to add a picture": code review. Puddle unchanged: manual M12 |
| FR-036 | us7: the FR-036 scenarios; looks: `altar-open-odds-step-0`, `-3` |
| T080 (puddle offers no Deconstruct) | us1: T080 |
| SC-001 | us1: US1-8 SC-001 |
| SC-003 | us4: US4-2, US4-3, SC-003, FR-006 (mage can finish; experienced mage and psycaster against a pump) |
| SC-004 | us2: US2-4, US2-6, losing the altar |
| SC-005 | us5: US5-6; us6: US6-13; us7: US7-4, US7-5 |
| SC-006 | us6: US6-2, US6-4 |
| SC-007 | loads-cleanly and "no errors were logged" in the scenarios. DLC and Combat Extended combinations: task T063. Warnings during play: check the run's log for this mod |
| SC-008 | manual M1 |

## Look states

The art starts as placeholders. Run these again after art rounds. The puddle gets softer clouds and a wispier gold rim (customer); its size and ripples stand. Only its footprint and that it is drawn are tested.

Ghosts (customer's new look): a hooded cloak with glowing eyes, no arms, a rounded inner body and a short wispy end, so that its tile is clear. Cloaked: very see-through purple with the darker body showing inside. Cloak broken: solid blue. Stolen loot floats in front of the ghost. Check all of this in the pictures.

| State | Screenshot names |
|---|---|
| Altar not opened | `altar-not-opened`, `-selected` |
| Charging | `altar-charging`, `-selected` |
| Nothing charging | `altar-nothing-charging`, `-selected` |
| Ready (step 0, closed) | `altar-ready`, `-selected` |
| Open (step 0) | `altar-open`, `-selected` |
| Open altar selected, with the odds on its card, steps 0 and 3 | `altar-open-odds-step-0`, `-3` |
| Open showing a surprise | `altar-surprise-Eye`, `-Backrooms`, `-Earth`, `-VoidPlanet`, `-BlockyWorld` |
| Unavailable | `altar-unavailable`, `-selected` |
| Colonists around the open altar (layering of crystals) | `altar-open-with-colonists` |
| Steps 1 to 3, closed and open | `altar-step-N-closed`, `altar-step-N-open` |
| Upgrade ordered | `altar-upgrade-ordered-selected` |
| Portal back on grass, sand, snow, stone, near and far | `portal-back-<ground>`, `-far` |
| Portal back selected with a colonist on it | `portal-back-selected-with-colonist` |
| Cloaked ghosts facing north, east, south, west, with and without loot (8 in one picture) | `ghosts-cloaked-four-directions` |
| Uncloaked ghosts, the same | `ghosts-uncloaked-four-directions` |
| A damaged, uncloaked ghost's inspect text | `ghost-uncloaked-selected` |
| Both ghost looks beside a person (size, tile clear) | `ghosts-both-beside-colonist` |
| Break cloak button on a selected cloaked ghost | `ghost-break-cloak-button` |
| Right-click menu on a cloaked ghost, mage selected | `ghost-break-cloak-menu` |
| Send-through window | `send-through-window` |
| Alert entry, opening message | `portal-alert`, `opening-message` |
| Low-time warning | `low-time-warning` |
| Close-early confirmation | `close-early-confirmation` |
| Options window | `options-window` |
| A cloaked ghost gliding through a wall | `ghost-gliding-through-wall` |
| A ghost just uncloaked beside an aether wall | `ghost-uncloaked-by-aether-wall` |
| Options window with the ghosts' options, and with ghosts off | `options-window-ghosts`, `-ghosts-off` |

Manual: ripples and other movement (M6); the "give up the animals" button on the world map (M5).

## Custom steps needed

Put them in `Pickle/Steps/` (T005, the master save steps T024). Rules from `_studio/templates/pickle-steps/README.md`: all game access on the main thread. Take the ready-made steps: the master save steps and `I save and reload the game` from RescueStatue's `MasterSaveSteps.cs` (with `MasterMap.cs`, `MasterBuild.cs`), `the game runs for {int} ticks` from ColonistNamePlates' `CommonSteps.cs`.

Built-in steps used: `the save {string} is loaded`, `mod {string} is loaded`, `mod {string} loads after {string}`, `no errors were logged`, `no warnings from mod {string}`, `def {string} exists`, `def {string} of type {string} exists`, `I move the camera to (x, z)`, `I zoom the camera to N cells`, `I select {string}`, `I take a screenshot {string}`, `I close all dialogs`. The camera, select and screenshot steps have not been tried in an unattended run with a save; if one fails off the main thread, replace it with a main-thread version.

### Conventions

- **home side** is the colony's map, **far side** the destination map. Both checks also accept nobody being half across: a pawn carried by someone counts where its carrier is.
- `everyone in {string}` takes names separated by commas. Names resolve across all maps and caravans.
- **The altar's progress** is the bar it is filling now (first opening if not opened, else charge), in percent. "set to 100 percent" on an opened altar makes it full.
- A step that places an altar replaces any altar already at that spot, and builds it through the game's own spawn.
- "the portal is opened" and "the portal is closed early" use the same code as the player's action (no confirmation), not a shortcut that sets fields.
- "I send ..." and "I order ..." go through the send-through window's own accept, so the real group job runs. "wait until they arrive" ticks the game, fails after a time limit, and lets the crossing flags settle.
- Every "the player was told" and "message" check reads letters and messages, and matches names and Keyed text, not English literals.

### Phase 2 (with loads-cleanly)

| Step | Must do or check |
|---|---|
| `no Harmony patch of Aetheric Wonders is on a method of the base mod or the mods it needs` | Go through Harmony's patched methods; none owned by this mod's instance may be in TorannMagic, JecsLite or RWoM Core assemblies |
| `no errors were logged while the game started, except the base mod's known ones` (until the code and the feature are changed, named `..., except the base mod's two missing speech sounds without Ideology`, and without the trough allowance) | Replaces the built-in `no errors were logged while the game started` and reads the same source (Pickle's `LogWatch.BootErrors` and `BootErrorTotal`). Allowed messages are matched on the whole message (ordinal). Always: at most **two** of `Config error in TM_AetherConduit_Neolithic_Hidden: madeFromStuff but has a defined constructEffect (which will always be overridden by stuff's construct animation).` (seen twice, identical, with the base mod 1.7.2.128). Only without Ideology (`ModsConfig.IdeologyActive` false): at most one each of `TM_Speech_Ideoligious_Male SubSound TM_Speech_Ideoligious_Male_0 has no resolvedGrains.` and `TM_Speech_Ideoligious_Female SubSound TM_Speech_Ideoligious_Female_0 has no resolvedGrains.` None has to be there. Any other error fails, a third copy of the trough error and a second copy of either speech error included. `BootErrors` holds only the first 50, so it also fails when `BootErrorTotal` is larger than the number of entries held. The failure message lists the errors that were not allowed and the total |

### Phase 3 (US1)

| Step | Must do or check |
|---|---|
| `the master test save {string} is up to date` | As in RescueStatue: build the master (see "Test map") when it is missing, its fingerprint, file hash, game version or mod list differ from the stamp, or the once-per-run trial load logs an error or a warning from this mod |
| `the loaded map matches the master test map definition` | Quiet the game again after the load and check the map against the definition; load errors and warnings from this mod fail here |
| `the master test save {string} was not changed` | File hash still equals the stamp's |
| `I load a copy of the master test save {string} with every trace of Aetheric Wonders removed` | Copy the master into the normal save list under a new name. Cut out this mod's game component(s), its entry in the save's mod lists (`modIds`, `modNames`, `modSteamIds`, same index) and any list entry naming one of its defs (stockpile and food filters, for example a ghost's corpse). Require that at least the game component was removed and that the text `AethericWonders`, `aethericwonders` or `AW_` no longer occurs. Load it, check the load's log, delete the copy |
| `the test colony is ready` | Pause, no queued incidents, storyteller quiet. Base mod aether on. Mod options and switches to defaults. From phase 11 the surprise chance is 0 until a step sets it, so that no other scenario or screenshot gets one by luck. **No encounter starts by itself in the real tick loop** (forced ones, the encounter clock and samples still work, and the options are not changed for this). Before phase 7 the last part does nothing. Must also work on the stripped copy |
| `a fully charged portal altar stands at ({int}, {int})` | Finished altar centred there, opened, full |
| `an opened portal altar stands at ({int}, {int})` | Opened, charge 0 |
| `a {word} named {string} stands at ({int}, {int})` | Generate and spawn. Kinds: `colonist`, `colony-animal` (tame, can be led, able to carry a pack), `slave`, `prisoner`, `guest`, `golem` (a golem of the base mod, colony owned), `mechanoid`, `wild-animal`, `baby`, `child`. A generated person has **no magic class and no psylink** (the base mod and the game can give them at random) until a step says so |
| `everyone in {string} is outfitted for the trip` | Give apparel, a held weapon (humanlike) and items in the pack (also animals). Remember each pawn's list |
| `everyone in {string} is placed on the far side` | Move directly beside the portal back, keeping gear, with no unload flag |
| `{string} is knocked down` | Downed, not dying, no injury that bleeds |
| `the portal is opened` | Real opening from the altar at (100, 100); waits for the long event |
| `the planet offers no valid destination` | Make the destination finder reject every tile, for this scenario only |
| `a second colony has a fully charged portal altar` | A second player settlement with its own map and altar |
| `the view is on the home side with nothing selected` | Current map home, selection empty, camera away from the portal |
| `{string} is ordered to switch on the portal` | The right-click option on the altar for that pawn; fails if the option is missing |
| `the game runs until the portal is open, at most {int} ticks` | Tick until a trip is open |
| `the game runs for {int} ticks` | Real ticks (`DoSingleTick`) |
| `I save and reload the game` | Save under a new name, load it, delete it; never the master |
| `I send {string} through to the far side and wait until they arrive` | From the altar |
| `I send {string} back home and wait until they arrive` | From the portal back |
| `I order {string} through from the altar` | Start the group, don't tick |
| `I order {string} to carry {string} home` | First pawn carries the second (downed) through the portal back |
| `the game runs until everyone in {string} is on the far side, at most {int} ticks` | |
| `the game runs until everyone in {string} is on the home side, at most {int} ticks` | |
| `{string} picks up {int} {string} on the far side` | Spawn beside the pawn and put into its pack |
| `I take a census of the colony` | Every colony pawn and golem named or placed by the scenario, and the total count of every item kind they wear, hold, carry, or that a step placed. Counted over all maps, holders, pawns in transit and caravans |
| `the census shows nothing lost and nothing duplicated` | Same pawns, each exactly once and alive; same item counts. Loot ghosts took through the portal would show as lost on purpose |
| `the altar's progress is set to {int} percent` | |
| `the altar's progress is between {int} and {int} percent` | Allow rounding of under half a percent |
| `the altar is full` | |
| `the altar reports the state {string}` | `not opened`, `charging`, `nothing charging`, `ready`, `open`, `unavailable`. Check the worked-out state; from phase 6 also that the inspect text has that state's line, and for `unavailable` a reason |
| `the portal is open` / `the portal is closed` | A trip is or isn't open |
| `a portal back stands on the far side` | |
| `the far side is a different place on the planet from the colony` | |
| `the portal cannot be switched on, and the altar says why` | No enabled right-click option; a reason is shown (option or inspect text) |
| `the second colony's portal cannot be switched on, and its altar says why` | Same, for the second altar |
| `everyone in {string} is on the far side` / `... is on the home side` | |
| `everyone in {string} is beside the portal back` / `... is beside the altar` | Within 6 cells, on a standable cell |
| `everyone in {string} is alive and unhurt` | No new injury since placed |
| `everyone in {string} still carries what they set out with` | At least the remembered apparel, weapon and pack items are on the pawn |
| `{string} can be sent through from the altar` / `{string} cannot be sent through from the altar` | Both the send-through window and the right-click option. "Cannot": not choosable, or disabled with a non-empty reason |
| `{int} sampled destinations are all unoccupied, on land, settleable and walkable home` | Uses the finder's sampling (T012) with a fixed seed; checks each tile with the game's own rules |
| `the sampled destinations include at least {int} kinds of land` | Biomes among that sample |
| `the open portal's destination is unoccupied, on land, settleable and walkable home` | The tile of the real trip |
| `the player was told why the portal did not open` | |
| `the far side is an ordinary map for its place, with its usual plants, animals and rock` | Biome matches the tile; plants, wild animals and rock or ore present where the biome has them |
| `the portal back is on dry open ground with a way to the map's edge` | Standable, no water, unroofed, reaches the edge |
| `everyone in {string} has a way to the far map's edge` | |
| `the portal back covers {int} by {int} cells and is drawn` | Def size and a graphic that isn't missing |
| `the portal back can be walked over` | Its cells are passable |
| `the portal back cannot be damaged, moved, claimed or deconstructed` | No hit points lost on damage, no designators or buttons for it |
| `the portal back is hit by a large explosion` | |
| `the opening message names the far side's kind of land and temperature` | Biome label and a temperature |
| `no colonist is on the far side` | |
| `the alert list shows the open portal` | |
| `I click the open portal's entry in the alert list` | The alert's own click |
| `the camera is on the portal back` | Far map current, camera on it |

For looks: `I select the portal altar`, `I select the portal back`, `I move the camera to the portal back` (switches map), `the ground around the portal back is {word}` (`grass`: soil with grass; `sand`; `snow`: snow cover; `stone`: rough stone; 12 cells around), `I open the send-through window at the altar`, `I open the opening message`.

For the carried prisoner (US1-6, from code review):

| Step | Must do or check |
|---|---|
| `{string} is drafted and carrying {string}` | Draft the first pawn and start it carrying the second (downed) in its hands, as the drafted carry order does; tick until it is carried, then the carrier stands still |
| `the altar's enter option for {string} is refused, and says why` | Build the real right-click menu on the altar for that selected pawn, as the game does for the player. The mod's or the game's enter option is there but disabled, with a reason in its label. No enabled option on the altar would send the pawn in. A missing option fails |
| `{string} takes the altar's enter option` | Same menu: the enter option is enabled; run its action |

### Phase 4 (US2)

| Step | Must do or check |
|---|---|
| `the portal has {float} days left` | Set the closing time |
| `the portal has between {float} and {float} days left` | |
| `the altar and the portal back show the same time left` | Both inspect texts state it, and the same |
| `{int} low-time warnings have been sent` | Count this trip's warning letters or messages |
| `the low-time warning points at {string}` | Its look target is that pawn |
| `the portal is closed early` | |
| `I choose to close the portal at the altar` | The altar's button |
| `a confirmation is open that names {string}` | |
| `I cancel the confirmation` / `I accept the confirmation` | |
| `no portal back stands on the far side` | Also true if the far map is gone |
| `nobody can cross from the altar` | No enter option, no send button |
| `the player was told that {string} are stranded` | All those names, comma separated |
| `the alert list does not show the open portal` | |
| `everyone in {string} forms a caravan on the far side and sets out for home` | Through the game's form-caravan action of that map, downed pawns included |
| `everyone in {string} is in a caravan heading for the colony` / `... is in a caravan` | |
| `the far map is gone` / `the far map is still there` | |
| `every colonist of the colony is placed on the far side` | Including the parked ones |
| `the portal back offers no way to close the portal` | |
| `the game is not over` | No game-over pending or shown |
| `I note the destination` / `the destination differs from the noted one` | |
| `I note the time left` / `the time left is the noted one` | Within 250 ticks of game time passed |
| `I note where everyone in {string} is` / `everyone in {string} is on the side noted` | |
| `everyone in {string} is placed {int} cells from the portal back` | |
| `I order {string} through from the portal back` | |
| `nobody is still trying to use the portal` | No enter, haul-to-portal or group jobs or lords left; nothing left to load |
| `the game runs until {string} is carrying {string}, at most {int} ticks` | |
| `the portal altar is destroyed` / `... is deconstructed` / `... is taken off the map` | |
| `the home colony is abandoned` | The game's abandon action on the home settlement |
| `{int} {string} are stored on the far side` | |
| `{string} is kept healthy` | Nothing but topping up needs |
| `a caravan from the colony reaches the far site and takes {string} away` | A caravan with one colonist enters the site and leaves with the animals |
| `I choose to give up the animals on the far site` | The world object's button |
| `the far site offers no way to give up the animals` | |

For looks: `everyone in {string} is placed on the portal back`.

### Phase 5 (US3)

| Step | Must do or check |
|---|---|
| `the research {string} is finished` / `the research {string} is not finished` | "finished" also finishes prerequisites |
| `the portal altar can be built from the Architect menu` / `... cannot be built ...` | The designator is visible and allowed |
| `the portal altar is listed with the base mod's buildings` | In the `TM_RWoM` category |
| `the only research the portal altar asks for is {string}` | |
| `the portal altar costs stone, at least one other material and building work` | |
| `nothing in the portal altar's cost needs Industrial research or later to make` | Follow each cost's recipes; obtainable without them (mined, grown, bought only does not count as a failure) |
| `a new portal altar stands at ({int}, {int})` | Finished, not opened |
| `a portal altar is built at ({int}, {int})` / `... is planned at ...` / `... is half built at ...` | Building, blueprint, frame |
| `placing a portal altar at ({int}, {int}) is refused with a reason` | The designator's acceptance report |
| `the altar's inspect text says what the first opening needs and how far along it is` | Says not opened, names mages (and psycasters with Royalty) and a progress figure |
| `{string} is a mage with full mana` | A base mod magic class; full mana, rested and fed; magic work enabled |
| `{string} is a psycaster with no meditation focus type` / `... with the usual meditation focus` | Psylink level 1; the first can use no focus type at all |
| `I note the altar's progress` | |
| `the altar's progress has risen` / `the altar's progress is unchanged` | |
| `I record the altar's rise as {string}` | Progress now minus noted |
| `the rise {string} is larger than the rise {string}` | |
| `everyone in {string} is ordered to channel at the altar` | The same job a player can order or the work giver gives; fails if refused |
| `everyone in {string} is ordered to meditate at the altar` | The right-click order |
| `the altar refuses to let {string} channel, and says why` | Disabled option with a reason |
| `everyone in {string} is interrupted and drafted` | |
| `the game runs until the altar is opened, at most {int} ticks` / `the altar is opened` | |
| `the player was told that the portal has torn open` | |
| `{string} does only the work {string}` | Work type names, comma separated; undrafted, not otherwise busy |
| `{string} is channelling` / `{string} is not channelling` | |
| `the game runs until {string} is channelling, at most {int} ticks` / `... is not channelling ...` | |
| `the mana of {string} is between {int} and {int} percent` / `the mana of {string} is set to {int} percent` | |
| `mage charging is switched {word} at the altar` | In phase 5 set the altar's saved field (`magesMayCharge`); from phase 6 go through the altar's control |
| `I load a copy of the master test save ...` | Listed under phase 3; first used here |

### Phase 6 (US4)

| Step | Must do or check |
|---|---|
| `{int} aether pumps are joined to the altar by conduits` | Make the total that number of standard pumps, powered, joined by standard conduits, unroofed, serving nothing else |
| `a stocked aether reservoir hangs on the same conduits` / `an empty aether reservoir hangs on the same conduits` | |
| `the reservoir on the conduits has gained aether` | |
| `a stocked aether reservoir stands right beside the altar` | Touching along an edge, default mode, no conduits |
| `a full aether reservoir stands right beside the altar` | The same, filled to its capacity of 1,500, and not topped up afterwards |
| `the conduits are removed` | Pumps stay, unconnected |
| `{int} units of {word} aether arrive at the altar through the pipes` | Through the intake the base mod calls; `pure`, `necrotic`, `wild`, `anima`, `void` |
| `the altar asks the pipes for no more aether` | |
| `the base mod's aether system is switched off` / `... on` | The base mod's own toggle. The setup step switches it on again |
| `the game runs until the altar is full, at most {int} days` / `filling the altar took between {float} and {float} days` | Days of game time since that wait began, the altar starting empty. The base mod skips flow steps while one is still being worked out, so tick in a way that lets them finish; report how many ran |
| `the rise {string} is at least {float} times the rise {string}` | |
| `the rise {string} is about {float} times the rise {string}` | Within 15 percent |
| `the rise {string} is about the rises {string} and {string} added up` | Within 15 percent |
| `the altar's inspect text shows the charge and the time left at the present flow` | |
| `I record the altar's time-left estimate as {string}` / `the estimate {string} is shorter than the estimate {string}` | |
| `the altar's inspect text names the ways to charge it` | |
| `the altar's inspect text names what is not working` | |
| `{string} is an experienced mage with full mana` | A base mod mage at the class's highest level, with its mana and mana regeneration upgrades |
| `the share that mages keep at the altar is set to {int} percent` / `the share that mages keep at the altar is {int} percent` | Set through the altar's control, and check |
| `mage charging is off at the altar` | Check; the switching step is listed under phase 5 |
| `{string} starts the game's own meditation {int} cells from the altar` | The vanilla meditation job, not the mod's |
| `the link to the base mod is treated as broken` | Make `BaseMod.Bridge` the `MissingBridge`; restore after the scenario |

### Phase 7 (US5)

| Step | Must do or check |
|---|---|
| `the {string} encounter happens at the {word} end` | `elementals` or `ghost thieves`; `home` or `far`. Through `EncounterScheduler.Force`; still honours `CanHappen`. Remember what arrived as "the newcomers" |
| `the newcomers are hostile elementals` / `the newcomers are a single lesser elemental` | |
| `the newcomers are beside the altar` / `... beside the portal back` | Within 8 cells |
| `an alert has arrived that points at the newcomers` | A letter whose look target is them |
| `the newcomers attack the colony` | An assault lord, and at least one is closing on or hurting a colonist or colony building |
| `the newcomers that were not killed are still there` | None has despawned by itself |
| `I sample {int} hourly rolls of {string} at {float} days open and upgrade step {int} as {string}` | Run the scheduler's own decision (switch, chance, `CanHappen`) that many times with a fixed seed, spawning nothing; count the starts |
| `the sample {string} is above {int}` / `the sample {string} is {int}` / `the sample {string} is larger than the sample {string}` | |
| `the odds of {string} at {float} days open are higher than at {float} days open` | `ChancePerRoll` |
| `the elementals chosen for {int} threat points are a single lesser one` / `... are stronger than those for {int} threat points` | Ask the worker for its choice without spawning; compare total combat power |
| `the encounter clock runs for {int} hours` | The scheduler's real hourly check that many times, with the trip's age advancing, without ticking the game and without closing the portal. Encounters really spawn |
| `something has come through` / `nothing has come through` / `nothing more has come through` | |
| `every two encounters were at least an hour apart` | From the start times of that run |
| `the {string} encounter is switched {word} in the options` | |
| `{string} is armed with a rifle and ammunition` | A gun usable with Combat Extended too (give its ammunition) |
| `the game runs until an elemental has been hurt by {string}, at most {int} ticks` / `... an elemental has hurt {string} ...` | Keep the colonist alive and fighting |

### Phase 8 (US6)

| Step | Must do or check |
|---|---|
| `{int} {string} are stored at ({int}, {int})` | On the ground, unforbidden |
| `there is nothing on the home side that ghosts may steal` | Remove all of it |
| `one of everything ghosts may steal lies around ({int}, {int})` | At least gold, silver, raw magicyte, a cut gem, jade, the raw resources mineable rock yields (steel, plasteel, uranium), a leather, a textile, each mana crystal, syrrium |
| `one of everything ghosts may never take lies around ({int}, {int})` | A component and an advanced component (mineable rock yields them, but they are manufactured), a gun, a melee weapon, apparel, a base mod scroll, a skill book, a book, base mod magic equipment and weapon, a base mod implant, a building |
| `the ghost {string} faces {word}` | `north`, `east`, `south`, `west`; keeps facing that way while held |
| `the ghost {string} shows {string} floating in front of it` / `the ghost {string} shows no loot` | Ask what the drawing code itself draws: that item, offset from the ghost towards the side it faces; or nothing |
| `nothing of what ghosts may never take has been moved` | |
| `{int} choices of loot by ghosts are all from the approved list` / `every kind of thing on the approved list was chosen at least once` | Use the ghost's own choosing, many times, without moving things; also nothing worn or held by a pawn. Check against the list written in the step, not the mod's own rules |
| `a ghost thief {string} stands at ({int}, {int})` | One cloaked ghost, with the trip's duty, named |
| `the newcomers are cloaked ghost thieves` / `each of the newcomers is heading for something ghosts may steal` | |
| `I note the speed of the ghost {string}` / `the ghost {string} moves at most {float} times as fast as noted` | |
| `the game runs until the ghost {string} carries loot, at most {int} ticks` / `the ghost {string} carries loot` | |
| `the ghost {string} is heading for the altar` | |
| `the game runs until the ghost {string} has left, at most {int} ticks` | Left through the portal |
| `the home side has no {string}` / `the home side still has its {int} {string}` | |
| `the player was told that ghosts took {string}` | |
| `the {string} encounter cannot happen at the far end` | |
| `no ghost thieves are on the map` | |
| `the ghost {string} is hit {int} times with {string} damage` | Real damage of that DamageDef; `Bomb` by explosion |
| `the ghost {string} has taken no damage` / `... has taken damage` | |
| `the ghost {string} still has its cloak` / `the ghost {string} has lost its cloak` | |
| `the cloak of {string} is broken` / `the cloak of {string} is left whole` | Break through the ghost's own method; "left whole" does nothing |
| `a {word} aether silence grenade goes off beside the ghost {string}` / `a {word} aether silence grenade goes off {int} cells from the ghost {string}` | The base mod's `necrotic` or `void` grenade projectile really detonating |
| `a working aether field suppressor is put up beside the ghost {string}` / `an unpowered ... ` / `the field suppressor is removed` | The base mod's standard one |
| `I order {string} to break the cloak of {string}` | Right-click the ghost with that mage selected and take the enabled Break cloak line |
| `I press the Break cloak button of the ghost {string}` | The ghost's gizmo: there and enabled, then run its action |
| `{string} is on the way to break the cloak of {string}` / `{string} is not breaking any cloak` | The pawn's current job is Break cloak on that ghost / is not Break cloak |
| `the ghost {string} has a greyed out Break cloak button that says why` / `the ghost {string} has no Break cloak button` | Gizmo there, disabled, with a reason / no such gizmo |
| `{string} has no Break cloak button of their own` | No such gizmo on the pawn |
| `right-clicking the ghost {string} with {string} selected offers Break cloak greyed out, with a reason` / `... shows no Break cloak line` | The game's right-click menu: a disabled Break cloak line with more text than the label / no line with that label |
| `I open the right-click menu of the ghost {string} with {string} selected` | Look: select the pawn and leave that menu open on screen |
| `the game runs until the ghost {string} has lost its cloak, at most {int} ticks` | |
| `{string} stayed at least {int} cells away from the ghost {string}` | No longer used since change C10 (there is no cast) |
| `{string} starts {word}` / `{string} has a mental break` | us1: put a baby into the game's `crying` or `giggling` state; put an adult into a sad wander. Require the pawn is then in a mental state |
| `{string} is drafted and free to fire` / `a powered turret stands at ({int}, {int})` | Fire at will; turret with power and fuel |
| `the ghost {string} is held where it is` | Stays put but remains a normal target (not stunned in a way that stops others targeting it) |
| `nobody has shot at the ghost {string}` / `{string} has shot at the ghost {string}` / `the turret has shot at the ghost {string}` | Record shots by target during ticks |
| `I order {string} to shoot the ghost {string}` | A player's attack order |
| `{string} is ordered to attack the ghost {string} with fists` | |
| `the ghost {string} is still on the map and on its feet` | |
| `it takes more damage to stop the ghost {string} than to kill a person` | Same damage repeated on a test person and on a second ghost; compare totals |
| `I note how the ghost {string} is drawn` / `the ghost {string} is drawn differently from what was noted` | The graphic actually resolved |
| `the ghost {string} is damaged until it gives up` | |
| `the ghost {string} is gone` / `the loot of {string} lies where it stood, usable` | Same kind and count, on or next to its last cell, undamaged |
| `the ghost {string} is walled in` / `the altar is sealed off by walls` | |
| `no ghost has attacked anyone or damaged anything` | Record attacks and damage caused by ghosts during ticks |
| `the ghost {string} is killed outright` / `the ghost {string} is removed from the game` | Kill; despawn and destroy |

Also: `the ghost {string} is given {int} {string} as loot` (into its inventory, as if it had picked it up; used by us6 and looks), and for looks `I select the ghost {string}`.

### Phase 9 (US7)

| Step | Must do or check |
|---|---|
| `all the materials for the next upgrade lie beside the altar` | |
| `I order the altar's next upgrade` / `I cancel the altar's upgrade` | The altar's buttons |
| `the game runs until the altar is at upgrade step {int}, at most {int} ticks` | |
| `the game runs until the altar holds all the materials for the upgrade, at most {int} ticks` | |
| `the altar has used up exactly that upgrade's materials, and none of those laid out were lost or duplicated` | Replaces `the materials for that upgrade have been used up`; see Part E below |
| `each of the three upgrades costs more than the one before` | Market value of the materials, strictly rising |
| `upgrade {int} needs unrefined magicyte and no aether crystals` / `upgrade {int} needs aether crystals` | |
| `the altar is set to upgrade step {int}` / `the altar is at upgrade step {int}` | |
| `the altar shows {int} floating crystals` | Ask the list the drawing code itself uses |
| `the altar is drawn with the brighter glow` / `the altar is not drawn with the brighter glow` | Same |
| `the sample {string} is at most {int} percent of the sample {string}` | |
| `the encounter clock uses upgrade step {int}` | The context the scheduler builds for the open trip |
| `the altar offers no further upgrade` | |

### Phase 10 (US8)

| Step | Must do or check |
|---|---|
| `I open the mod options` | The mod's own settings window |
| `the mod options show the cooldown at {int} days` / `... the time open at {int} days` / `the mod options show the {string} switch on` | What the window shows |
| `the cooldown option is set to {int} days` / `the time open option is set to {int} days` | |
| `the cooldown option is {int} days` / `the time open option is {int} days` | |
| `the {string} encounter is {word} in the options` | `on` or `off` (check) |
| `the mod options are saved and read back from disk` | Write, discard the values in memory, read |
| `I press the back to defaults button in the mod options` | |
| `the pump meter records {int} samples of {float} from {string}` | Hand that many samples for that pump def to the method the real sampling uses, so that its own rules apply: pump active, air density 1 |
| `... from {string} in air of density {float}` / `... from {string} while it is switched off` | The same with that density, or with the pump not active |
| `the mod options read {string}` | A text the window drew contains it |
| `the mod options read a strength of {int} percent and suggest {int} percent` | The window drew both figures and the "Use suggested" button |
| `the mod options suggest no setting` | No "Use suggested" button and no suggested percentage was drawn |
| `I press the use suggested button in the mod options` | Press it as the back to defaults step does |
| `a full aether reservoir hangs on the same conduits and is kept full` | A reservoir holding 1,500 on the conduits, topped up in the tick upkeep |

### Phase 11 (surprises, T069)

Changes to the chance and weights are in memory only, last through a save and reload, and are put back to the shipped values after the scenario, also when it fails.

| Step | Must do or check |
|---|---|
| `the surprise chance is set to {float} with weights {string}` | Set `surpriseChance` and each named entry's `weight` (`"Eye 3, Earth 1"`); entries not named get 0. Fails on a name not in the list |
| `the surprise list holds {string}, each with a picture` | Each name is in the altar Def's `surprises`, with a graphic that isn't missing |
| `I sample {int} surprise picks as {string}` | Call the method a new trip uses to pick, that many times, under a fixed seed; opens nothing |
| `the surprise sample {string} has a surprise in between {float} and {float} percent of picks` | Share of picks that were not the black hole, ends included |
| `the surprise sample {string} has {string} in between {float} and {float} percent of picks` | Share of all picks that were that name, ends included |
| `the altar shows the surprise {string}` | Ask what the drawing code itself draws for the altar at (100, 100): that entry's picture, above the black hole |
| `the altar shows no surprise` | The drawing code draws no surprise picture; with a portal open it draws the black hole |
| `the open trip's saved surprise is changed to {string}` | Write the name straight into the trip's `surprise`, without checking it |
| `the open portal is changed to the surprise {string}` | Through the same code as the debug action, whatever the weight |

### Phase 13 (changes C9 to C12)

"Solid" means a cell a pawn can't stand in (a wall, rock). "Free" means walkable, discovered and not a door. Every rectangle includes both corners. Building steps spawn finished buildings, with default stuff where needed and the player's faction only where the Def can have one (rock can't). The recorder notes each ghost's cell, cloak and door openings after every tick, and is cleared between scenarios.

| Step | Must do or check |
|---|---|
| `a closed room of {string} stands from ({int}, {int}) to ({int}, {int})` | That building on every edge cell of the rectangle |
| `a solid block of {string} stands from ({int}, {int}) to ({int}, {int})` | That building on every cell |
| `a {string} is set in the wall at ({int}, {int})` | Replace the wall there with that door, turned to fit; no power needed |
| `the door at ({int}, {int}) is standing open` / `... is forbidden` | Held open and really open / forbidden by the player |
| `the door at ({int}, {int}) has been opened` / `no door has been opened` | From what was recorded over the ticks, not only its state now |
| `nothing built for the test has been damaged or destroyed` | Everything the building steps placed: there, at full hit points |
| `what was built from ({int}, {int}) to ({int}, {int}) is taken down` | Destroy the buildings in the rectangle, also those of `the ghost {string} is walled in` |
| `the cells from ({int}, {int}) to ({int}, {int}) are undiscovered` | Fog them |
| `the ghost {string} has been on the cell ({int}, {int})` | Recorded |
| `every cell the ghost {string} has been on is in row {int}` | Recorded |
| `the ghost {string} has never been inside something solid with its cloak broken` | Recorded after every tick. A closed door the ghost is walking through is not solid |
| `the ghost {string} is inside something solid` | Now |
| `the ghost {string} stands inside the walls from ({int}, {int}) to ({int}, {int})` | On a cell within the edge |
| `the ghost {string} stands on a free cell within {int} cells of ({int}, {int})` | |
| `the ghost {string} is gone or stands on a free cell` | |
| `the game runs until the ghost {string} is on the cell ({int}, {int}), at most {int} ticks` | Stops on the first tick it is there |
| `the game runs at speed {int} until the ghost {string} is on the cell ({int}, {int}), at most {int} ticks` / `... has lost its cloak, at most {int} ticks` | Really unpaused (1 Normal, 2 Fast, 3 Superfast) with frames drawn; pauses when it happens. Ticks run while paused leave the drawn position behind |
| `the game runs at speed {int} for {int} ticks` | The same, for that long |
| `the ghost {string} is drawn within {float} cells of where it is` | Drawn position against the centre of its cell |
| `the ghost {string} is stunned where it is` | Stunned for 3000 ticks by the game's own stunner; no new job, position kept |
| `I note where the ghost {string} is` / `the ghost {string} is where it was noted` | Its cell, also after a load |
| `{string} was next to the ghost {string} when the cloak broke` | Within one cell (diagonal too) at that moment, and the ghost's cell not solid |
| `the cloak of {string} broke as soon as {string} stood next to it` | The first tick with the two touching is the tick of the break, or the one before |
| `{string} is within {int} cells of the ghost {string}` | |
| `the colony's wealth is taken to be {int}` | The home map's wealth total reads exactly this until the scenario ends; no recount |
| `{int} newcomers have come through` | Exactly that many from the last forced encounter |
| `a single stack of {int} {string} lies at ({int}, {int})` | One stack, also above the stack limit, unforbidden; counted by the census |
| `the stack at ({int}, {int}) holds {int} {string} less what the ghost {string} carries` | |
| `the ghost {string} is heading for the stack at ({int}, {int})` | Its target is that stack |
| `the ghost {string} carries {int} {string}` | Exactly |
| `the ghosts together carry at most {int} {string}` | All ghosts on the home map |
| `the loot of the ghost {string} is worth at most {int} silver and at least {int} silver less one item` | Count times one item's market value |
| `the value the ghost {string} takes is between {int} and {int} silver` | Its picked `lootValue` |
| `the value the ghost {string} takes is set to {int} silver` | Overwrite it, before it picks anything up |
| `I note the value the ghost {string} takes` / `the value the ghost {string} takes is the noted one` | |
| `{int} ghosts arriving pick values between {int} and {int} silver, not all the same` | Spawn that many as the encounter does, check, remove them |
| `the number of ghosts from a colony wealth of {int} is set to {int}` / `... is {int}` | The setting for the step that starts at that wealth |
| `the option for what one ghost takes is set to {int} to {int} silver` / `what one ghost takes is {int} to {int} silver in the options` | |
| `the mod options show {int} ghosts from a colony wealth of {int}` | What the window draws |
| `the mod options show what one ghost takes as {int} to {int} silver` | What the window draws |
| `the mod options offer each number of ghosts from {int} to {int}` / `... offer what one ghost takes from {int} to {int} silver` | The widgets' own limits |
| `the mod options show no ghost numbers and no loot range` | None of those widgets or texts was drawn |
| `I set the lowest value one ghost takes to {int} silver in the mod options` | Through the window's own widget, as a player drags it |
| `the lowest value one ghost takes is not above the highest` | |
| `I scroll the mod options to the ghosts' options` | So that all of them are on screen; does nothing if the window doesn't scroll |
| `the door at ({int}, {int}) is closed` | There is a door in that cell and it is not open, now (also right after a load, before any tick) |
| `the {string} encounter over {int} simulated three-day trips of hourly rolls starts on {float} to {float} percent of days, rising from day to day, and in {float} to {float} percent of trips` | For the open trip at upgrade step 0, under a fixed seed, roll `EncounterScheduler.Roll` for each hour 1 to 71 of the portal's age (age = hour / 24), as the odds step in `OddsSteps.cs` does; ask nothing of the card's calculation. Days are hours 1 to 24, 25 to 48 and 49 to 71; count for each day the trips with at least one start in it, whatever happened on earlier days. Check: the mean of the three daily shares is within the first range, each day's share is higher than the day before, and the share of trips with any start is within the second. Ranges include their ends. The failure message gives all four shares. Allow up to 600 seconds |

`nothing built for the test has been damaged or destroyed` must also work after `I save and reload the game`: the loaded things are new objects, so remember each by Def and cell, not by reference, and find it again on the current map.

Also change the existing step `the mod options are saved and read back from disk`: it copies only the older settings back, so it must take over the ghost numbers and the range too.

### Phase 13, Part E and the first review (C13, T097 to T100)

"The newcomers" are judged by the maps' own lists, by ID, because after a load old objects still read as spawned.

| Step | Must do or check |
|---|---|
| `I note what lies by the newcomers` | Remember where each newcomer is now (refreshed by ID), and the ID of every item, corpse, building and pawn on every map, carried and held ones too |
| `the newcomers have vanished and left nothing behind` | Needs the note. Each newcomer: not spawned or held on any map, not dead, no corpse of it anywhere. And no item, corpse or building that was not noted lies within 10 cells of where one stood |
| `the message that the portal closed says that the elementals vanished with it` | The newest letter labelled `AW_PortalClosedLabel` (stranded or not) contains "vanish", any case |
| `the message that the portal closed says nothing about anything vanishing` | That letter exists and does not contain "vanish" |
| `the alert about the newcomers says that they are tethered to the portal and vanish when it closes` | The letter pointing at them contains "tether", "vanish" and "close", any case |
| `the newcomers are knocked down` | Each downed and not dead, as `{string} is knocked down` does |
| `the newcomers are killed` | Kill each. Require that each leaves a corpse on its map (a setup failure if the base mod's elementals leave none); remember the corpses |
| `the bodies of the newcomers are still there` | Those corpses are still spawned |
| `an elemental {string} that did not come through the portal stands at ({int}, {int})` | On the home map: generate a lesser elemental of the elemental faction and spawn it, not through any encounter; remember it by name |
| `the elemental {string} is still there` | Spawned on the home map, or dead with its corpse there |
| `each of the newcomers is given {int} {string} to carry in its {word}` | `hands`: the carry tracker; `pack`: the inventory. Require that it took it |
| `{int} {string} lie on the ground at home, free to use` | That many spawned on the home map, not forbidden, not in anyone's hands or pack |
| `the elementals are set not to be tethered to the portal` | Set `tethered` to false in the elementals' `HostilePawnsProperties` in memory; put back after the scenario, also when it fails |
| `the ghost {string} carries nothing` | Its loot is null |
| `the cloak of {string} broke at least {int} cells from ({int}, {int})` | Where the ghost was at the break (recorded). Proves the break was mid-way |
| `from the break of its cloak on, the ghost {string} has never moved more than one cell at a time` | Recorder: from the position at the moment of the break, after every tick the ghost is at most 1 cell (diagonal too) from where it was after the tick before. Require a break was recorded. The failure names the tick and both cells |
| `the blast of an aether silence grenade hits the ghost {string}` | `GenExplosion` with damage `TM_AetherSilenceBlast`, small radius, on the ghost's cell; tick until the cloak is gone (at most 30 ticks; require), then one more tick. The recorder counts it as a silencing, as for a real grenade. The test does not depend on where a thrown grenade lands while the ghost moves |
| `what the ghost {string} dropped lies in a discovered place, free to use` | At least the dropped count of that kind lies on the home map on discovered cells, not forbidden |
| `the ghost {string} carries more than one stack of {string}` | Its loot's count is above the Def's stack limit |
| `what the ghost {string} dropped lies in several pieces, every one free to use` | Stacks of that kind within 6 cells of the drop cell: two or more, none forbidden, together exactly the dropped count |

**`the altar has used up exactly that upgrade's materials, ...`** counts only what was laid out and what the altar took, so that something brought in from outside (seen: a "New Year's Ship" from another mod, which seems to go by the real date) doesn't matter. From `all the materials for the next upgrade lie beside the altar` on, follow the laid-out stacks and every piece split from them (`Thing.SplitOff`, `TryAbsorbStack`), and watch the altar's held materials every tick. Check, for each kind: (1) the most the altar held is exactly the upgrade's cost, and it holds nothing now; (2) laid out stacks that are left, plus those that went into the altar, add up to what was laid out, plus whatever they absorbed from elsewhere; (3) no stack of the kind was made (`ThingMaker.MakeThing`, not by a split) from code in the mod's own assemblies, so a refund or copy of ours still fails. Patches on the game and our mod only, taken off after the scenario.

**Nothing stays selected between scenarios.** Add an `[AfterScenario]` hook to the steps (on the main thread): if a game is running, close any open float menu and `Find.Selector.ClearSelection()`. Without it, the Break cloak button of a ghost left selected is worked out while the next save replaces the map (failed "Look - the right-click menu on a cloaked ghost with a mage selected").

**Other counts with the same weakness.** The censuses (us1, us2, us6, us7 FR-017), `the home side has no {string}` / `still has its {int}` and `there is nothing on the home side that ghosts may steal` all assume that nothing arrives from outside. An event that brings silver, steel, cloth or magicyte during such a run would fail them, or give ghosts something extra to take. None has failed this way so far. If one does, find which mod sends the ship and hold it off in the test colony.

**Review findings with no scenario.** (e), an order saved during the old cast: it needs a save from the earlier build with a cast under way, which the tests can't make; code review. (g), work not done every frame or tick: performance only, nothing a player sees; code review.

## Test map (the master test save)

Nobody makes a save by hand. As in RescueStatue (`Pickle/Steps/MasterMap.cs`, `MasterBuild.cs`, `MasterSaveSteps.cs`), the test code defines one map, builds it once into `Pickle/Fixtures/aw-colony.rws`, stamps it in `aw-colony.fingerprint.txt`, loads it for every scenario and never saves over it. Every Background:

```
Given the master test save "aw-colony" is up to date
And the save "aw-colony" is loaded
And the loaded map matches the master test map definition
And the test colony is ready
```

### The definition (`MasterMap`)

| Item | Value |
|---|---|
| Name, definition version | `aw-colony`, 1. Bump the version when the build code changes in a way these values don't show |
| World seed | 20261224, applied to the generated world and checked, as in RescueStatue |
| Planet | Coverage 0.3, other settings as the game's quick test. It must give walkable land with several biomes around the home tile |
| Home tile | The first surface tile in index order that is temperate forest, flat or small hills, **not coastal**, allows a new settlement, and from which caravans can reach settleable tiles of at least 3 biomes. The last two rules keep it off an island |
| Map size, season | 200 by 200, summer |
| Start | Crashlanded quick test with that seed; run until the colonists have landed |
| Storyteller | No incidents (storyteller comps and incident queue cleared) |
| Cleared field | (60,60) to (160,140): concrete, unroofed, unfogged, nothing on it. Scenarios place things between x 70 and 150, z 88 and 115 |
| Pen | (10,10) to (30,30), cleared. Every starting colonist drafted in it, one per cell |
| Starting colonists | No magic class and no psylink (remove any given at random), so that they never channel and never count as mages |
| Other pawns | No colony animals, no pawns of other factions, no wildlife |
| Items | None anywhere on the map, so that ghosts and the census see only what a scenario places |
| Base mod | Its aether system on |
| Research | Only what the start gives; `TM_MagicCircle` and `TM_ManaStorage` not finished |
| Altar, portal | Not in the master; scenarios place them |
| Game | Paused |

### DLC and Combat Extended sets

One definition and one file name for every mod set: no separate masters. As in RescueStatue, the fingerprint is the hash of the definition only, and the stamp keeps the game version and the active mod list (which includes the DLCs and Combat Extended) next to it. When either differs from the running game, the master is rebuilt for that set. The price is one rebuild each time the runs switch between setups. The build code must therefore work with no DLC, with every DLC (Ideology needs a primary ideoligion) and with Combat Extended.

### The existing-save check

The master is built with this mod active, so it does not by itself show that the mod can be added to a colony. The us3 Edge scenario does, by loading a temporary copy with the mod cut out of the file. It relies on the master holding nothing of this mod but its game component and mod-list entry (no building, research, world object or faction). The step fails if any trace remains, so a later change that puts more into a fresh colony shows up there. If cutting it out proves unworkable, the fallback is a manual check: take a colony saved without the mod, enable the mod, load, then build and use the altar.

## Manual checks (RimWorld 1.7, in player language)

- **M1** Select the altar at each point: new, half opened, charging, not charging, ready. Without reading anything else, can you tell what it needs next?
- **M2** Open a portal and read the message. Does it tell you clearly what the land is and how warm or cold it is, so that you can decide whether to go?
- **M3** Open portals until you get a mountain, a desert and a cold place. Each time: does it look like a normal place, and is the puddle easy to spot and not stuck in rock or water?
- **M4** If you have a mod with extra animals, tame one and take it through and back.
- **M5** Let a portal close with someone still there, form a caravan and wait until it gets home. Then do it with only an animal left and look for the button to give it up on the world map.
- **M6** Watch the open portal and the puddle for a while: do the ripples and glow move nicely, and can you walk colonists over the puddle without it looking odd?
- **M7** Build an altar the normal way in a new colony. Does it feel like a big project?
- **M8** Charge with one mage, then with a reservoir beside the altar, then with a pump, at normal and at top game speed. Do the times feel right, and does top speed make it slower in game days?
- **M9** Let ghosts and elementals come on their own over several trips. Is it fair, and is a new colony able to cope?
- **M10** Change the options, quit the game, start it again: are they still set?
- **M11** Open the mod options from the main menu, with no game loaded: they say "No pump measured yet", the slider works and there is no error.
- **M12** With a surprise showing in the altar, go through: the puddle on the far side looks as usual, and no message or text hints that anything is different. Then use the debug action "Portal: show a surprise" on the open portal: it shows the picture you chose. With no portal open it says so.
- **M13** Open a portal and let elementals come. Does the alert tell you, in plain words, that closing the portal gets rid of them? Close it while they are attacking: are they simply gone, with nothing left lying about, and does the closing message say so?

## Decided

- The first opening also fills the first charge.
- Ghosts take the raw resources that mineable rock yields. Components and other manufactured things are never stolen.
- "Really rare": no more than a quarter of the rate without upgrades.
- A new colony gets exactly one lesser elemental.
- "Animals that can't be led" means whatever the game's own rules won't let a group take through a portal. No automated test.
- Mages do the first opening by themselves too, under the same rules and the same switch.
- Camp raids after closing stay, and are mentioned in the playtest instructions.
- Upgrades can be ordered and built while the portal is open; each roll uses the altar's step at that moment.
- Stolen loot floats in front of the ghost.
- Psycasters give 0.0144 units a tick, and 1.0 of mana gives 520 units, against a full charge of 3,400 (the altar's numbers follow the base mod's pump). FR-006 is checked over days with normal needs.
- One pump, no flow step skipped: 895 to 976 units in the days measured, never under the 800 that are pure mana. US4-2's one day is 23 to 34 percent. The us4 pump scenarios run every flow step, and their `@timeout` values allow for 100 ticks a second.
- A strong mage against a pump is measured in T036 and tested in us4.
- The debug action for closing belongs to T025.
- No hand-made save; Combat Extended runs on 1.7.

## Still open

- **PRD against spec:** PRD sections 5.1, 5.6 and 5.8 still say Aether engineering, crystals for every upgrade and the earlier looks. The spec wins, and the tests follow it.
