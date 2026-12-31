# What we found in the base mod

Input for `/speckit-plan`. Read on 2026-12-23 from A RimWorld of Magic: Aetheric 1.7.2.118: its 1.7 Defs, and its 1.7 assembly, decompiled only to read. The C# source it ships is older than its aether system, so don't rely on that. None of this has been tried in the running game yet.

**Short answer to PRD section 9, "Is it possible as described?":** yes for the MVP, from our side only, without patching the base mod. The ghosts' cloak needs care (below).

## Charging from its aether: supported

- `TorannMagic.AetherFlow.IAetherPipeConsumer` is a public interface with two members, `CanAcceptFromPipe` and `AcceptFluidFromPipe(slot, units)`. The map's aether component finds any building comp that implements it and adds it to the pipe network. Nothing in the base mod itself uses it, so it looks meant for add-ons.
- Pumps and reservoirs push to such consumers. Crystallizers, turrets and colony hearts are served first; reservoirs and outlets come after us.
- The slot is -1 for pure mana and 0 to 3 for the other kinds. We accept all.
- The flow step runs at most every 15 ticks, so up to 4,000 steps a day. A standard pump sends at most 0.065 units of pure mana a step through conduits, about 260 a day, and more when the air holds other kinds. A standard reservoir holds 150 and empties at up to 0.77 a step.
- A step is skipped while the previous one is still being worked out in the background, so at high game speed or on a slow PC fewer steps may run and charging may take longer in game days. Measured in T036: 13% skipped at normal speed, about half at higher speeds (research.md). `StepNowSynchronously(steps)` is public and could make tests repeatable.
- **From 1.7.2.121 (2026-12-25) the pump is much stronger:** 0.2 units of pure mana a step, about 800 a day, and about 935 with the other kinds. At normal speed no steps were skipped, at superfast 13%. Measured in the game; its code and release notes were not read. The figures in the two lines above are for 1.7.2.119. A reservoir now holds 1,500, not 150 (owner, 2026-12-25).
- Full charge: **3,400 units** (1,300 before that update; research.md, "Measured again"). When the base mod changes its flow again, scale the altar's four numbers together.
- The interface comes from their assembly, so our comp can't load without it. The bridge needs thought: a renamed interface would break the class that implements it, not just a call (FR-029).

## Aether switched off

- `AetherFlowToggleUtility.IsEnabled` (public) says whether it is on. When off, the research and aether buildings are hidden.
- `RegisterExternalAetherDef(defName)` (public) adds a Def of ours to the set that is hidden with them.

## Breaking a ghost's cloak: possible, but not for free

- **Silence grenades** (`TM_Proj_GrenadeNecroMute`, `TM_Proj_GrenadeVoidMute`): the silence effect is applied only to pawns with magic or mana, and the blast's damage worker does nothing to anything it hits. **A ghost of ours would not be affected unless we make it notice.** Options for the plan, all on our side:
  1. The ghost watches for the explosion itself (damage type `TM_AetherSilenceBlast`) within reach.
  2. The ghost samples the aether at its cell. The void grenade empties it, but the necrotic one mostly adds necrotic aether, so density alone would miss it.
- Check whether the void grenade gives ghosts its "antimagic clarity" effect, which speeds up pawns without magic.
- **Field suppressors:** `CompAetherFieldSuppressor` has public `IsActive` and `EffectiveRadius`. A ghost can check whether it is inside a working one. There are three versions (`TM_AetherFieldSuppressor`, `_Medieval`, `_Neolithic`). The mage hunters' `TM_MageHunterSuppressorDevice`, also labelled "field suppressor", is a different building.
- **Aether walls and doors** (added 2026-12-30, change C9; read in the installed version's Defs, not yet tried in the game): `TM_AetherConductingWall`, `TM_AetherBlockingWall`, `TM_AetherFilteringWall`, the doors `TM_AetherConductingDoor`, `TM_AetherBlockingDoor`, `TM_AetherFilteringDoor`, and the same three names ending in `Autodoor`. We rely on the nine names only. If one is renamed, that kind no longer breaks a cloak, and nothing else changes. Walls and ordinary doors need `TM_ArcaneConstruction` (Neolithic); autodoors also need Autodoors and `TM_AetherEngineering`.
- **Mages:** `TM_Calc.IsMagicUser(pawn)` is public, and a mage's mana can be read and spent through their magic comp.

## Elementals: suitable ones exist

- Earth, fire, water and wind, each lesser, normal and greater (`TM_LesserFire_Elemental` and so on), with the hidden, permanently hostile `TM_ElementalFaction`.
- Combat power is 800, 1,200 and 1,500. One lesser elemental is already a serious fight for a new colony, so scaling needs a floor and a playtest.
- Their pawn class (`TMPawnSummoned`) destroys itself early if `validSummoning` isn't set, and vanishes on a timer if `Temporary` is on. The base mod's own rift turns `Temporary` off and gives them an assault-colony lord.

## Names already taken

- The base mod has its own **"Portal"** building, a **"portals"** research project and an **"Elemental rift"**. Ours must always be called "aether portal" or "portal altar", never just "portal", in labels and menus.

## Other facts for the plan

- Research: `TM_AetherEngineering`. Build menu: `TM_RWoM`. Conduits link through `Custom8`.
- Crystals: `TM_ManaCrystal_Pure`, `_Necrotic`, `_Wild`, `_Anima`, `_Void`. One pure crystal takes 500 units and a day to form.
- Unrefined magicyte is `RawMagicyte`; refined magicyte has the category `TM_Magicyte`. `TM_Scrolls`, `TM_SkillBooks`, `TM_MagicEquipment` and `TM_MagicWeapons` must be excluded from theft.
- Its 1.7 XML never mentions Combat Extended. Whether Combat Extended patches the base mod's grenades is unchecked.

## The base mod's GitHub source and add-on API (added 2026-12-23)

Read, not tried in the game. These are pointers for planning; the rule stands that we don't change, copy or patch the base mod (PRD section 7).

- **Current source:** https://github.com/kelnmaari/RWoM (`main`, version 1.7.2.118 at commit `f3567b7894`, the same version as the installed copy). Unlike the source shipped with the Workshop copy, it includes the aether system, in `RimWorldOfMagic/RimWorldOfMagic/AetherFlow/`. Prefer it over decompiling, but check anything we rely on against the installed version, because `main` moves on.
- **`IAetherPipeConsumer` is meant for add-ons.** Its comment in `AetherPipeAndCrucibleSystem.cs` calls it a public extension point for add-on buildings. It isn't in the API document below, which promises compatibility only for `TorannMagic.Core`, so FR-029 still matters.
- **Add-on API:** `TorannMagic.Core/Docs/API.md`, also in the installed RWoM Core under `Docs/`. It covers spells, need-based resources, disciplines and casting checks. It says nothing about aether, grenades, suppressors or elementals.
- **Possibly useful from it:** `TMResource.IsMagicUser`, `TryGetLevel` and `TryConsume` read and spend a mage's mana, for the first opening and for breaking a cloak. `IsMagicUser` there only means the pawn has mana, not that it has a class. Compare with `TM_Calc.IsMagicUser` before choosing.
- **Answers from the base mod's author (2026-12-24, passed on to us; not tried in the game):**
  - **`IAetherPipeConsumer`:** confirmed as a public extension point for add-on buildings. Any building comp that implements it is found and fed by connected `TM_AetherConduit` networks (slot -1 for pure mana, 0 to 3 for the other kinds). They said it lives in `TorannMagic.dll`, but in the installed version it is in `TorannMagic.Core.dll` (found in T035), so the bridge references both. They plan to keep its signature stable and may offer something in Core later. That is a plan, not a guarantee, so FR-029 still applies.
  - **Silence grenades** (their answer then; see the update below)**:** there is no official event yet. They suggest a Harmony postfix on `TorannMagic.AetherFlow.Projectile_AetherSilenceGrenade.DetonateSilenceGrenade(Map map, IntVec3 center, bool isVoidCollapse, float radius, float muteSeverity, float manaBurnFraction)`, which returns the number of mages silenced. That would be patching the base mod, which PRD section 7 rules out, so don't use it without the owner's say.
  - **The blast** uses damage type `TM_AetherSilenceBlast` (no physical damage) and gives affected casters the hediff `TM_AetherSilenceHD`. This fits option 1 under "Breaking a ghost's cloak": the ghost watches for the explosion itself. Plan on that for now.
  - **They offered to add an official event** and asked what it should carry. We'd need the map, center, radius and void or necrotic, fired on every detonation even when no mage is affected, because our ghosts have no magic. 
  - **Update (owner, 2026-12-25): the event exists** since 1.7.2.119, in RWoM Core: `RWoMEvents.AetherSilenceDetonated`, with the map, center, radius and grenade kind. **We stay with option 1.** The game itself tells the ghost about the explosion, and that is built and tested. The event tells us nothing more, and depends on the base mod's names just as much, so it isn't clearly sturdier. It is the thing to switch to if a base mod update ever renames the blast's damage type: the us6 grenade tests would show that.
