# What we found in the base mod

Input for `/speckit-plan`. Read on 2026-12-23 from A RimWorld of Magic: Aetheric 1.7.2.118: its 1.7 Defs, and its 1.7 assembly, decompiled only to read. The C# source it ships is older than its aether system, so don't rely on that. None of this has been tried in the running game yet.

**Short answer to PRD section 9, "Is it possible as described?":** yes for the MVP, from our side only, without patching the base mod. The ghosts' cloak needs care (below).

## Charging from its aether: supported

- `TorannMagic.AetherFlow.IAetherPipeConsumer` is a public interface with two members, `CanAcceptFromPipe` and `AcceptFluidFromPipe(slot, units)`. The map's aether component finds any building comp that implements it and adds it to the pipe network. Nothing in the base mod itself uses it, so it looks meant for add-ons.
- Pumps and reservoirs push to such consumers. Crystallizers, turrets and colony hearts are served first; reservoirs and outlets come after us.
- The slot is -1 for pure mana and 0 to 3 for the other kinds. We accept all.
- The flow step runs at most every 15 ticks, so up to 4,000 steps a day. A standard pump sends at most 0.065 units of pure mana a step through conduits, about 260 a day, and more when the air holds other kinds. A standard reservoir holds 150 and empties at up to 0.77 a step.
- A step is skipped while the previous one is still being worked out in the background, so at high game speed or on a slow PC fewer steps may run and charging may take longer in game days. Measure this too; SC-003 depends on it. `StepNowSynchronously(steps)` is public and could make tests repeatable.
- First guess for a full charge at five days with one pump: **about 1,300 units**. Measure in game before fixing it.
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
