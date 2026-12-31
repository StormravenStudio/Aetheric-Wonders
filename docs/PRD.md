# Aetheric Wonders — Product Requirements Document

**Status:** Approved by the customer on 2026-12-22.

_Name chosen by the customer, 2026-12-22. Product level only: what the player experiences and why. Technical decisions belong in the specs._

## 1. Summary

Aetheric Wonders is an add-on for **A RimWorld of Magic: Aetheric** (called "the base mod" below), and the home for everything we add to it. Its first feature is the **aether portal**: a portal on a stone altar, charged with the base mod's own aether. Open it, and a group of colonists steps through to a random, unoccupied spot somewhere on the planet. A portal back stays open for three days. Get everyone home in time, or they walk.

Leaving a portal open is a gamble. In the first version, hostile elementals may slip through at either end, and cloaked ghost thieves may sneak in and run off with your materials. Later updates add visions on the way across, raids through the portal, and more.

RimWorld 1.7 only. Needs the base mod. The base mod's author has told the customer that they support add-ons for it.

## 2. Goals

- A reason to explore the planet without a long caravan trip, with a clock that makes every trip exciting.
- A real use for the aether a colony gathers and stores: better aether flow means more trips.
- Risk the player can manage: choose how long to stay, stabilize the portal, upgrade it, or shut it.
- Feels like part of the base mod: same aether, same buildings, same research.

## 3. Non-Goals (v1)

- Choosing where the portal leads.
- Travel between two colonies, or to other factions' settlements.
- Sending mechanoids, golems, vehicles, prisoners or guests through.
- The kind of aether (Void Haze, Anima Grace and so on) changing how the portal behaves.
- Special places that only the portal can reach.

The last two and most of the third are wanted later: see section 10.

## 4. Target Platform & Dependencies

| Item | Decision |
|---|---|
| RimWorld version | 1.7 only (studio policy) |
| Hard dependency | A RimWorld of Magic: Aetheric (https://steamcommunity.com/sharedfiles/filedetails/?id=3823345404) and everything it needs, including Harmony |
| Soft dependency | Combat Extended: must work with it and without it. It isn't needed to run the mod (owner, 2026-12-22) |
| DLC dependency | None required. With Royalty, psycasters can also open the portal for the first time |

## 5. Core Mechanic

### 5.1 Getting the portal
- It unlocks with the base mod's **Aether engineering** research.
- The portal rests on a large **stone altar** that takes a lot of materials and work to build.
- **First opening:** once the altar is built, mages have to channel on it, or psycasters meditate by it, until the portal tears open for the first time. This is done once per altar.

### 5.2 Charging
- The altar charges with aether, using the base mod's own storage and charging (its pumps, conduits and reservoirs) rather than a new system of ours.
- After the first opening, a trip needs only a **full charge**. Any colonist can then switch the portal on.
- Each trip starts a **cooldown** while the altar recharges: about **five days** with normal aether flow, and less with good flow. The altar shows how long is left.

### 5.3 The trip
- **Who can go:** colonists, slaves and colony animals, with whatever they can carry.
- **Where it leads:** a new random, unoccupied spot each time, anywhere on the world map they could walk home from. Never an island, open water, or anywhere people can't live.
- **What's there:** most of the time, a normal map for that place, just as if a caravan had travelled there. They can explore, hunt, mine and gather. Now and then there's something special: ruins, treasure or trouble.
- Everyone arrives together beside the portal back.

### 5.4 Coming home
- The portal back stays open for **three days**. The time left is always visible, with a warning when it's running low.
- While it's open, travellers can go both ways and carry loot home. Downed colonists can be carried through.
- **Stabilizing:** feeding aether crystals to the portal on the far side keeps it open longer, up to a limit.
- **Closing it early:** the player can shut the portal from home at any time, for example to cut off something coming through.
- **When it closes,** anyone still there is stranded. They aren't hurt or lost: they can form a caravan and walk home like any other.

### 5.5 What can go wrong
Every trip carries some risk while the portal is open.

- **Elementals:** hostile elemental beings from other planes can come through at either end, home or away. The longer the portal has been open, the higher the chance, so stabilizing it is a gamble.
- **Ghost thieves:** ghostly beings slip in through the portal and steal materials from the colony: magical crafting materials, gems, ore, leather, cloth, unrefined magicyte, gold and silver. They never take weapons, armour, scrolls, books or anything a colonist is wearing. They never attack; they only want to grab something and get back through the portal. They're fast until they pick something up, then slower.
  - **Cloaked:** they take no damage until the player disables their cloak, with the base mod's aether silence grenades or field suppressors, or with a mage.
  - **Uncloaked:** they're very tough, but enough damage makes them drop what they're carrying.
  - **Back through the portal:** whatever they still carry is gone. If the portal closes first, a ghost drops its loot and fades away _(our assumption)_.
  - The safety upgrades (5.6) make them rarer. The third makes them really rare, but not impossible.
- **Visions:** each traveller has a rare chance of seeing something on the way. A **terrifying** vision means a bad mood for a few days. An **inspiring** one means a good mood or an inspiration.
- **Raid through the portal (rare):** one of the base mod's hostile magic factions locks onto the colony's open portal. The player gets a warning and a little time, then chooses:
  - **Fight:** set up defences and meet the raid as it comes out of the portal.
  - **Push back:** mages try to break the lock. Stronger mages have a better chance, but it can fail.
  - **Collapse the portal:** always stops the raid. The cooldown starts, and anyone still on the far side has to walk home.

### 5.6 Upgrades
- The altar can be upgraded in **three steps**, each costing more materials and aether crystals.
- Each step makes elementals, ghost thieves, raids and terrifying visions rarer. Inspiring visions stay as likely as before.
- Each step shows on the altar as glowing runes or crystals.

### 5.7 Mod options
- Length of the cooldown.
- How long the portal back stays open.
- An on/off switch for each encounter. The customer asked for one for the ghost thieves, since some players may find them annoying; we suggest the same for the others.

### 5.8 Look
- A round stone altar with glowing runes, and a swirling blue-violet portal above it, about 3 by 3 tiles. The customer has agreed to this for a mock-up and shapes the final look in art rounds.
- **New portal look (customer, 2026-12-24, after the first mockups):** this replaces the swirling blue-violet portal. The portal is a ragged, uneven tear in space, black inside, with a bright white-gold edge and wispy trails. The altar is drawn at an angle so its side shows, and the crystals are chunky and simple. The altar's runes glow gold and are math symbols rather than made-up runes. Everything uses thick outlines, flat colours and little shading.
- **Newer direction being mocked up (customer, 2026-12-24, after the second mockups):** the portal lies flat inside the altar like a pool, with a black hole in the middle, a starry background and ripples. Every altar block has a raised gold math symbol. Crystals float around the altar instead of sitting on it. The portal back on the far side looks like a rippling puddle, sky blue with a little white, as if looking up at the sky. **Style (customer, 2026-12-24, after the third mockups):** the altar, portal and crystals match the customer's own reference pictures, with their full detail, shading and glow, and the crystals are held by metal rings and gold chains. The simpler, flatter version looked too cartoonish. The customer likes the fourth mockups, made this way. The puddle gets a gold outline, ripples around it and a full 2 by 2 tiles, so players can find their way back. For the time being, this takes the place of the standing tear above.
- **Ghost thieves (customer, 2026-12-22):** a hooded, floating figure with no legs and overlong arms and fingers. Only glowing eyes show inside the hood. While cloaked, it's almost see-through, purple and wispy. With the cloak broken, it's blue, solid and wrapped like a mummy, with a wispy, tattered hood.
- **New ghost thief look (customer, 2026-12-24):** this replaces the look above. A hooded cloak with glowing eyes and no arms, a rounded body inside it and a short wispy end, so it's clear which tile it stands on. While cloaked, it's very see-through purple, with the darker body showing inside so players know where to aim. With the cloak broken, it's solid blue. What it steals floats in front of it.
- Creatures follow the classic RimWorld style: simple shapes, simple shadows and few colours.
- **Hand-drawn art (customer's wish, agreed by the owner, 2026-12-22):** the customer would like to draw the final art herself, from concept pictures we make out of her ideas. The dev side makes the concepts and lists the files needed (names, sizes, views). Placeholders cover the build meanwhile, so nothing waits on her drawings. She can change her mind about any piece.
- All art is our own. We don't reuse the base mod's art unless its author says we may.

### 5.9 Built in steps (owner, 2026-12-22)

The mod is built and playtested in steps.

| Step | What it delivers |
|---|---|
| **1. MVP** | **The portal:** the altar, opening it for the first time, charging and cooldown, the trip to a random spot, the timed portal back, and walking home if you miss it (5.1 to 5.4, without stabilizing), with mod options for the cooldown and the time open. **Two encounters:** elementals and ghost thieves (chosen by the customer, 2026-12-22), built on a shared base that later encounters plug into. **The safety upgrades (5.6),** which make both rarer. |
| **2. Staying longer** | Stabilizing with crystals (5.4). |
| **3. More encounters, one after another** | The rest, in the customer's order, plus new ones as she thinks of them. |

- **Encounter order:** 1. elementals, 2. ghost thieves (both in the MVP), then, unless the customer says otherwise, 3. visions, 4. raid through the portal, 5. eldritch tentacle.
- **Notes for the dev side (owner's request):**
  - Get the portal and the timed return working first, then the encounter base, then the two encounters.
  - Build the encounter base so more encounters can be added without reworking the portal. It covers when one can happen, how likely it is, the warning, the player's choices, and switching it off.
  - Ideally, encounters are defined entirely in XML, so a new one is just an additional XML file, launched as the customer decides on it. This holds only if the architecture allows it. Please say during planning how far that can go, and which of the five would need something more.
- The owner confirmed the safety upgrades for the MVP (2026-12-22). The first opening, charging, cooldown and mod options in the MVP, and stabilizing in step 2, are our reading of the owner's outline.
- **One mod for everything (owner, 2026-12-22):** this mod is the home for all our add-ons to the base mod. The next one is a unicorn and a nightmare (section 10), so the structure should leave room for more than the portal.

## 6. Starter Content

_Draft for review. The altar, the return portal and the first two encounters come in the MVP, the rest later (section 5.9)._

| Item | What it is |
|---|---|
| Portal altar | The building at home: charged, opened, upgraded in three steps |
| Return portal | Appears on the far side for three days; takes crystals to stay open longer |
| Elementals | The hostile beings that come through. Whether the base mod already has some that fit, or we make our own, is open (section 9) |
| Visions | One terrifying and one inspiring to start with |
| Portal raid | The rare event in section 5.5 |
| Eldritch tentacle | A horror's tentacle tries to push its way through the open portal. Details to be worked out with the customer |
| Ghost thieves | Ghostly beings slip in and steal materials. They can't be hurt until their cloak is broken (5.5) |

## 7. Compatibility

- **We never alter the base mod (owner's rule, 2026-12-22).** Everything we make is an extension in our own separate mod. We don't change, copy or re-publish any of the base mod's files, or those of the mods it needs. The dev side may read them, including decompiling, to learn how to connect to them. No Harmony patches on their code either: if something needs patching, it's done on our side, in our own mod.
- **The base mod changes over time,** and it isn't ours. An update to it could break the portal, so we need to keep up with it.
- **Aether switched off:** the base mod lets players turn its whole aether system off. The portal then can't charge or open, and the altar says why. Nothing else breaks, and no one gets stuck by it: a portal back that's already open keeps its normal time.
- **Combat Extended is a compatibility requirement from the MVP on.** Encounters play fair with and without it, and are tested both ways.
- Works with modded animals and with what other mods add to normal maps.

## 8. Success Criteria

_Each applies from the step that delivers it (section 5.9)._

- Loads cleanly with no errors in the dev console, with the base mod, and with or without Combat Extended and the DLCs.
- The altar can be researched, built, and opened the first time by mages (and by psycasters with Royalty).
- It charges from the base mod's aether, and charges faster with better flow.
- A trip never leads to an occupied spot, an island or a place nobody can live.
- Colonists, slaves and animals can go there and back with what they carry, for as long as the portal is open.
- Crystals extend the time, up to the limit.
- When the portal closes, anyone left behind can form a caravan and walk home.
- Ghost thieves take only what's listed, can't be hurt while cloaked, and drop their loot when they take enough damage.
- Elementals, visions and the raid event happen as described, and each upgrade makes the bad ones rarer.
- All three answers to a raid work: fighting, pushing back and collapsing the portal.
- The mod options work.
- Saving and loading at any point in a trip loses no one, and the time left stays right.

## 9. Open Questions

**For the owner:**
- **Is it possible as described?** For the MVP: charging from the base mod's own aether storage, and its silence grenades and field suppressors breaking a ghost's cloak. Later: raids from its magic factions. We've only seen the base mod's guide and update notes, not the mod itself. The owner has subscribed to the base mod and the mods it needs (2026-12-22), so the dev side can check this in the downloaded copies.

**Decided by the owner (2026-12-23):**
- **Release plan:** the MVP goes on the Workshop once the customer has approved its playtest, without waiting for step 2.
- **Elementals:** the base mod's own, only referred to, with nothing copied.

**Approved change (2026-12-24): usable before the Industrial era.** Asked for by the customer, agreed by the owner for the MVP.
- Building the altar and opening the portal unlock with the base mod's **Magic Circle** research. This replaces "Aether engineering" in section 5.1.
- The portal has to work for Neolithic and Medieval colonies. The base mod's standard pumps, conduits and crystallizer need Industrial research. It also has Neolithic and Medieval versions, but they only show up with Medieval Overhaul. Without that mod, an earlier colony needs another way to charge the altar and to pay for the early upgrades.
- **Charging (customer, 2026-12-24):** at first, mages channel into the altar or psycasters meditate by it to charge each trip. Any psycaster can do it, whatever their meditation focus type. Mages charge it the way the base mod's mana siphon works: they give some mana, keep some for themselves, and rest before giving more. The base mod's Mana storage research (Medieval) is the next step, and pumps and conduits come with Aether engineering. This adds to sections 5.1 and 5.2. How Mana storage helps is still to be worked out by the dev side.
- **Upgrade costs (customer, 2026-12-24):** the first safety upgrade costs magicyte. Only the later two need aether crystals.
- **Stabilizing (customer, 2026-12-24):** this means the portal stays open longer (5.4), and comes in step 2. The customer's idea for its research: a first one at Portals and another at Aether engineering.
- The customer approved the scenario list for the MVP on 2026-12-24.

**Approved changes (2026-12-25): surprises in the portal.** Asked for by the customer, agreed by the owner for the MVP.
- On rare openings, a giant eye stares back out of the portal instead of the black hole, until the portal closes. It only changes the look: the trip works as normal.
- A few other surprise pictures work the same way, picked at random, so it isn't always the eye. The customer chose three: an endless yellow corridor (the Backrooms), Earth, and a purple void planet with tentacles.

**Decided by the owner (2026-12-25): Combat Extended is on hold** until it has an official RimWorld 1.7 release.
- The first version doesn't wait for it, and isn't tested with it. This replaces the Combat Extended requirement in sections 7 and 8 for now.
- Until it has been tested, we don't say that the mod works with Combat Extended.
- Once the official 1.7 release is out, we test with it and fix what's needed in an update.

**Our choices, accepted by the customer with her sign-off (2026-12-22):**
- If the portal closes before a ghost gets back to it, the ghost drops its loot and fades away.
- Every encounter can be switched off in the mod options, not only the ghosts.
- The three days are the starting time, and crystals add to it.
- Only one trip at a time, and one altar per colony.
- The cooldown starts when the portal closes.
- The player can close the portal early.
- The details of the raid event: the warning, mages can fail, and what collapsing costs.
- Prisoners can't go through.

**Balance, tuned in the playtest:** build and upgrade costs, how long the first opening takes, how much time a crystal adds and the most it can reach, how often each event happens, how strong elementals and raids are, how much each upgrade helps, and the mood amounts.

## 10. Out of Scope / Future Considerations

- **Unicorn and nightmare** (customer, 2026-12-22): two boss-strength creatures that are very hard to tame. The unicorn cleans aether, the nightmare corrupts it. Planned separately as a later feature of this mod.
- **Portable shield generators** (approved by the customer, 2026-12-23): the Halo Rig, a pack a colonist carries and puts down in the field, and the Marching Bulwark, a slow golem that carries a shield. Planned separately as a later feature of this mod, after the portal's first version. At first, the golem can only go through the portal powered down and packed up, carried by an animal, because of magical interference.
- **Combat Extended support**, once it has an official RimWorld 1.7 release (owner, 2026-12-25).
- **Mechanoids and golems** through the portal, once tested (customer, 2026-12-22).
- **Vehicles**, if we ever make magical ones (customer, 2026-12-22).
- **The kind of aether matters:** for example, Void Haze makes a trip riskier and Anima Grace makes the portal steadier (agreed for later, 2026-12-22).
- **Places only the portal can reach** (customer, 2026-12-22).
- **The Aetheric plane:** the customer says the base mod's author is looking at adding one. If they do, the portal could lead there (customer, 2026-12-22).
- **Magical traps** that break a ghost's cloak (customer, 2026-12-22).
- **Loot from elementals:** an elemental killed in a fight drops something worth it; one that vanished with the portal drops nothing. What they drop is still to be settled (customer, planned for later by the owner, 2026-12-30).
- **More encounters:** the customer will suggest others over time. Each is added to the series in section 5.9.
