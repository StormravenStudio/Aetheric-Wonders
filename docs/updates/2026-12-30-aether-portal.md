# Aetheric Wonders: ghosts through walls, tethered elementals (30 December 2026)

## What we're building
The aether portal for A RimWorld of Magic: Aetheric. This is what changes in the third test version, all of it from your second try.

## Changes
- **Ghosts go through walls.** With all the goods indoors, the thieves could steal nothing. Now a cloaked ghost glides in a straight line through walls, closed doors and rock, takes its loot and glides back.
- **Aether walls and doors are your defence.** A ghost that goes through one gets in, but its cloak breaks. From then on walls stop it, it can be hurt, and it has to leave by the doors, which open for it.
- **Tag.** A mage has to reach the ghost to break its cloak. There is no cast any more: it breaks the moment they stand next to it. A ghost with empty hands is faster than most colonists, so get in its way, or catch it when it's slower with its loot.
- **More ghosts.** 2 below a colony wealth of 50,000, then 3, 5, 6 and up to 8 from 500,000.
- **What one ghost takes** is now a range, 300 to 700 silver's worth. Only the value counts, however big the stack is.
- **New mod options** for the number of ghosts at each wealth step and for that range.
- **How often they come.** Without upgrades, ghosts come about 20% a day and elementals about 5%.
- **Elementals are tethered to the portal.** When it closes, those that came through it vanish and leave nothing behind. That's your way out if one is too strong. It costs you the rest of the trip, and anyone still away has to walk home. Elementals that somebody summoned stay.

## What we tested today
We ran automatic tests inside the game for all of this: walls, doors and rock, every kind of aether wall and door, saving while a ghost is inside a wall, very large stacks, and elementals at both ends of the portal.

Not tested with your own mods: the woven baskets from Adaptive Primitive Storage, and Ogre Stack. Please watch whether ghosts can take things out of the baskets.

## Issues we found (and fixed)
- Saving while a ghost was inside a wall made the wall disappear. The wall now stays.
- A ghost could jump back to where it had been when its cloak broke.
- A ghost could slip between two aether walls at an open corner with its cloak on.

## Decisions you made today
- Aether walls and doors break the cloak instead of keeping ghosts out.
- Ghosts at 20% a day and elementals at 5%, just as strong as before.
- Loot from elementals comes in a later version. We'll ask you what they should drop.

## Where this leaves the aether portal
The third test version follows once the last checks are done.
