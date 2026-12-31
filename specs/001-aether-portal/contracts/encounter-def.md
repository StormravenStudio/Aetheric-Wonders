# Contract: adding an encounter

An encounter is one `AethericWonders.EncounterDef` in `Defs/Encounters/`. Adding one must not need any change to the portal (FR-019). The mod options list every Def found, by its label.

## Fields

| Field | Meaning | Default |
|---|---|---|
| `defName`, `label`, `description` | `label` and `description` are shown in the mod options | required |
| `workerClass` | What happens. See "Workers" | required |
| `averageDaysByAge` | Curve: days the portal has been open → average days between events at that age | required |
| `upgradeFactors` | Four numbers, for steps 0 to 3. The chance is multiplied by it | `1, 1, 1, 1` |
| `ends` | `Home`, `Away` or `Both`. `Away` needs a colonist there. With `Both` and people away, each end is equally likely | `Home` |
| `letterLabel`, `letterText`, `letterDef` | The alert. It always points at what arrived | required |
| `workerProperties` | Settings for the worker, in the worker's own class | none |

## Rules the base takes care of

- Rolls once an hour, only while a portal is open. Never when the encounter is switched off.
- Chance in one roll: `(1 / 24) / averageDaysByAge(age) * upgradeFactors[step]`, capped at 1.
- Asks the worker's `CanHappen` first. If it says no, nothing happens and nothing is announced.
- At least an hour between two encounters.
- An error in one worker is logged once, and that encounter is skipped until the next load. The trip goes on.

## Workers

| Class | For | Settings |
|---|---|---|
| `EncounterWorker_HostilePawns` | Creatures that come through and attack | `faction`, `options` (pawn kind, cost, weight), `minPoints`, `maxPoints`, `pointsFactor`, `tethered` (they vanish when the portal closes; off by default, on for the elementals) |
| `EncounterWorker_GhostThieves` | Ghost thieves | `pawnKind`, `countByWealth` (a list of steps, each with `wealth` and `count`: from that home colony wealth on, so many ghosts at once, unless the options say otherwise) |

What a ghost takes and how tough it is belong to the ghost, not to the encounter: `resilience`, `loadedSpeedFactor`, `lootValue` (the default range for the options), `emptyHandedTicks`, `breakCloakMana`, `cloakBreakers` (names of buildings that break the cloak of a ghost going through them), `steals` (Defs, categories, `anyOre`) and `neverSteals` are in `CompProperties_GhostThief`, on its race Def.

A new worker extends `EncounterWorker`:

| Member | Called |
|---|---|
| `bool CanHappen(EncounterContext c)` | before each roll that could succeed |
| `bool TryStart(EncounterContext c, out LookTargets arrived)` | to make it happen. False means nothing happened |
| `void PortalClosing(PortalTrip trip)` | when the portal closes, before the portal back is removed |
| `void DoOptions(Listing_Standard listing, AethericWondersSettings settings)` | by the options window, under the encounter's switch while it is on. Draws nothing by default, so the window doesn't need to know any encounter |

`EncounterContext` has the trip, the end (`Home` or `Away`), the map, the arrival cell and the altar's upgrade step.

## Example

```xml
<AethericWonders.EncounterDef>
  <defName>AW_Elementals</defName>
  <label>elementals</label>
  <description>Hostile elementals may come through an open portal, at either end.</description>
  <workerClass>AethericWonders.EncounterWorker_HostilePawns</workerClass>
  <averageDaysByAge>
    <points>
      <li>(0, 25)</li>
      <li>(3, 14.5)</li>
      <li>(10, 7)</li>
    </points>
  </averageDaysByAge>
  <upgradeFactors><li>1</li><li>0.7</li><li>0.45</li><li>0.25</li></upgradeFactors>
  <ends>Both</ends>
  <letterLabel>Elementals</letterLabel>
  <letterText>Something has come through the aether portal. It is tethered to the portal and will vanish when the portal closes.</letterText>
  <letterDef>ThreatBig</letterDef>
  <workerProperties Class="AethericWonders.HostilePawnsProperties">
    <faction>TM_ElementalFaction</faction>
    <minPoints>800</minPoints>
    <options>
      <li><kind>TM_LesserFire_Elemental</kind><cost>800</cost><weight>10</weight></li>
    </options>
  </workerProperties>
</AethericWonders.EncounterDef>
```

`faction` and `kind` are names, not direct references. If the base mod renames one, that entry is skipped with one log line instead of an XML error.

## Test seam

`EncounterScheduler.Force(def, end)` starts one now, and `EncounterScheduler.ChancePerRoll(def, age, step)` returns the odds. The tests use both, and dev mode has a debug action for each encounter.
