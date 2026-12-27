# Contract: the bridge to the base mod

The only code that touches the base mod's types is `AethericWonders.Bridge.dll` (constitution II, FR-027, FR-029). The main assembly sees only `IBaseModBridge`, through `BaseMod.Bridge`. That is never null: without the real bridge it is `MissingBridge`, where every area is unavailable.

## Interface

| Member | Uses in the base mod |
|---|---|
| `bool Available(BridgeArea area)` | areas: `Aether`, `Mana`, `Suppressors`, `Elementals`, `PumpReadout` |
| `bool AetherEnabled` | `AetherFlowToggleUtility.IsEnabled` |
| `bool HasMana(Pawn)` | `GetCompAbilityUserMagic`, `IsMagicUser`, `Mana` |
| `float ManaLevel(Pawn)`, `float ManaMax(Pawn)` | `Need_Mana.CurLevel`, `MaxLevel` |
| `bool TrySpendMana(Pawn, float)` | `Need_Mana.CurLevel`. Never goes below 0 |
| `bool InActiveSuppressor(Map, IntVec3)` | `CompAetherFieldSuppressor.IsActive`, `EffectiveRadius` |
| `void ReadPumpSteps(Thing altar, record)` | every pump on the altar's pipe network: `CompAetherPump.LastStepTransferred`, `IsActive`, the air density where it draws |
| `void PrepareSummoned(Pawn)` | `TMPawnSummoned.validSummoning`, `Temporary` |

In the other direction, `CompAetherIntake` implements the base mod's `IAetherPipeConsumer` and passes what it gets to the altar:

- `CanAcceptFromPipe` → `altar.WantsAether`
- `AcceptFluidFromPipe(slot, units)` → `altar.AddCharge(units, ChargeSource.Pipes)`, which returns how much it took. Every slot counts the same.

Defs of the base mod that we refer to by name:

- **In our XML**, needed for the mod to work at all: `TM_MagicCircle`, `TM_RWoM`, `TM_Magic`, `RawMagicyte`, `TM_ManaCrystal_*`.
- **Looked up in code**, allowed to be missing: `TM_AetherSilenceBlast`, `TM_ElementalFaction`, the elementals' pawn kinds, and the names in the theft list.

## Rules

- No call throws. The first failure in an area is logged once, with the area and the base mod's version, and the area becomes unavailable until the game restarts.
- Checked at startup, in one small method per area, so that a change in the base mod shows up in the log and not in the middle of a trip.
- The bridge has no game logic and saves nothing.
- No Harmony patches in it, ever.

## What the player sees if an area is lost

| Area | Effect |
|---|---|
| The whole bridge | The altar says that it can't work with this version of the base mod. An open trip runs its normal time, people can cross and walk home, and the far map stays as usual |
| `Aether` | No charging from pipes and reservoirs. Mages and psycasters still work |
| `Mana` | Mages can't channel or break cloaks. Psycasters and pipes still work |
| `Suppressors` | Suppressors don't break cloaks. Grenades and mages still do |
| `Elementals` | That encounter never happens |
| `PumpReadout` | The mod options suggest no pipe-charge setting. The slider still works |

The altar's inspect text names what isn't working.
