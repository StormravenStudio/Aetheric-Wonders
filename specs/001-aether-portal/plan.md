# Implementation Plan: Aether Portal (MVP)

**Branch**: `001-aether-portal` | **Date**: 2026-12-24 | **Spec**: [spec.md](./spec.md)

**Input**: The spec, approved by the customer in the scenario review on 2026-12-24.

## Summary

A stone altar, charged by mages, psycasters or the base mod's aether, opens a portal to a random place on the planet for three days. While it is open, elementals and ghost thieves may come through.

The altar and the portal back build on RimWorld's own portal classes, which already move people, animals, items and the downed between maps. The far side is a normal camp-like map on the world map, so walking home is the game's own caravan system. Everything that touches the base mod sits in a second, small assembly, so that an update to the base mod can't take the portal, or anyone travelling, down with it. Encounters are Defs with a worker class. One general worker makes "creatures come through and attack" possible in XML alone.

Decisions and reasons are in [research.md](research.md).

## Technical Context

**Language/Version**: C# (latest) on .NET 10, for RimWorld 1.7

**Primary Dependencies**: Krafs.Rimworld.Ref (1.7), Harmony 3.0, the base mod's `TorannMagic.dll` and `TorannMagic.Core.dll` (bridge only). All compile-time only

**Storage**: The save game (`GameComponent`, building, pawn and world object data) and `ModSettings`

**Testing**: Pickle in the running game, in an isolated setup with the base mod, with custom steps in `Pickle/Steps/`

**Target Platform**: RimWorld 1.7 on PC, with or without DLCs

**Project Type**: RimWorld mod, two assemblies

**Performance Goals**: No measurable cost while no portal exists. No per-tick searches. Encounters roll once an hour, ghosts look for suppressors twice a second

**Constraints**: No changes to, copies of, or patches on the base mod. Nobody and nothing lost in any crossing, closing, save or load. No errors of ours in the log

**Scale/Scope**: 8 user stories, 2 buildings, 1 world object, 1 creature, 2 encounters, about 3,500 lines of C#

**Open points**: none that hold up the build. Five things to prove or measure in game first are at the end of [research.md](research.md). The customer makes the final pictures of the puddle and the ghosts. Until they arrive, the build uses placeholders.

## Constitution Check

*Checked before the research and again after the design.*

| Principle | Result | How |
|---|---|---|
| I. RimWorld 1.7 only | Pass | `net10.0`, `Assemblies/`, no version folders |
| II. Extend, never alter, the base mod | Pass | One bridge assembly, no patches on it, no XML patches on its Defs. Its DLL is referenced from the local install and never copied |
| III. Content first, patch last | Pass, one patch | See below |
| IV. Room to grow | Pass | The portal and the encounters have their own folders and Def files. Encounters plug in by Def. What needs code, and why, is in research R8. Nothing from later steps is built |
| V. Faithful to the PRD | Pass | One gap in the spec was filled by us: the first opening also fills the first charge (research R6). It goes in the playtest instructions. Numbers live in Defs and settings |
| VI. Nobody gets lost | Pass | Crossing uses the game's own code. There is one closing method that never moves anyone, and a late delivery lands on the side it is on |
| VII. Quiet and light | Pass | See Performance Goals. The far map is removed by the game's normal rule |
| VIII. Tested in game | Pass | Odds and forced encounters have test seams. Combat Extended has its own test setup (research R10) |

**The one Harmony patch** (principle III): a postfix on RimWorld's `FloatMenuOptionProvider_EnterMapPortal.GetSingleOptionFor`, for our two buildings only. The game offers "Enter" to every selected pawn that can be ordered, mechanoids included, and there is no hook per pawn. FR-012 says that nobody else can be sent. If the patch can't be applied, it is logged once and the option stays as the game made it.

## Project Structure

### Documentation (this feature)

```text
specs/001-aether-portal/
├── spec.md
├── plan.md                  # this file
├── research.md              # decisions and reasons
├── data-model.md            # what is kept track of, rules, first numbers
├── quickstart.md            # build, test, try by hand
├── contracts/
│   ├── encounter-def.md     # how to add an encounter
│   └── bridge.md            # everything we use from the base mod
├── base-mod-notes.md        # input
├── early-charging-notes.md  # input
├── test-plan.md             # coverage, test steps, manual checks
└── tasks.md                 # made by /speckit-tasks
```

### Source Code (repository root)

```text
Source/
├── AethericWonders.slnx
├── AethericWonders/                 # main assembly, no reference to the base mod
│   ├── AethericWonders.csproj
│   ├── Core/                        # mod class, settings, Harmony entry point, DefOfs
│   ├── BaseMod/                     # IBaseModBridge, MissingBridge
│   ├── Portal/
│   │   ├── Buildings/               # altar, portal back, place worker, layers
│   │   ├── Charging/                # charge, channel and meditate jobs, work giver
│   │   ├── Trip/                    # game component, trip, tile finder, destination, traveller rules
│   │   ├── Upgrades/                # haul and work jobs
│   │   └── UI/                      # send window, alert, buttons
│   ├── Encounters/
│   │   ├── Base/                    # def, worker, context, scheduler, hostile pawns worker
│   │   └── GhostThieves/            # pawn, comp, AI, cloak breaking, worker
│   └── Debug/                       # dev mode actions, also used by the tests
└── AethericWonders.Bridge/          # references TorannMagic.dll and TorannMagic.Core.dll
    ├── AethericWonders.Bridge.csproj
    ├── BaseModBridge.cs
    └── CompAetherIntake.cs

Defs/
├── Portal/                          # altar, portal back, world object, jobs, work givers
└── Encounters/                      # one file per encounter; ghost race, faction, duties
Languages/English/Keyed/             # one file per feature
Textures/AethericWonders/Portal/, Textures/AethericWonders/Ghosts/
Patches/                             # only our own Defs, only if Combat Extended needs it
Pickle/
├── Features/
├── Fixtures/
└── Steps/                           # step project, builds to Pickle/Assemblies/
```

**Structure Decision**: One solution with two assemblies (research R4). A later feature gets its own folder beside `Portal/`, in both `Source/AethericWonders/` and `Defs/`.

## Build order

As the owner asked in PRD 5.9: the portal and the timed return first, then the encounter base, then the two encounters.

1. **Foundation:** projects, bridge, test setup, and proof that the mod loads with and without the bridge.
2. **The trip** (US1, US2), with a debug shortcut for the charge.
3. **Opening and charging** (US3, US4), starting with the measurements.
4. **The encounter base and elementals** (US5).
5. **Ghost thieves** (US6).
6. **Upgrades and options** (US7, US8).
7. **Art, Combat Extended, polish.** Art review runs alongside from phase 2 on.
8. **Second playtest** (2026-12-30, changes C9 to C11; research R13): first the checks everything else rests on, then ghosts through walls and doors, then tag, then numbers and options. No new Harmony patch, no new art.

## Risks

| Risk | What we do |
|---|---|
| A base mod update breaks something we use | Two assemblies, startup checks, and each area can fail on its own |
| Charging speed depends on game speed or the PC | Measured in phase 3 before the numbers are set |
| A reservoir beside the altar hardly helps without pumps | Measured in phase 3. If so, it goes back as a design question |
| Combat Extended lists only 1.6, though the owner has played with it on 1.7 | It gets its own test setup in phase 1 |
| One elemental is too much for a new colony | The number is in XML. Playtest |
| Something in the game moves, or complains about, a pawn that stands in a wall | T081 tries it in the running game before the glide is built on it |
| Eight ghosts through walls empty a storeroom | Numbers and range are options, aether walls break cloaks. Playtest |
| A mage can't catch a ghost with empty hands (5.2 against about 4.6 tiles a second) | Meant that way: with loot it does about 2.3. Playtest |

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| Two assemblies | The game drops a whole assembly if one type in it can't be loaded | With one assembly, a renamed interface in the base mod would remove the altar and strand travellers in existing saves |
