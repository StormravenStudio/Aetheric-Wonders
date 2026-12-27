# Aetheric Wonders: the aether portal (26 December 2026)

## What we're building
A portal for A RimWorld of Magic: Aetheric. You research Magic Circle, build a stone altar, and mages (or psycasters, with Royalty) fill it with mana to open it. A group goes through to a random place in the world, and has three days to come back through a puddle of sky on the other side. Then the altar has to charge again, by mages or, much faster, by aether pumps and reservoirs.

Built for this first version:
- The altar, the trip there and back, and walking home for anyone who misses the way back.
- Charging by mages, psycasters, pumps, conduits and reservoirs.
- Elementals that can come through, and cloaked ghost thieves that steal materials.
- Three safety upgrades that make those visitors rarer.
- Now and then, a surprise picture in the portal instead of the black hole: an eye, the Backrooms, Earth, a void planet or a blocky world.
- Mod options for charging, the time the portal stays open, and the ghosts.

The altar, portal, puddle, ghosts and surprise pictures use the finished art made with AI image generators, yours from our prompts. Your three button icons are in too, with white behind your Break cloak drawing so it shows on the dark button.

## What we tested today
We ran the automatic tests inside the game, with all the DLCs and with none. They cover building and opening the portal, trips, charging, both kinds of visitors, the upgrades, the options and how things look.

## Issues we found (and fixed)
- A crying or giggling baby could not be sent through the portal or brought home. Now they can.
- A carried prisoner could be taken through the portal, which isn't meant to happen.
- The altar could be built from magicyte instead of stone.
- Stone blocks of some kinds weren't counted when delivering to the altar.

## Decisions you made today
- "Break cloak" is a button on the cloaked ghost, not on your mages: the nearest mage who can do it goes. With a mage selected, you can also right-click the ghost.
- A fifth surprise picture, the blocky world.

## Where this leaves the aether portal
It's ready for you to try: the test version comes with its own instructions.

The newest version of A RimWorld of Magic: Aetheric (1.7.2.128) shows the same red error of its own twice when the game starts, about its hidden stone aether trough. That isn't from the portal, and we haven't changed anything of theirs.

Good to know:
- The first opening also gives the first full charge.
- If someone stays camped on the other side after the portal closes, that place can be raided like any other camp.
- Combat Extended is not supported for now, until it has an official RimWorld 1.7 release.
- Before removing the mod, close the portal and bring everyone home. The far-off place can't load without it.
