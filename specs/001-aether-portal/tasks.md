# Tasks: Aether Portal (MVP)

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Required (constitution VIII). The QA Analyst writes all scenarios from the spec before any code, as `Pickle/Features/us<N>-*.feature`. During the build, only the scenarios of the phase just built are run, plus `loads-cleanly`.

**Format**: `[ID] [P?] [Story?] Description`. **[P]** = different files and nothing unfinished it depends on.

**Paths**: `Main/` below stands for `Source/AethericWonders/`, and `Bridge/` for `Source/AethericWonders.Bridge/`.

**Handing out work**: each phase is one or more developer calls of at most 5 tasks, in ID order. "Lead" marks tasks that the Lead Developer does or hands to another agent. The developer never runs the game.

---

## Phase 1: Setup

**Purpose**: Projects that build, a test setup, and tests to build against.

- [x] T001 Create `Source/AethericWonders.slnx`, `Main/AethericWonders.csproj` and `Bridge/AethericWonders.Bridge.csproj`: both `net10.0`, output to `Assemblies/`, nothing but our two DLLs copied. Only the bridge references `TorannMagic.dll`, from the local install through a property that can be overridden. Publish step to the game's `Mods/` folder, as in the studio's other 1.7 mods
- [x] T002 [P] Create `Main/Core/AethericWondersMod.cs` (mod class, one Harmony instance, patches applied one by one, a failure logged once) and `Main/Core/LogOnce.cs`
- [x] T003 [P] Lead: write the Pickle scenarios, look states and manual checks from the spec (QA Analyst) in `Pickle/Features/`, including `loads-cleanly.feature` and `looks.feature`. Coverage, the test steps each phase must deliver and the manual checks are in [test-plan.md](test-plan.md)
- [x] T004 [P] Lead: build the isolated test setup with the base mod, the mods it needs, Pickle and RimLogging (Environment Engineer), and a second one with Combat Extended. Record what Combat Extended logs by itself on 1.7 in `specs/001-aether-portal/research.md`, R10
- [x] T005 Create the step project `Pickle/Steps/AethericWonders.Steps.csproj` with a main-thread helper, building to `Pickle/Assemblies/`, following the studio's step template

---

## Phase 2: Foundation

**Purpose**: What every story needs. No story can start before this is done.

- [x] T006 Create `Main/BaseMod/IBaseModBridge.cs`, `BaseMod.cs` and `MissingBridge.cs` as in `contracts/bridge.md`
- [x] T007 Implement `Bridge/BaseModBridge.cs`: startup check per area, each base mod call in its own method that isn't inlined, a failure logged once and the area marked unavailable (`contracts/bridge.md`, Rules)
- [x] T008 [P] Create `Main/Core/AethericWondersSettings.cs` with the cooldown and time open (ranges and defaults: `data-model.md`, Mod settings), without a settings window yet
- [x] T009 [P] Create `Main/Portal/Buildings/PortalAltarExtension.cs`, the Def extension with every balance number of the altar (`data-model.md`, Numbers for balancing)
- [x] T010 Lead: run `loads-cleanly` with the bridge, and once with the bridge DLL taken away. Both must start without errors of ours. Record the result in `specs/001-aether-portal/research.md`

**Checkpoint**: the mod loads with and without the bridge.

---

## Phase 3: User Story 1 - Step through and come home (P1)

**Goal**: A full round trip.

**Independent Test**: With an altar set to opened and full by a debug action, a colonist, a slave and an animal go there and back with what they carry.

- [x] T011 [US1] Create `Main/Portal/Trip/PortalTrip.cs` and `GameComponent_Portal.cs`: one open trip, saved fields and lifecycle as in `data-model.md` (`Trip.openedTick`, `Trip.closesTick`, `Trip.warned`, `Trip.lastEncounterTick`), and a check every 250 ticks that the altar and both maps still exist
- [x] T012 [P] [US1] Create `Main/Portal/Trip/DestinationFinder.cs` for the tile and the arrival spot (research R3), with a method that samples many tiles for SC-001
- [x] T013 [P] [US1] Create `Main/Portal/Trip/PortalDestination.cs` and `Defs/Portal/WorldObjects_Portal.xml` (research R2; `data-model.md`, `Destination.tripOpen`): keeps the map while the trip is open
- [x] T014 [P] [US1] Create `Main/Portal/Trip/TravellerRules.cs`, with a reason for every refusal (`data-model.md`, Who can travel)
- [x] T015 [US1] Create `Main/Portal/Buildings/Building_PortalEnd.cs` (shared `MapPortal` base) and `Building_PortalBack.cs`: the overrides in research R1, the unload flag cleared on the far side, late deliveries kept on their own side
- [x] T016 [US1] Create `Main/Portal/Buildings/Building_PortalAltar.cs`: saved `opened` and `charge` (`data-model.md`, `Portal altar.opened`, `Portal altar.charge`), states, and closing the trip when it leaves the map
- [x] T017 [US1] Create `Defs/Portal/Buildings_Portal.xml` with both buildings, placeholder textures in `Textures/AethericWonders/Portal/`, and labels that never say just "portal"
- [x] T018 [US1] Implement opening in `GameComponent_Portal.cs`: long event, map, portal back, charge used, letter with the land and temperature, everything undone if a part fails, a reason when there is no destination
- [x] T019 [US1] Create the switch-on job in `Main/Portal/Trip/JobDriver_SwitchOnPortal.cs` and `Defs/Portal/Jobs_Portal.xml`, with its right-click option for any colonist who can reach the altar
- [x] T020 [US1] Create `Main/Portal/UI/Dialog_SendThroughPortal.cs`, using `TravellerRules`, and swap it in for the game's own button on both ends
- [x] T021 [US1] Create `Main/Portal/UI/Patch_EnterPortalOption.cs`, the plan's one Harmony patch
- [x] T022 [P] [US1] Create `Main/Portal/UI/Alert_PortalOpen.cs` (time left, one click to the portal back) and the same as a button on the altar
- [x] T023 [US1] Create `Main/Debug/DebugActions_Portal.cs` (finish the opening, fill the charge, open, set the time left) and the steps for US1 in `Pickle/Steps/`
- [x] T024 [US1] Create the master test save in code, as in the Rescue Statue mod: `Pickle/Steps/MasterMap.cs` and `MasterSaveSteps.cs` define the map, build it once into `Pickle/Fixtures/aw-colony.rws` with a fingerprint, and never save over it (`test-plan.md`). Nobody makes it by hand. Lead: then run `us1-*.feature`

**Checkpoint**: nobody and nothing is lost in a round trip, including with a save and load in the middle. Met 2026-12-24: `us1-step-through.feature` 29 passed, `loads-cleanly` 5 passed (without Combat Extended).

---

## Phase 4: User Story 2 - The clock runs out (P1)

**Goal**: Closing, being stranded, walking home, cleaning up.

**Independent Test**: Let a portal close with people away, then bring them home by caravan.

- [x] T025 [US2] Implement the single closing method in `Main/Portal/Trip/GameComponent_Portal.cs`, in the order of `data-model.md`, Trip, with the letter naming the stranded, and add the debug action for closing
- [x] T026 [US2] Add the time left to both ends' inspect text and the low-time warning, pointing at the travellers (`data-model.md`, `Trip.warned`), in `Building_PortalEnd.cs` and `GameComponent_Portal.cs`
- [x] T027 [US2] Add closing early at the altar, with a confirmation that names who is away, in `Main/Portal/Buildings/Building_PortalAltar.cs`
- [x] T028 [US2] Complete `Main/Portal/Trip/PortalDestination.cs`: removal rules, camp raids counted from closing, and giving up animals left alone (`data-model.md`, `Destination.animalsGivenUp`)
- [x] T029 [US2] Add the steps for US2 in `Pickle/Steps/`, including closing during a crossing, losing the altar and losing the colony. Lead: run `us2-*.feature`

**Checkpoint**: P1 is complete. Run 2026-12-24: `us2-clock-runs-out.feature` 32 of 32 (US2-4 rerun after a test-step fix), `us1-step-through.feature` 29 of 29 and `loads-cleanly` 5 passed, 2 skipped, without Combat Extended; `us1-step-through.feature` and `loads-cleanly` also pass with it.

---

## Phase 5: User Story 3 - Build the altar and tear the portal open (P2)

**Goal**: From research to the first opening.

**Independent Test**: Open one altar with a mage and one with a psycaster, from nothing.

- [x] T030 [US3] Set the altar's research, menu, cost and work in `Defs/Portal/Buildings_Portal.xml`, and create `Main/Portal/Buildings/PlaceWorker_OneAltarPerMap.cs`, counting blueprints and frames
- [x] T031 [US3] Create `Main/Portal/Charging/AltarCharge.cs`: the one place that adds progress or charge, by source, with hourly income (`data-model.md`, `Portal altar.openingProgress`, `Portal altar.charge`). A full opening also fills the first charge (research R6)
- [x] T032 [US3] Create the mages' job in `Main/Portal/Charging/JobDriver_ChannelMana.cs` and `WorkGiver_ChannelMana.cs`, with Defs in `Defs/Portal/Jobs_Portal.xml` and `Defs/Portal/WorkGivers_Portal.xml`: starts at full mana, stops at the share they keep (`data-model.md`, `Portal altar.manaToKeep`, `Portal altar.magesMayCharge`)
- [x] T033 [US3] Create `Main/Portal/Charging/JobDriver_MeditateAtAltar.cs`, count any psylinked pawn meditating nearby, add the meditation focus only with Royalty, and give everyone else a disabled option with the reason
- [x] T034 [US3] Add the inspect text for an unopened altar, the letter at the opening, and the steps for US3 in `Pickle/Steps/`. Lead: run `us3-*.feature`, with and without Royalty. Run 2026-12-24: us3 19/19 with Royalty; 16/16 without it (the 3 `@royalty` runs need the DLC); loads-cleanly passes both ways; us1 29/29, us2 32/32

---

## Phase 6: User Story 4 - Charge it with the colony's aether (P2)

**Goal**: Every way of charging, alone and together.

**Independent Test**: Fill one altar by mage, one by psycaster, one from a reservoir and one from pumps, and compare the times.

- [x] T035 [US4] Create `Bridge/CompAetherIntake.cs` and add it to the altar's Def at startup, in code (research R4)
- [x] T036 [US4] Lead: measure items 2 to 4 of "To prove or measure first" in `specs/001-aether-portal/research.md`, write down the results and set the numbers in `Defs/Portal/Buildings_Portal.xml`. Also compare an experienced mage, and a psycaster, with one pump (FR-006). If a reservoir hardly helps, stop and raise it as a design question. Done 2026-12-25: full charge kept at 1,300, mana 270 to 200, and the reservoir helps when switched by hand. Measured again the same day, after the base mod's 1.7.2.121 made its pumps 2.5 times as strong: full charge 3,400, first opening 1,700, mana 520, meditation 0.0144 (research "Measured again")
- [x] T037 [US4] Add the altar's inspect text for all states: charge, estimate, the ways to charge it (with the reservoir's siphon and buffer modes, research "Measured"), why it is unavailable (`data-model.md`, Portal altar, States), in `Main/Portal/Buildings/Building_PortalAltar.cs`
- [x] T038 [US4] Add the altar's controls for the share mages keep and for switching mage charging off, in `Main/Portal/Charging/AltarChargeGizmos.cs`
- [x] T039 [US4] Add the steps for US4 in `Pickle/Steps/`. Lead: run `us4-*.feature`

**Checkpoint**: P2 is complete. A Neolithic colony can use the portal without aether buildings. Met 2026-12-25 on base mod 1.7.2.121: all 31 US4 runs pass, without Combat Extended.

---

## Phase 7: User Story 5 - Elementals slip through (P3)

**Goal**: The encounter base, and the first encounter.

**Independent Test**: Force it at each end and fight it. Compare the odds at different ages.

- [x] T040 [US5] Create `EncounterDef.cs`, `EncounterWorker.cs` and `EncounterContext.cs` in `Main/Encounters/Base/`, as in `contracts/encounter-def.md`
- [x] T041 [US5] Create `Main/Encounters/Base/EncounterScheduler.cs`: rolls, the hour between encounters, the switch, errors kept inside, and the test seam
- [x] T042 [US5] Create `Main/Encounters/Base/EncounterWorker_HostilePawns.cs`: names looked up safely, strength from the home colony's threat points, arrival beside the portal end, an assault job, `PrepareSummoned` through the bridge (research R9)
- [x] T043 [P] [US5] Create `Defs/Encounters/Encounter_Elementals.xml` with all twelve kinds
- [x] T044 [US5] Create `Main/Debug/DebugActions_Encounters.cs` and the steps for US5 in `Pickle/Steps/`. Lead: run `us5-*.feature`

Run 2026-12-25: loads-cleanly passes; us5 passes 10 of 11. US5-7 (Combat Extended) is not verified: the only Combat Extended on the test PC is for 1.6 and the game does not load it, so no earlier run had it either.

---

## Phase 8: User Story 6 - Ghost thieves (P3)

**Goal**: The second encounter, and proof that the base carries more than a fight.

**Independent Test**: Force it in a stocked colony and stop it in each way.

- [x] T045 [US6] Create `Main/Encounters/GhostThieves/Pawn_GhostThief.cs` and `CompGhostThief.cs`: cloak, resilience, loot dropped on every way out but the portal, speed (`data-model.md`, `Ghost thief.cloaked`, `Ghost thief.resilience`, `Ghost thief.target`)
- [x] T046 [US6] Create `Defs/Encounters/GhostThieves/` with the race, pawn kind, hidden faction, think tree and the two duties (`threatDisabled` on the cloaked one only), and create the faction when it is first needed
- [x] T047 [US6] Create `Main/Encounters/GhostThieves/TheftRules.cs` with the list and exclusions in research R7, set in XML
- [x] T048 [US6] Create the ghosts' AI in `Main/Encounters/GhostThieves/GhostJobs.cs`: reserve and take a stack, back to the altar, leave with a message about what was taken, wait when there is no way
- [x] T049 [US6] Create `Main/Encounters/GhostThieves/EncounterWorker_GhostThieves.cs` and `Defs/Encounters/Encounter_GhostThieves.xml`, including what happens when the portal closes
- [x] T050 [US6] Break the cloak by grenade (`Notify_Explosion`) and by field suppressor, in `Main/Encounters/GhostThieves/CloakBreaking.cs`
- [x] T051 [US6] Create the mages' order in `Main/Encounters/GhostThieves/JobDriver_BreakCloak.cs`, with its button and targeting
- [x] T052 [US6] Create `Main/Encounters/GhostThieves/PawnRenderNode_Ghost.cs` for the two looks and the loot floating in front, with placeholder textures in `Textures/AethericWonders/Ghosts/`
- [x] T053 [US6] Add the steps for US6 in `Pickle/Steps/`. Lead: run `us6-*.feature`

Run 2026-12-25: us6 39 passed, 1 skipped (US6-15, on hold), loads-cleanly 7 of 7, us5 10 passed and 1 skipped (US5-7, on hold). T052 stays open: both ghost looks are still a tinted stand-in until the customer's pictures arrive (art kit 1) or placeholders are drawn.

Later on 2026-12-25: T052 done. Both looks use the customer's own art, with the loot at the chest. us6 39 passed and 1 on hold, `@looks` 34 of 34, loads-cleanly 7 of 7.

**Checkpoint**: P3 is complete.

---

## Phase 9: User Story 7 - Make it safer (P4)

**Goal**: Three upgrade steps that show.

**Independent Test**: Upgrade one altar through all three steps and compare the odds.

- [x] T054 [US7] Create `Main/Portal/Upgrades/AltarUpgrade.cs`: order, cancel, materials, work (`data-model.md`, `Portal altar.upgradeStep`, `Portal altar.upgradeWork`, `Portal altar.upgradeMaterials`), with the costs in `Defs/Portal/Buildings_Portal.xml`
- [x] T055 [US7] Create the haul and work jobs in `Main/Portal/Upgrades/` and their Defs in `Defs/Portal/WorkGivers_Portal.xml`
- [x] T056 [US7] Create `Main/Portal/Buildings/AltarLayers.cs`: black hole, glow, crystals and chains by state and step, with sizes and positions from the spec's Clarifications in XML (research R11)
- [x] T057 [US7] Add the steps for US7 in `Pickle/Steps/`. Lead: run `us7-*.feature`

Run 2026-12-25: us7 12 of 12, us2 32 of 32 (its altar-loss step changed), loads-cleanly 7 of 7. The altar's layers are still stand-ins.

**Checkpoint**: the upgrades are complete.

---

## Phase 10: User Story 8 - Set it to taste (P4)

**Goal**: The mod options.

**Independent Test**: Change each option and see its effect.

- [x] T058 [US8] Build the settings window in `Main/Core/AethericWondersSettings.cs`: both times, the "Charge from pumps and pipes" slider with its tooltip (FR-026: scales only the pipe intake; the time left and altar texts follow), one switch per `EncounterDef` found, back to defaults (`data-model.md`, Mod settings)
- [x] T059 [US8] Add the steps for US8 in `Pickle/Steps/`. Lead: run `us8-*.feature`

Run 2026-12-25: us8 16 of 16, us4 26 of 26, loads-cleanly 7 of 7.

---

## Phase 11: Art, compatibility and polish

- [x] T060 [P] Lead: art rounds with the customer (Artist), starting once T017 has fixed the texture paths: altar, black hole, crystals and chains, the ripples around the puddle, in `Textures/AethericWonders/`. The customer makes the puddle and both ghosts (art kit 1) and the button icons (a second kit) from our prompts: turn those pictures into textures, without a new round
  - 2026-12-25: the altar art (closed, open, crystals, chains, light and shadow) is in the game from the approved mockup round 4, and matches it in the game. us7 12 passed, `@looks` 29 passed, loads-cleanly 7 of 7. Still open then: the ghost pictures (art kit 1) and the button icons.
  - 2026-12-25 21:00: the gold ripples are drawn (099be3f) and seen in game; @looks 35/35, loads-cleanly 7/7. Only the button icons are open.
  - Later on 2026-12-25: the ghosts have their art, made by the customer for this mod. Still open: the button icons (their own art kit) and the gold ripples around the puddle, which we draw ourselves (spec, Session 2026-12-24).
  - **Finished 2026-12-27:** the three button icons are in, from the customer's art kit 3 (bea618a), with white behind the Break cloak drawing so that it shows on the dark button.
- [X] T061 [P] Go through all text in `Languages/English/Keyed/` and the Defs: names, reasons for refusals, and that SC-008 holds from the altar's text alone
- [ ] T062 Add what Combat Extended needs on our own ghost Def in `Patches/`, if it needs anything. Lead: run `us5-*` and `us6-*` with it **[On hold: Combat Extended, owner 2026-12-25. Not tested, not passed.]**
- [x] T069 [US1] Surprises in the portal (changes C2 and C3, FR-031, US1-13 to US1-15, data-model.md "Surprises"): the chance and list on the altar's Def, the pick saved in the trip, the layer over the black hole, a debug action that changes the open portal to a chosen surprise, stand-in pictures with weight 0 for `Eye`, `Backrooms`, `Earth` and `VoidPlanet` in `Textures/AethericWonders/Portal/Surprises/`. Tests in us1 and one `@looks` scenario for each picture
- [x] T070 [US1] Art kit 2, and a fifth surprise `BlockyWorld` (change C4: add it to the list, the us1 list check and the `@looks` rows): turn the five finished pictures the customer makes for this mod from our prompts into textures. Never use her reference pictures (cut out the inside of the ring, see-through outside, the size and place of `AltarOpen.png`), then set their weights to 1
- [x] T066 [US8] Measured pump strength beside the "Charge from pumps and pipes" slider (owner, 2026-12-25 12:33; missed in T058, do before T063). First add it to FR-026 and its scenarios, `data-model.md` (Mod settings) and the tests, then build it:
  - Show how strong the player's pumps are against what the altar was balanced for, the suggested percentage and a "Use suggested" button. Example: "Your pumps deliver about 250% of what the altar was balanced for. Suggested setting: 40%". Never change the slider automatically
  - It needs a loaded game and about a day of pump running; before that, "No pump measured yet". If the base mod's readout is missing, hide the suggestion; the slider still works
  - Measure before the slider is applied, leave reservoirs out, compare each pump type with its own baseline, and don't let thin aether or skipped steps pass for a weaker pump. `CompAetherPump.LastStepTransferred` is public; `transferRatePerStep` alone is not enough, because pipe flow is also capped by a fixed 0.2 in the base mod's code (0.065 before its update)
  - If it can't be made reliable, ask the owner instead of shipping it
  - Done 2026-12-25 (aa6c0b4): us8 29 of 29, `@looks` 30 of 30, loads-cleanly 7 of 7
- [x] T067 [US6] (2026-12-25: notes corrected; not used, because it isn't clearly sturdier. Reason in base-mod-notes.md) The base mod's grenade signal, `RWoMEvents.AetherSilenceDetonated` (owner, 2026-12-25 12:33): correct `base-mod-notes.md`, which says there is no event. Use the signal only if it is clearly sturdier than `Notify_Explosion`, and then keep the current way as the fallback. No Harmony
- [x] T068 [US4] Reservoirs now hold 1,500 instead of 150 (owner, 2026-12-25 12:33): measure how much of a charge a full one gives (up to about 44% expected), and correct the notes and the playtest instructions if needed
  - Done 2026-12-25: a full reservoir gives 35 to 48% of a charge (us4 US4-15)
- [x] T071 [US6] Break cloak on the ghost instead of on the mages (change C5, spec Session 2026-12-25, US6-6 and US6-17 to US6-19): the button on the cloaked ghost sends the nearest mage who can, a right-click line sends the selected mage, both give a reason when they can't. Remove the button and the component from the mages. Tests in us6 and the `@looks` picture. Before T064
- [x] T072 [US1] A crying or giggling baby can be sent through and brought home (spec, Session 2026-12-26). Test in us1 (`@biotech`)
- [x] T063 Lead: run everything with no DLCs and with all DLCs that are available, and record it in `specs/001-aether-portal/tasks.md`
  - **No DLC** (2026-12-25, base mod 1.7.2.124; before T071 and T072): us2, us5, us6, us7, looks and `@us4longa` pass. Failed only because they need a DLC, so recorded as **not run, not passed**: the 8 psycaster runs (us3 3, us8 2, us4short 2, us4longb 1; Royalty), the mechanoid scenario in us1 (Biotech) and the slave scenario in us1 (Ideology; left out). Without Ideology, loads-cleanly reports two errors about the base mod's own speech sounds; everything else in it passes
  - **All DLCs** (2026-12-26, same version): loads-cleanly 7/7, us1 38/38, us2 32/32, us3 19/19, us5 10/10, us6 43/43, us7 12/12, us8 29/29, looks 36/36, us4short 25/25, us4longa 5/5. The Combat Extended scenarios in us5 and us6 are on hold. loads-cleanly, us1, us6 and looks ran after T071 and T072, the others before
  - Found here: a crying baby could not be sent or brought home (T072)
  - **Finished 2026-12-26:** `@us4longb` with all DLCs passes (the psycaster run failed once because a neglected colonist's tantrum lost the altar; long runs now keep every colonist fed and happy). loads-cleanly now allows the two speech sound errors by name, only without Ideology, and passes 7/7 with and without DLCs. No DLC after T071 and T072: us1 32 passed, 6 need a DLC (not run, not passed); us6 42 passed, 1 skipped, 1 failed. All DLCs after the review fixes: us6 42 passed, 1 skipped, 1 failed
  - **Open:** the us6 failure in both runs is the same scenario ("elementals and ghosts do not start in the same moment") with a `NullReferenceException` inside the game's `PathGridDoorsBlockedJob`, run on a worker thread. No mod code is in the trace. It passes alone and passed in the whole file earlier. Flaky twice
  - **Cause found (2026-12-26): a timing race in RimWorld 1.7 itself.** The job that failed reads `pawn.jobs.curDriver` on a worker thread. The game schedules those jobs at the start of a tick and then lets pawns act without waiting for them, and starting a job sets `curJob` a moment before `curDriver`. A pawn near enemies that starts a new job while its path is being worked out can therefore be read with a job but no driver.
    - Tested with a throwaway probe outside this repo that slowed the timing and gave an ordinary "go there" job at that moment: 13 orders gave 13 of the same error, in a scene without ghosts, on one of the base mod's elementals. With changed timing alone (5 runs, no such orders) it did not come up.
    - Not known: which pawn it was in the two failed runs. The Break cloak change (T071) does not touch this. By the code, the path is still worked out, but may overlook some pawns in the way: one red error line, no crash.
    - Any test that checks for errors near enemies can hit it by chance. How the tests treat it is the owner's decision
  - **Decided and done (2026-12-26):** the owner asked for a report for Ludeon (written, not sent from here) and then for the tests to ignore this one error. `Pickle/Steps/ExpectedErrors.cs` does that (commit e6962d4); every other error still fails. Checked: the filter loads and the scenario passes. The race did not come up in that run, so an ignored error has not been seen in game. An attempt to recreate it without mods stalled before any path job ran, so that is not known (settled later the same day: it also happens with only Harmony, the base game and the timing tool)
- [x] T064 Lead: code review, security review, the full test run and the look check, as in the studio's workflow. Record the results in `specs/001-aether-portal/tasks.md`
  - 2026-12-25: both reviews approved after one round of fixes (PR comments). Removing the mod during a trip breaks the far map, as with any custom map: say so in the Workshop text and the playtest instructions.
  - Look check so far (report 2026-12-25_194857): ghosts, surprises, puddle, altar states, messages and windows are right. To improve: when an upgrade is ordered, its line sits below the fold of the altar's text; move it up.
  - Still to do: the full run after T063, T070 and the open part of T060.
  - **Full run:** the T063 runs are after T070 to T072 and the review fixes; no mod code or tests changed since. Its one failure is the game's own race above, waiting for the owner.
  - **Look check (2026-12-26, report 2026-12-26_055127, all DLCs): `@looks` 36 of 36, every state matches the approved art.** Altar states and upgrade steps, the five surprises, the puddle on four grounds, both ghosts in four directions with and without loot, messages, windows. The "upgrade ordered" line is now above the fold. Still stand-ins: the Break cloak, Mages charge it and Upgrade the altar icons (art kit 3); look at those three again once they are in.
  - **Final run (2026-12-27, commit a9b6507, all DLCs, base mod 1.7.2.128): everything passes.** loads-cleanly, looks, us1, us2, us3 and us4 (158 of 158 in one run, `@us4longb` left out), us5 10, us6 43, us7 12, us8 29, `@us4short` 25, and the long charging scenarios on their own. Skipped: only the two Combat Extended scenarios (T062, on hold). loads-cleanly also passes 7 of 7 without DLCs; the other scenarios were not repeated without DLCs since 2026-12-26 (only the icons and one startup check changed).
  - **Look check of the three button icons (report 2026-12-27_095856): right.** Break cloak shows clearly on the dark button, and Mages charge it and Upgrade the altar are easy to tell apart. The other states passed again; a sample of them was looked at and matches the approved art.
- [x] T065 Lead (say in the playtest instructions, Steam text and README that Combat Extended is not supported for now, until it has an official RimWorld 1.7 release; owner, 2026-12-25 19:28): write the progress update in `docs/updates/` and the playtest instructions, mentioning the first charge that comes with the opening, and camp raids after closing

## Phase 12: First playtest (2026-12-28; changes C6 to C8)

- [x] T073 [US3] The altar's build card shows 2500 work for granite (spec, Session 2026-12-28). Check how the game derives the shown number from `WorkToBuild` and the stone's factor, set it, and correct the comment
- [ ] T074 [US1] A drafted creature from another mod gets the right-click order on the puddle as it does on the altar (FR-035). Find the cause first
  - 2026-12-28: cause **not proven**. Right-click now also works on the drawn rim outside the puddle's 2x2 cells (one possible cause); the stand-in tests pass. Next: check in a setup with the creature's mod and whatever lets it be drafted
  - 2026-12-28, later: **not reproduced**. With a mod that lets trained animals be drafted and one that changes right-clicks, a large trained vanilla animal gets the order on every cell of the puddle, also while standing on it, and so does a colonist. The creature's own mod couldn't be loaded, so that creature itself is untested. Best explanation, unproven: she clicked the drawn rim, where only "Go here" was on offer, which the game carries out without a menu. The rim now offers the order too. The customer checks it in the next playtest; remove `Pickle/Steps/DiagnosisSteps.cs` once she confirms
  - 2026-12-30: **still broken** for her (second test version): a drafted creature gets no menu on the puddle; undrafted it works, and so does the altar. She uses a mod that lets animals be drafted. In a setup with that mod and Achtung! (on her list), a drafted husky is still offered "Enter" by `FloatMenuMakerMap.GetOptions`, so the loss is not in the menu's content. Suspect, unproven: Achtung!'s handling of the right-click itself (`Selector.SelectorOnGUI`) on a cell that can be walked on. Next: her answer on switching Achtung! off (question 28), and the owner's say on decompiling it
  - 2026-12-30, later: tested with a real right-click event given to `Selector.SelectorOnGUI` (`DiagnosisSteps.cs`). With Achtung! and the drafting mod, a drafted husky gets the menu on the middle and on the rim; Achtung!'s patch runs and lets the click through, so it is **no longer the main suspect**. With Big and Small - Framework (which has the creature's "Auto-Combat" button, going by the Workshop link she gave) a drafted husky gets it in the middle too (rim not run). Limit: a mod that reads the mouse through `UnityEngine.Input` would not see this click. Still open: the creature itself, an "awakened spitter dryad", which takes orders undrafted, unlike a husky. It is not in Dryads & Gauranlen Trees Reworked. Vanilla Ideology Expanded - Dryads and VPE - Awoken Gauranlen could not be checked: the installed Vanilla Expanded Framework lacks types they need. Next: which mod the creature is from (question 29), an updated framework, then `@dryad` in the `aether-dryad` setup
  - 2026-12-31: **the creature itself does not reproduce it**. She named Vanilla Ideology Expanded - Dryads; with the current Vanilla Expanded Framework it loads, and `@dryad` passes 4 of 4 (undrafted on the puddle, drafted on its middle and rim, drafted at the altar), with the drafting mod, Big and Small - Framework, Vanilla Psycasts Expanded and VPE - Awoken Gauranlen, and again with Achtung! added. Remaining suspect, unproven: another mod on her list. Next: her answer to question 31 (does a drafted colonist get the order, and what does the right-click show)
  - 2026-12-31, later (her current mod list on file): setup `aether-dryad2` adds More Orders, Portal, SimplePortal, Dryads & Gauranlen Trees Reworked, Greater Dryads and Autonomous Animals. `@dryad` passes 4 of 4 again, as do the colonist and drafted husky controls (the undrafted husky control fails by design). **Still not reproduced**, so this stops here until she answers question 31; after that, switching mods off in halves
- [x] T075 [US1] The opening message gets a mysterious line that fits the far side's land and temperature (FR-034)
- [x] T076 [US1] "View the altar" on the puddle (FR-032, change C6)
- [x] T077 [US1] Golden glow on both ends and moving ripples on the puddle (FR-033, change C8)
- [x] T078 [US2] Find out whether closing the portal can forbid the altar (she saw a red cross on the Allow button after closing); fix it if it's ours
  - 2026-12-28: not ours. Neither the game nor this mod gives the altar or puddle an Allow button (it doesn't appear in our test screenshots), and closing can't forbid them; another of her mods adds it. T073, T075 to T077 and the glow look: `@phase12` 22 of 24, the two FR-035 failures were a test stand-in bug, both pass after the fix; loads-cleanly 7/7
- [x] T079 [US7] The altar's card shows the chance of each encounter in the next day while the portal is open (FR-036, change C7)
- [x] T080 [US1] The puddle offers no Deconstruct button, since it can't be taken down
  - **Full run before the merge** (2026-12-28, all DLCs, feature by feature): 298 passed, 0 failed, 2 skipped (Combat Extended, on hold): loads-cleanly 7, us1 53, us2 35, us3 20, us4 32, us5 10, us6 43, us7 20, us8 29, looks 44, cover 5

## Phase 13: Second playtest, ghosts (2026-12-30; changes C9 to C12)

**Goal**: Ghosts can steal from a normal, closed colony, a mage has to catch them, and there are more of them in a rich one. Design: research R13. Rules: `data-model.md`, Ghost thief and Mod settings.

**Independent Test**: Force the encounter in a colony with its goods behind closed doors, once behind ordinary walls and once behind aether walls.

**Tests first**

- [x] T082 [US6] [US8] QA Analyst: tests for US6-20 to US6-28, US8-11 to US8-14 and the new edge cases, tagged `@phase13`, and a `@looks` scenario each for a ghost gliding through a wall, a ghost just uncloaked beside an aether wall, and the options window with the ghosts' options. Correct what the changes contradict: US6-6 and US6-17 ("stayed at least 5 cells away"), and "Edge - a ghost cut off from the portal", which now needs a broken cloak. Check the rest of us6 and us8 against the spec, and update `test-plan.md`

**First: what everything rests on**

- [x] T081 [US6] Developer builds a throwaway probe, the Lead runs it; findings go in research R13, then the probe is deleted. In the running game: (a) a ghost whose `Position` is set cell by cell through a wall, a closed door and rock, with the pather stopped: is it left alone, without errors, also after saving and loading inside the wall? (b) which way of opening every door exists in 1.7: a pawn kind field, or a lord with `CanOpenAnyDoor`? Does it work for the game's doors and for the base mod's aether doors? (c) the nine names in base-mod-notes.md exist and are what is in the cell

**Part A: through walls and doors (C9)**

- [x] T083 [US6] The glide, in a new `Source/AethericWonders/Encounters/GhostThieves/GhostGlide.cs`, used by the steal and leave jobs in `GhostJobs.cs` while the ghost is cloaked; the normal movement otherwise. A cloaked ghost chooses among all discovered goods, not only those it can reach (`TheftRules.cs`, `JobGiver_GhostThief`). It never waits inside something solid
- [x] T084 [US6] `cloakBreakers` in `CompProperties_GhostThief` and `Races_GhostThief.xml`; the glide comes out beyond such a building and the cloak breaks
- [x] T085 [US6] When the cloak breaks in any other way inside something solid, the ghost comes out at the nearest free cell in its next tick; the running job ends and it walks on (`Pawn_GhostThief.cs`, `CompGhostThief.cs`)
- [x] T086 [US6] Every door opens for a ghost whose cloak is broken, the way T081 found
- [x] T095 [US6] Saving while a ghost is inside something solid keeps the wall or rock, and the ghost comes back in its cell (research R13, "Saving"; found by T081)
  - T083 to T086 and T095: built, not run (2026-12-30)
- [x] T087 [US6] Steps for Part A in `Pickle/Steps/GhostSteps.cs`. Lead: run the C9 scenarios and `loads-cleanly.feature`
  - Built, not run (2026-12-30): in `GhostGlideSteps.cs` and `GhostRecorder.cs`, with the C12 step in `OddsSteps.cs`

**Part B: tag (C10)**

- [x] T088 [US6] Break the cloak by touch in `JobDriver_BreakCloak.cs`: no range, no cast, keeps following and waiting. Remove `breakCloakRange` and `breakCloakWarmupTicks`. Correct `AW_BreakCloakDesc` ("within range and sight") in `Languages/English/Keyed/AW_GhostThieves.xml`
- [x] T089 [US6] Steps for Part B. Lead: run the C10 scenarios and all of us6 written before this phase
  - Built, not run (2026-12-30): none of the C10 scenarios has been run. "US6-25 - with the ghost inside a wall" needs the glide (T083) to get the ghost into the wall, so it can't pass before Part A

**Part C: how many, how much (C11)**

- [x] T090 [US6] `countByWealth` as steps with the new numbers (`EncounterWorker_GhostThieves.cs`, `Encounter_GhostThieves.xml`); `lootValue` as a range, picked once for each ghost and saved; shared stacks instead of reservations (`TheftRules.cs`, `CompGhostThief.cs`, `GhostJobs.cs`)
- [x] T091 [US8] The ghosts' options through `EncounterWorker.DoOptions`, saved in `AethericWondersSettings.cs`, reset with the rest. The window scrolls if it no longer fits
- [x] T092 [US6] [US8] Steps for Part C, with a stack far above the normal limit for US6-27 and US6-28. Lead: run the C11 scenarios and all of us8
  - Built, not run (2026-12-30): none of the C11, us8 or options window scenarios has been run

**Part D: how often (C12)**

- [x] T096 [US5] [US6] `averageDaysByAge` of both encounters as in research R13, "How often" (`Encounter_Elementals.xml`, `Encounter_GhostThieves.xml`), with a test for the shipped odds. Lead: run the C12 and FR-036 scenarios
  - Built, not run (2026-12-30)

**First runs** (2026-12-30, all DLCs, build of f9ec61b): `@phase13` 75 of 76, us6 100 of 101 (1 on hold), `@looks` 47 of 48, us8 39 of 39, us7 21 of 22, us5 10 of 10 (1 on hold), loads-cleanly 8 of 8. The rest of us1 to us4 has not been run on this build. What failed:

- US6-23 with a grenade: a test bug, fixed in 314e658, passes since.
- US6-5 with the necrotic grenade: a single "Can't find exit from map" error, not repeated in a rerun.
- US7-1, every time: 20 more magicyte than before. The upgrade used up exactly its materials. A "New Year's Ship" arrived during the test (its letter shows in the screenshot). It isn't ours, and most likely its gifts are the extra ones (not proven; which mod it is from isn't known yet). It seems to go by the real date, so the tests must hold it off or not count it.
- Look, the right-click menu: the scenario before it leaves the ghost selected, so its button is worked out while the next test save replaces the map. A test artifact.

**Part E: tethered elementals (C13)**

- [x] T097 [US5] QA Analyst: tests for US5-5 (rewritten) and US5-8 to US5-10, and for the review findings in T099. Hold off the "New Year's Ship" or leave it out of the count in US7-1, and clear the selection between tests
- [x] T098 [US5] `tethered` in `HostilePawnsProperties` and `Encounter_Elementals.xml`, the list on `PortalTrip`, removing them in `PortalClosing`, the alert's text and the line in the closing message

**Part F: fixes from the first review**

- [x] T099 [US6] (a) Every broken cloak resets the pather, so that a ghost never jumps back to an old cell. (b) A diagonal step between two solid cells counts as going through them. (c) A ghost whose cloak breaks, or that drops its loot, in an undiscovered place comes out in a discovered one. (d) No touching a ghost in a closed door or across a sealed corner. (e) An order saved during the old cast loads without errors. (f) Every piece of a dropped load is free to use. (g) The button's search and the glide's move speed are not worked out every frame or tick
- [ ] T100 Developer: steps for T097. Lead: run them, us5, us6 and us7
  - Steps built and run (2026-12-30). The intermittent T099d failure is explained (2026-12-31): the colonist wandered into the door while being made a mage, which opened it, so the test setup was wrong; fixed in 855167e

**Then**

- [x] T093 Developer: `CHANGELOG.md` under Unreleased. Lead: progress update in `docs/updates/`. Say in player words that rock doesn't stop a cloaked ghost either, that there is no cast any more, and that aether walls are the defence
- [ ] T094 Lead: code and security review, full run, merge, look check, third test version

Order: T082 and T081, then A, B, C. Each part is one Developer call.

---

## Dependencies

```text
Setup → Foundation → US1 → US2 → US3 → US4
                      US1 + US2 → US5 → US6
                      US1 → US7 (its effect on odds needs US5 and US6)
                      US5 → US8 (its switches need encounters)
Everything → Polish (art starts after T017)
```

- US3 and US5 don't need each other. Debug actions stand in for the opening and the charge.
- T004 comes before every test run. T024 makes the save that every scenario from US1 on loads.

## Parallel work

- Setup: T002, T003 and T004 together, after T001.
- US1: T012, T013 and T014 together.
- The art (T060) runs alongside everything from US2 on.
- Otherwise one developer works in ID order, since most tasks in a story touch the same few files.

## Strategy

US1 and US2 together are the smallest thing worth trying: a trip there and back, and the walk home. The customer's playtest comes when all eight stories are done, because the approved MVP includes both encounters and the upgrades.

**Total at first planning**: 65 tasks. Setup 5, foundation 5, US1 14, US2 5, US3 5, US4 5, US5 5, US6 9, US7 4, US8 2, polish 6. T066 to T094 were added later.
