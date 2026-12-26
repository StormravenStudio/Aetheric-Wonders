# Quickstart: checking that the portal works

How to build, test and try the feature. What it should do is in [spec.md](spec.md). Numbers are in [data-model.md](data-model.md).

## What you need

- RimWorld 1.7 with Harmony, JecsLite, RWoM Core and A RimWorld of Magic: Aetheric.
- For the tests: Pickle and RimLogging as well.
- An isolated test setup, made with the studio's `setup-repro.ps1`, so that the normal game isn't touched. It has only the mods above. There is a second one with Combat Extended.
- No save to prepare. The test code builds its own, `Pickle/Fixtures/aw-colony.rws`, the first time and whenever its definition changes. The test steps create the mages, psycasters, altar and pumps themselves. See [test-plan.md](test-plan.md).

## Build

```powershell
dotnet build E:/RimWorldDev/AethericWonders/Source/AethericWonders.slnx
```

Expected: no warnings or errors, and both `AethericWonders.dll` and `AethericWonders.Bridge.dll` in `Assemblies/`. The mod is copied to the game's `Mods/` folder.

The test steps are not in that solution. After a change in `Pickle/Steps/`, or in code the steps use, build `Pickle/Steps/AethericWonders.Steps.csproj` too, or the game runs the old steps.

## Run the tests

```powershell
powershell -ExecutionPolicy Bypass -File E:/RimWorldDev/_studio/scripts/run-tests.ps1 -Mod AethericWonders -SaveDataFolder <the setup's gamedata folder>
```

Add `-Filter <file>.feature` for one story, or `-Filter @looks` for the look check. Exit code 0 means that everything passed.

## Try it by hand (dev mode)

| Step | Expected |
|---|---|
| 1. Finish Magic Circle research. Open the Architect menu, the base mod's tab | "Portal altar" is there |
| 2. Build it with god mode, select it | It says that it hasn't been opened, and what it needs |
| 3. Debug action "AW: finish first opening" | A letter, and the altar is ready with a full charge |
| 4. Right-click it with any colonist, switch it on | The map loads. A letter names the land and the temperature. An entry appears in the alert list |
| 5. Send a colonist, a slave and an animal with loaded packs through | All arrive beside the puddle with everything they carry |
| 6. Click the alert | The camera goes to the puddle |
| 7. Save, load, go back with some loot | Nothing lost, the same time left |
| 8. Send someone through again, then close the portal early from home | A confirmation with their name. The puddle is gone, they are unharmed |
| 9. Form a caravan with them | They set out for home, and the far map goes away |
| 10. Open it again, debug action "AW: force encounter" → elementals, at each end | One lesser elemental for a new colony, an alert, and it attacks |
| 11. The same for ghost thieves | Purple ghosts that take no damage. After a mage breaks a cloak: blue, hurtable, and drops its loot |

## Things to measure

Listed at the end of [research.md](research.md). Write the results there.
