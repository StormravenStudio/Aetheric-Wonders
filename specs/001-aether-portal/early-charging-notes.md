# Charging before the Industrial era: what we found in the base mod

Input for `/speckit-plan`, for change C1 (spec, Clarifications, 2026-12-24). Adds to [base-mod-notes.md](base-mod-notes.md). Read on 2026-12-24 in the installed 1.7 Defs and in the base mod's GitHub source (`main`, which may be newer than the installed copy). **None of it has been tried in the game.** Check the code parts against the installed version first.

## Research

- `TM_MagicCircle`: Neolithic, needs `TM_ArcaneFundamentals`, which needs `TM_ArcaneConstruction`.
- `TM_ManaStorage` and `TM_Portals`: Medieval, each needs only `TM_ArcaneConstruction`.
- `TM_AetherEngineering`: Industrial. Unlocks the standard pump, conduit, outlet, crystallizer and field suppressor.

## Mana storage: a reservoir beside the altar

- `MapComponent_AetherFlow` joins pipe buildings that touch along an edge into one network. Conduits aren't required, and add-on consumers (`IAetherPipeConsumer`) are included. So a `TM_AetherReservoir` touching the altar should feed it directly.
- A reservoir in its default mode pushes stored aether to such consumers at up to 0.77 units a step. It held 150 then, and holds 1,500 since the base mod's update of 2026-12-25.
- **Filling it is the weak part.** Without pumps it takes aether from the air at its own cell. In the default mode it only does so above 130% density. In its "siphon in" mode it takes from 6% up, but then doesn't feed the network, so the player would have to switch modes.
- The mountain's heart ley-tap (also Mana storage) raises the air to 135% under overhead mountain. That could keep a reservoir there filling by itself, slowly. The windmill makes no aether; it catches flow and speeds up workbenches.
- A reservoir costs 2 industrial components and steel. An early colony has to buy or find the components.
- **Measure in game:** how long a charge takes with one reservoir beside the altar, with and without a ley-tap. If it hardly helps, bring it back as a design question instead of quietly adding a system of our own.

## Pumps before Aether engineering

- `_Neolithic` and `_Medieval` pumps, conduits, outlets and crystallizers exist. The base mod's `MO_AetherFlow_Patch.xml` takes them out of the build menu unless Medieval Overhaul is active.
- Pump `transferRatePerStep`: 0.22 standard, 0.14 Medieval, 0.08 Neolithic.

## Mages: how the mana siphon does it

- `CompManaSiphon` and its donate job (in the base mod's Odyssey content) are the pattern the customer asked for. Write our own; don't copy the code.
- A mage may start only when their mana is full. They must be awake, undrafted, and have the `TM_Magic` work type switched on.
- They pay 0.01 of mana a second until they reach the share they keep (20%), or have given 80% of their capacity. Starting from full, these are the same point, so one setting is enough for us.
- Mana is `Need_Mana`, reached through the pawn's magic comp.

## Psycasters: any focus type

- The game's focus types are Dignified (needs a royal title), Natural (tied to tribal backstories), Artistic (not for tribal childhoods), Morbid, Minimal, Flame, and Void (Anomaly). The Defs of these don't settle on their own which one every psycaster can use.
- The base mod's author suggests the game's own `CompProperties_MeditationFocus` with several types, or Minimal as a fallback.
- **Suggestion for the plan:** a job of our own at the altar that checks only for a psylink. Then focus types don't matter, and modded ones can't lock anyone out. A focus comp can be added on top if meditating there should also restore psyfocus well.
- Check that nothing breaks without Royalty.
