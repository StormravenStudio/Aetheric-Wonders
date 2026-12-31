# Feature Specification: Aether Portal (MVP)

**Feature Branch**: `001-aether-portal`

**Created**: 2026-12-23

**Status**: Draft

**Input**: The approved PRD, `docs/PRD.md` (approved by the customer on 2026-12-22), step 1 "MVP" in section 5.9. Every rule and number below comes from it unless it is listed under Assumptions as a decision we made. "The base mod" is A RimWorld of Magic: Aetheric. What we found by reading it is in [base-mod-notes.md](base-mod-notes.md).

## Clarifications

### Session 2026-12-23

Answered by the dev side. The first four affect play, so the customer checks them in the scenario review.

- Q: What counts as a place people can live, given how harsh some of the planet is? → A: Any place where the game would let a colony settle, in any climate. The message when the portal opens names the kind of land and the temperature there, so the player can prepare or leave it be.
- Q: What happens to animals and items left on the far side when the portal closes? → A: Animals can't travel alone, so the far map stays while any colony animal is on it, until they are fetched or the player gives them up. Items lying there go with the map once it is removed, as on any abandoned map.
- Q: Can babies and small children go (Biotech)? → A: Yes, they count as colonists. Those who can't walk are carried through, like the downed.
- Q: Do colonists and turrets shoot at cloaked ghosts by themselves? → A: No, as it would only waste shots. They do once the cloak is broken.
- Q: Which elementals, and when is the MVP released? → A: The base mod's own elementals, and a Workshop release once the customer has approved the MVP's playtest. The owner agreed to both on 2026-12-23. The elementals are only referred to, nothing is copied, and the release doesn't wait for step 2.

### Session 2026-12-24 (change C1: usable before the Industrial era)

Asked for by the customer and agreed by the owner for the MVP. It replaces two rules in the PRD: the research (5.1), and that later trips are charged only through the pipes (5.2). See "Approved change (2026-12-24)" in PRD section 9.

- Q: Which research unlocks the altar? → A: The base mod's Magic Circle (Neolithic), for building it and for opening the portal. Aether engineering is no longer needed.
- Q: How does a colony without pumps charge it? → A: Mages channel into the altar, or psycasters meditate by it, for each trip. The base mod's Mana storage research (Medieval) is the next step, and pumps and conduits with Aether engineering are the fastest way.
- Q: How do mages charge it? → A: The way the base mod's mana siphon works: they give some mana, keep some for themselves, and rest before giving more.
- Q: Which psycasters can use the altar? → A: Any psycaster, whatever their meditation focus types.
- Q: What does Mana storage add? (dev side) → A: It unlocks the base mod's aether reservoir. A reservoir built right beside the altar feeds it without conduits. Read in the base mod's code, not yet tried in the game: see [early-charging-notes.md](early-charging-notes.md).
- Q: What style is the art, after mockup round 1? → A: Simple, as in RimWorld: a thick dark outline, flat colours, little shading and little detail. The portal is a ragged, uneven tear in space, black inside, with a bright white-gold edge and wispy trails (it replaces the blue-violet swirl). The altar is drawn at an angle with its side showing, so it looks solid. Its runes glow gold and are math symbols, clear at the front and indistinct towards the back. The crystals are chunky, with a few flat faces. Sizes and positions are settled once a mockup is approved.
- Q: What changed after mockup round 2? → A: A new direction, settled after round 4 (below). It replaces the standing tear above, along with the crystals on the altar and the symbols that fade towards the back. The angled altar stays.
  - The open portal lies flat inside the altar like a pool: a black hole with a white-gold ring, a starry background and ripples. Closed, the altar is an empty, plain grey stone basin.
  - Every altar block has a raised gold math symbol.
  - Crystals float around the altar. They show the upgrades: two, then four, then four with everything glowing brighter.
  - The way back on the far side looks like a rippling puddle, sky blue with a little white, as if looking up at the sky.
- Q: What changed after mockup round 3? → A: The simple, flat style is dropped for the altar, portal, crystals and puddle: the customer found it too cartoonish. They now match her own reference pictures, with their detail, shading and glow. The layout from round 2's answer stays, with the crystals in metal rings on glowing gold chains. Mocked up in round 4 (see below).
- Q: Which ghost look? → A: The one from mockup round 1, approved by the customer: cloaked, purple and see-through; cloak broken, blue and wrapped. (Replaced after round 5, see below.)
- Q: What came out of mockup round 4? → A: The customer likes it. The altar (closed and open), the black hole, the crystals on chains and the three upgrade looks are settled. Only the puddle changes: a gold outline, ripples around it and a full 2x2 tiles, so that the player can find the way back. Mocked up in round 5, waiting for the customer's reply.
  - **Sizes to build from**, in tiles, measured from the middle of the altar as drawn, side included, which is not necessarily the middle of the footprint (x right, y down): altar 2.86 x 2.55 on a 3x3 footprint; back crystals 0.81 x 1.49 at (-1.87, -1.82) and (+1.91, -1.82); front crystals 0.89 x 1.68 at (-1.95, +1.21) and (+1.98, +1.21); everything together about 4.82 x 4.61.
  - **Symbols**, clockwise from the back: ≠ λ ∫ √ Δ Ω π (front) ÷ Σ ∞ φ ±.
  - **Puddle in round 5:** a 2x2 footprint, drawn 2.29 x 2.03 with its outline and 3.22 x 2.96 with the ripples.
- Q: What changed after mockup round 5? → A: The puddle's clouds become softer and simpler, just hints of white, and its gold rim wispier but still bright enough to find. Its size and ripples stand.
- Q: What do the ghosts look like now? → A: A new look from the customer's own pictures replaces the one from round 1: a hooded cloak with two glowing eyes in a dark hood, no arms, a rounded inner body and a short wispy end, so that it's clear which tile it stands on. Cloaked, it is purple and so see-through that the ground shows, with the darker body visible inside. With the cloak broken, it is solid blue, without wrapping. What it steals floats in front of it.
- Q: Who makes the final pictures of the puddle and the ghosts? → A: The customer, from prompts we send (art kit 1). A picture sent back as finished is approved. We cut it out, scale it, mirror the ghost's right side for the left, make the cloaked ghost see-through, and draw the gold ripples around the puddle ourselves. Until then, the build uses placeholders.
  - **Starting values for the ghost** (dev side, to adjust to the customer's pictures), in tiles: front and back 0.93 x 1.50, sides 0.69 x 1.48, the same in both states. Loot about 0.6 wide, at waist height. Opacity when cloaked: hood and cape 0.42, lower cloak 0.30, inner body about 0.7, outline 0.82, hood opening 0.80, eyes 1.0. Cloak broken: fully opaque.
- Q: Is the scenario list right? → A: Yes, all of it, with our choices and the C1 additions (customer: "All good.").
- Q: What does "stabilizing" mean? → A: The portal stays open longer. It is step 2 of the build order, with its research at Portals and Aether engineering.
- Q: What do the early upgrades cost? → A: The first costs magicyte. Only the later two need aether crystals.
- Q: How does the player find the way back, besides its look? (dev side, because it matters to the customer) → A: While a trip lasts, one click takes the camera to the portal back. Added after the customer approved the scenario list, and mentioned to her with mockup round 5.

### Session 2026-12-25 (Combat Extended on hold)

Decided by the owner. It overrides every mention of Combat Extended below.

- Q: Is the first version tested with Combat Extended? → A: No. It is on hold until it has an official RimWorld 1.7 release. US5 scenario 7, US6 scenario 15 and the Combat Extended parts of FR-028 and SC-007 are set aside: not passed, not deleted. Until it has been tested, nothing says that the mod works with it.

### Session 2026-12-24 (questions from writing the tests)

Answered by the dev side.

- Q: Do ghosts steal components, which mining can yield? → A: No. "Ore" means raw resources from mineable rock, not manufactured things.
- Q: Do mages do the first opening by themselves? → A: Yes, by the same rules and the same switch as charging.
- Q: Can an upgrade be built while the portal is open? → A: Yes. The odds always use the altar's step at that moment.
- Q: Which animals "can't be led"? → A: Those the game's own rules won't let a group take through a portal.

### Session 2026-12-25 (measured in the game, T036)

Answered by the dev side. Figures in [research.md](research.md), "Measured".

- Q: How long does "about five days at normal flow" really take? → A: It depends on how many of its flow steps the base mod gets through; it skips some, more at higher game speeds. One standard pump would fill the altar in 3 to 5 days if none were skipped, and in roughly 5 to 10 at the play speeds measured. The full charge stays at 1,300 units, which keeps five days in between. We don't correct for skipped steps, because they slow all of the base mod's aether buildings alike.
- Q: Is one mage slower than one pump? → A: A new mage is. An experienced one was too close at the first guess, so mana now counts for a quarter less. By calculation, a new mage alone then takes about 10 to 11 days and a very experienced one 4 to 5, against 3.6 for a pump that skips no steps. When many steps are skipped, that experienced mage can still beat a single pump. To look at in the playtest.

### Session 2026-12-25, later (the base mod was updated)

Answered by the dev side. It replaces the figures in the two answers above. Figures in [research.md](research.md), "Measured again".

- Q: The base mod's update to 1.7.2.121 made its pumps about two and a half times as strong. Does the portal now recharge in under two days? → A: No. The customer asked for about five days at normal flow, so the altar's numbers follow the pump. The first opening, the full charge, and what mana and meditation give all went up by the same factor. A full charge is now 3,400 units: about 3.6 days for one standard pump in the longer measurements, where it also moved other kinds of aether, and about 4.3 at normal and 4.5 at superfast speed in the short ones. The update also skips far fewer flow steps, so game speed hardly matters now. A new mage alone still takes about ten days.
- Q: Can one experienced mage still beat a single pump? → A: No. Measured this time instead of estimated: they need about eight days, because their mana takes nearly four days to come back.

### Session 2026-12-25 (changes C2 and C3: surprises in the portal)

Asked for by the customer, agreed by the owner for this version.

- Q: What does a surprise do? → A: It only changes the look: a picture shows in the open altar instead of the black hole. The trip, the odds and the messages are as normal, and nothing hints at trouble.
- Q: Which pictures? → A: A giant eye, an endless yellow corridor (the Backrooms), Earth, and a purple void planet with tentacles. One is picked at random, so it isn't always the same.
- Q: Is there a fifth picture? → A: Yes (change C4, 2026-12-25): a blocky world at sunset. It works like the others. Public texts call it a "blocky world".
- Q: How rare? → A (dev side): one opening in ten to begin with, set in XML. To tune in the playtest.
- Q: How long does it stay, and where does it show? → A (dev side): from the opening until the portal closes, saving and loading included, and only in the altar at home. The puddle on the far side stays as it is.
- Q: What if a picture isn't finished? → A (dev side): it never comes up by chance until it is. A debug action can still show it.

### Session 2026-12-25 (change C5: the Break cloak button sits on the ghost)

Asked for by the customer, agreed by the owner for this version.

- Q: Where is the Break cloak button? → A: On the cloaked ghost, not on the mages, who have enough buttons of their own.
- Q: Which mage goes? → A: The nearest one who can do it, by themselves. To choose who goes, select a mage and right-click the cloaked ghost: "Break cloak" is in that menu, and that mage goes.
- Q: What if no mage can? → A (dev side): the button stays but is greyed out and says why. The menu line does the same for the selected mage. A colonist without magic gets no line. For a selected mage who is downed, the game shows no right-click menu at all, only its own message.
- Q: Who counts as able to? → A (dev side): a colonist under the player's control with the base mod's magic, on that map, not downed, in their right mind, with enough mana and a way to get there. The button doesn't take a mage who is already breaking a cloak, so with several ghosts each press sends another mage. If one is already on the way to this ghost, the button says so.

### Session 2026-12-26 (found in the runs with all DLCs)

- Q: Can a crying or giggling baby go through? → A (dev side): Yes. The game counts both as a state of mind, which kept such a baby from being sent, or from being brought home before the portal closed. The refusal is only for people and animals who are really out of control.

### Session 2026-12-28 (first playtest, and changes C6 to C8)

The customer tried the first test version (verdict: changes).

- Q: How much work is the altar? → A: 2500 as the build card shows it for stone (she saw about 400).
- Q: Can a drafted creature from another mod be sent home by right-click? → A: Yes. Whatever can be sent through the altar by right-click can be sent back through the puddle the same way.
- Q: What does the opening message say? → A: Besides the land and temperature, a short, mysterious line about the place (her example: "A warm wind blows through, and it smells of smoke."). It fits the place (land, temperature) and promises nothing that isn't there.
- Q: Can the player look home from the puddle (change C6)? → A: Yes. The puddle has a "View the altar" button, the mirror of "View the far side" on the altar.
- Q: Do the ends glow (change C8)? → A: Both give off a subtle golden glow: a soft shine that slowly brightens and fades and shows by day too, and a faint golden light in the dark, too weak to grow crops. The altar glows only while the portal is open. The ripples around the puddle move gently. Strengths are set in XML.
- Q: How rare are the surprises? → A: One opening in ten is right. No change.
- Q: Does the altar show how likely visitors are (change C7)? → A: Yes. While the portal is open, the altar's card gives each encounter's chance in the next day as a percentage, or until the portal closes if that is sooner. It follows the portal's age and the upgrade step, so a finished upgrade shows at once. Percentages rather than words, and on the altar only (dev side, for the customer to judge in the playtest). The odds themselves don't change.

### Session 2026-12-30 (second playtest, changes C9 to C12)

Asked for by the customer, agreed by the owner for this version. In a colony with all its goods indoors, the ghosts could steal nothing: closed doors stopped them. These answers replace "from a distance" for breaking a cloak, and a ghost finding another way or waiting when it is cut off, which now holds only once its cloak is broken.

- Q: What stops a ghost (change C9)? → A: While cloaked, nothing solid: it glides straight through walls and doors, to the goods and back to the altar. Once its cloak is broken it walks, walls stop it, and every door opens for it, aether doors included.
- Q: What do the base mod's aether walls and doors do? → A: They break the cloak of a ghost that goes through them. It comes out on the side it was heading for, and from then on it has to walk.
- Q: Which ones count? → A (dev side): the conducting, blocking and filtering kinds, as walls, doors and autodoors. An open aether door counts too. The walls and ordinary doors need only Neolithic research, so an early colony can build them.
- Q: What about rock, and buildings that aren't walls? → A (dev side): a cloaked ghost glides through those as well. It flies in a straight line.
- Q: What if the cloak breaks while the ghost is inside something solid? → A (dev side): it comes out at the nearest free spot. With an aether wall or door, that is the first free spot beyond it on the ghost's way.
- Q: How does a mage break a cloak now (change C10)? → A: By touch, like in a game of tag: the mage goes up to the ghost, and the cloak breaks the moment they stand next to it. This goes for the button and for the right-click line. The mana cost stays.
- Q: Is there still a cast? → A (dev side): No. The ghost would be out of reach before a one-second cast ended.
- Q: What if the ghost is in a wall, or somewhere the mage can't get to? → A (dev side): nobody can touch a ghost inside something solid. The mage keeps following and waits as near as they can get, until the ghost can be touched, leaves, or the player gives another order.
- Q: How many ghosts come (change C11)? → A: By colony wealth: 2 below 50,000, 3 from 50,000, 5 from 150,000, 6 from 300,000 and 8 from 500,000. Each of these five numbers can be changed in the mod options.
- Q: How much does one ghost take? → A: Each ghost picks a value at random within a range set in the mod options, and takes whole items from one stack up to that value, or the whole stack if it is worth less. It never waits or searches for an exact sum. The size of the stack doesn't matter, only the value.
- Q: What is the default range, and what if one item is worth more? → A (dev side): 300 to 700 silver, so the average stays at the 500 it was. A ghost always takes at least one item.
- Q: Can several ghosts take from one stack? → A (dev side): Yes, when it holds enough for all of them. Otherwise, in a colony with everything in a few huge stacks, most of the ghosts would only stand and wait.
- Q: How often do visitors come (change C12)? → A: More ghosts, fewer elementals. Without upgrades, ghosts average about 20% a day over a three-day trip and elementals about 5%. The chance still rises the longer the portal is open, and each upgrade lowers it by the same share as before. How strong the elementals are stays the same.
- Q: What happens to elementals when the portal closes (change C13)? → A: They are tethered to it. When it closes for any reason, those that came through it vanish at both ends and leave nothing behind, so closing the portal is a sure way out for a small colony. This replaces "those already here stay and fight". The alert when they arrive says so.
- Q: Which ones exactly? → A (dev side): the living ones our encounter brought during this trip, downed ones too. Elementals that somebody summoned, or that came any other way, stay. The bodies of dead ones stay. Something an elemental carries is dropped first. Elementals that came before the update aren't known to be ours, so they stay.
- Q: Is the player told? → A (dev side): Yes, the message about the closed portal says that they vanished with it, if there were any.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Step through and come home (Priority: P1)

The player switches on a charged altar, sends a group through to a random spot on the planet, lets them explore, and brings them home with their loot before the portal back closes after three days.

**Why this priority**: The trip is the feature. Everything else feeds it or complicates it.

**Independent Test**: With an altar set to opened and fully charged by a test shortcut, run a complete round trip with a colonist, a slave and an animal carrying items.

**Acceptance Scenarios**:

1. **Given** an opened altar with a full charge, **When** any colonist who can walk to it is told to switch it on, **Then** the portal opens in the altar, the charge is used up, and a portal back appears at a random destination.
2. **Given** an open portal, **When** the player sends a group of colonists, slaves and colony animals through, **Then** they all arrive beside the portal back, each with everything they wore, held and carried.
3. **Given** travellers on the far side, **When** the player sends them back through while the portal is open, **Then** they arrive beside the altar with everything they carry, including loot picked up there.
4. **Given** an open portal, **When** travellers go through, come back and go through again, **Then** each crossing works in both directions until the portal closes.
5. **Given** a downed colonist on the far side, **When** another colonist carries them to the portal back, **Then** both arrive at home.
6. **Given** a prisoner, guest, mechanoid, golem or vehicle, **When** the player tries to send it through, **Then** it can't be chosen, or the option says why not.
7. **Given** a trip was made before, **When** the portal is opened again, **Then** the destination is picked anew.
8. **Given** any destination the portal picks, **When** it is checked, **Then** it is unoccupied, is not water or impassable, and has a walkable route to the colony it was opened from.
9. **Given** the group arrives, **When** the map is shown, **Then** it is the normal map for that place, with its usual plants, animals and ore, as if a caravan had stopped there.
10. **Given** an altar that is open, **When** the player looks for a way to open a second portal, **Then** it isn't possible until the first has closed.
11. **Given** a portal has just opened, **When** the player reads the message, **Then** it names the kind of land and the temperature on the far side, before anyone has gone through.
12. **Given** travellers on the far side and an open portal, **When** the player wants to find the way back, **Then** one click takes the camera to the portal back.
13. **Given** many openings, **When** the surprises are counted, **Then** about one opening in ten shows one, each finished picture comes up, and all other openings show the black hole.
14. **Given** an open portal showing a surprise, **When** the game is saved and loaded, **Then** the same picture is still there until the portal closes, and the next opening is picked anew.
15. **Given** an open portal showing a surprise, **When** travellers go through and come back, **Then** everything works as with the black hole.

---

### User Story 2 - The clock runs out (Priority: P1)

The time left is always visible. The player is warned when it runs low, can close the portal early, and anyone left behind walks home.

**Why this priority**: The clock makes the trip exciting, and a stranded colonist must never be a lost one.

**Independent Test**: Open a portal, leave travellers on the far side, let it close, then form a caravan with them.

**Acceptance Scenarios**:

1. **Given** a portal just opened with default options, **When** the player selects the altar or the portal back, **Then** both show the same time left, starting at three days.
2. **Given** an open portal with travellers away, **When** the time left drops below the warning point, **Then** the player gets one warning that takes them to the travellers.
3. **Given** travellers on the far side, **When** the time runs out, **Then** the portal closes at both ends, nobody is hurt, and the player is told who is stranded.
4. **Given** stranded travellers, **When** the player forms a caravan with them, **Then** they can leave the map and travel home like any other caravan.
5. **Given** an open portal, **When** the player chooses to close it early at home, **Then** they are asked to confirm, with the names of anyone still away, and it closes at once when they do.
6. **Given** a trip in progress, **When** the game is saved and loaded, **Then** everyone is where they were, the portal is still open, and the time left is the same.
7. **Given** a closed portal and no colonist, slave or colony animal left on the far map, **When** time passes, **Then** the far map is removed like any abandoned map, with any items left lying there.
8. **Given** a closed portal and stranded colonists, downed or not, still on the far map, **When** time passes, **Then** the map stays for as long as they are there.
9. **Given** a closed portal and only colony animals on the far map, **When** time passes, **Then** the map stays until a caravan fetches them or the player chooses to give them up.

---

### User Story 3 - Build the altar and tear the portal open (Priority: P2)

After researching Magic Circle, a Neolithic project of the base mod, the player builds a large stone altar and has mages channel on it, or psycasters meditate by it, until the portal opens for the first time.

**Why this priority**: It is how a player gets the portal, but the trip can be built and tested without it.

**Independent Test**: Research, build and open an altar from nothing, once with a mage and once with a psycaster.

**Acceptance Scenarios**:

1. **Given** Magic Circle is not researched, **When** the player opens the Architect menu, **Then** the altar isn't available. **When** it is researched, **Then** it is, with the base mod's other buildings, even if Aether engineering is not researched.
2. **Given** a newly built altar, **When** the player selects it, **Then** it says that it hasn't been opened yet, what is needed, and how far along that is.
3. **Given** a newly built altar, **When** a mage channels on it, **Then** progress rises, and two mages together are faster than one.
4. **Given** Royalty is active, **When** any psycaster meditates by the altar, whatever their meditation focus types, **Then** progress rises too, and mages and psycasters can share the work.
5. **Given** a colonist who is neither, **When** the player tries to have them channel, **Then** it isn't possible and the game says why.
6. **Given** partial progress, **When** the channelling is interrupted, or the game is saved and loaded, **Then** the progress is kept.
7. **Given** progress completes, **When** the portal tears open, **Then** the player is told, and this altar never needs a first opening again.
8. **Given** a map that already has an altar, built or planned, **When** the player tries to place another there, **Then** it is refused with a reason.
9. **Given** the altar's cost, **When** it is checked, **Then** nothing in it needs Industrial research to make.

---

### User Story 4 - Charge it with the colony's aether (Priority: P2)

An early colony's mages channel mana into the altar, or its psycasters meditate by it, to charge each trip. Later, a reservoir beside the altar helps, and pumps and conduits do it faster and hands-free. A colony with better aether flow travels more often.

**Why this priority**: It gives mana and stored aether a real use and sets the rhythm of trips.

**Independent Test**: Charge one altar with a mage only, one with a psycaster only, one from a full reservoir beside it, and one from pumps through conduits, and compare how long a full charge takes.

**Acceptance Scenarios**:

1. **Given** an altar joined by conduits to a working pump, **When** time passes, **Then** its charge rises.
2. **Given** normal aether flow and default options, **When** an empty altar charges, **Then** it is full after about five days.
3. **Given** better flow (more pumps, or a stocked reservoir), **When** an empty altar charges, **Then** it is full sooner.
4. **Given** a charging altar, **When** the player selects it, **Then** it shows the charge and an estimate of the time left at the present flow.
5. **Given** an altar with no aether coming in and nobody charging it, **When** the player selects it, **Then** it says so and names the ways to charge it, and it keeps the charge it has.
6. **Given** any kind of aether in the conduits, **When** it reaches the altar, **Then** it charges the altar equally well.
7. **Given** an open portal, **When** aether is available, **Then** the altar doesn't charge until the portal has closed.
8. **Given** the base mod's aether system is switched off, **When** the player selects a closed altar, **Then** it can't charge or open and says why. **When** a portal was already open, **Then** it keeps its normal time.
9. **Given** a full altar, **When** aether is still flowing, **Then** it takes no more, and the rest goes to other buildings as usual.
10. **Given** an opened altar with no pumps, conduits or reservoirs, **When** a mage with full mana who does the base mod's magic work is free, **Then** they go to the altar by themselves and channel, their mana falls and the charge rises.
11. **Given** a mage channelling, **When** their mana falls to the share they keep (20% by default), **Then** they stop, and they don't channel again until their mana is full.
12. **Given** the altar's setting for the share mages keep, **When** the player changes it, **Then** mages follow it. **When** the player switches mage charging off at the altar, **Then** they leave it alone.
13. **Given** Royalty is active, **When** any psycaster meditates by an opened altar, whatever their meditation focus types, **Then** its charge rises.
14. **Given** several mages, psycasters and pumps at once, **When** time passes, **Then** what they give adds up.
15. **Given** Mana storage is researched and a stocked reservoir stands right beside the altar, **When** time passes, **Then** the charge rises without any conduits.
16. **Given** a full altar or an open portal, **When** mages are free, **Then** none of them spend mana on it.

---

### User Story 5 - Elementals slip through (Priority: P3)

While a portal is open, hostile elementals may come through at home or away. The longer it has been open, the likelier it gets.

**Why this priority**: The first encounter turns the open portal into a gamble. It needs the portal working first.

**Independent Test**: Force the encounter at each end and fight it; separately, sample the odds at several ages of the portal.

**Acceptance Scenarios**:

1. **Given** an open portal, **When** the elemental encounter happens at home, **Then** hostile elementals appear at the altar, the player gets an alert that takes them there, and they attack.
2. **Given** colonists on the far side, **When** it happens there, **Then** they appear at the portal back instead, with the same alert.
3. **Given** two portals alike except for how long they have been open, **When** the odds are compared, **Then** the older one's are higher.
4. **Given** a richer, stronger colony, **When** the encounter happens, **Then** it is stronger than for a new colony, and a new colony gets one it can reasonably beat.
5. **Given** elementals that came through at either end, **When** the portal closes, because its time is up, the player closes it or the altar is lost, **Then** they vanish at once and leave nothing behind, the player is told, and no more come through.
6. **Given** elementals are switched off in the options, **When** a portal is open, **Then** they never come through.
7. **Given** Combat Extended is active, **When** the encounter happens, **Then** elementals can hurt and be hurt, and no errors appear.
8. **Given** an elemental that didn't come through the portal, **When** the portal closes, **Then** it stays.
9. **Given** elementals that came through, **When** the game is saved and loaded and the portal then closes, **Then** they vanish all the same.
10. **Given** the elemental encounter happens, **When** the player reads the alert, **Then** it says that they are tethered to the portal and vanish when it closes.

---

### User Story 6 - Ghost thieves (Priority: P3)

Cloaked ghosts slip in through the portal at home, grab materials and run for it. The player breaks their cloak, then hurts them until they drop the loot, or shuts the portal on them.

**Why this priority**: The customer's second encounter. It proves that the shared encounter base carries more than a fight.

**Independent Test**: Force the encounter in a colony with a stocked storeroom and try each way of stopping it.

**Acceptance Scenarios**:

1. **Given** an open portal and materials worth taking, **When** the ghost encounter happens, **Then** ghosts appear at the altar, the player is alerted, and each heads for a stack it may steal.
2. **Given** a ghost choosing what to take, **When** it picks, **Then** it is always magical crafting material, gems, ore, leather, cloth, unrefined magicyte, gold or silver, and never a weapon, armour, scroll, book or anything a pawn wears or holds.
3. **Given** a ghost with empty hands, **When** it picks something up, **Then** it turns back to the portal and is clearly slower than before.
4. **Given** a cloaked ghost, **When** it is attacked in any way, **Then** it takes no damage.
5. **Given** a cloaked ghost, **When** one of the base mod's aether silence grenades (either kind) goes off by it, or it enters the area of a working field suppressor, **Then** its cloak breaks for good.
6. **Given** a cloaked ghost and mages of the colony, **When** the player selects the ghost and presses "Break cloak", **Then** the nearest mage who can do it walks up to the ghost and breaks its cloak by touch, at a cost in mana, and not from any further away. Mages have no such button themselves.
7. **Given** an uncloaked ghost, **When** it is attacked, **Then** it takes damage, is much tougher than a person, and looks different: solid blue, not see-through purple.
8. **Given** an uncloaked ghost with loot, **When** it has taken enough damage, **Then** it drops everything it carries where it stands, still usable.
9. **Given** any ghost, **When** it is attacked, blocked or cornered, **Then** it never attacks.
10. **Given** a ghost with loot, **When** it reaches the portal, **Then** it and the loot are gone, and the player is told what was taken.
11. **Given** ghosts on the map, **When** the portal closes, **Then** they drop what they carry and fade away.
12. **Given** nothing in the colony that they steal, **When** the encounter would happen, **Then** it doesn't.
13. **Given** ghost thieves are switched off in the options, **When** a portal is open, **Then** they never come.
14. **Given** a ghost with loot, **When** the game is saved and loaded, **Then** the ghost, its cloak and its loot are as they were.
15. **Given** Combat Extended is active, **When** ghosts come, **Then** scenarios 4 to 8 still hold.
16. **Given** a cloaked ghost in range, **When** nobody has been ordered to attack it, **Then** colonists and turrets don't shoot at it. **When** its cloak breaks, **Then** they do.
17. **Given** a cloaked ghost and a selected mage, **When** the player right-clicks the ghost, **Then** "Break cloak" is in the menu, and choosing it sends that mage, even if another is nearer.
18. **Given** a cloaked ghost and no mage who can break its cloak, **When** the player selects the ghost, **Then** the button is greyed out and says why. **Given** a selected mage who can't, **Then** the menu line is greyed out and says why.
19. **Given** a ghost whose cloak is broken, **When** the player selects or right-clicks it, **Then** there is no "Break cloak".
20. **Given** goods in a room with closed doors or no door at all, **When** a cloaked ghost goes for them, **Then** it glides through the walls or doors, takes its loot and glides back to the altar the same way, and nothing on its way is damaged or opened.
21. **Given** goods in a room of the base mod's aether walls and doors, of any of their kinds, **When** a cloaked ghost goes in, **Then** its cloak breaks, for good, and it comes out on the inside, the side it was heading for.
22. **Given** a ghost whose cloak is broken, **When** it goes for goods or the altar, **Then** walls stop it, and every door on its way opens for it, aether doors too.
23. **Given** a cloaked ghost inside a wall, **When** a grenade or a suppressor breaks its cloak, **Then** it stands at the nearest free spot, never in the wall, and walks on from there with what it carries.
24. **Given** a cloaked ghost inside a wall, **When** the game is saved and loaded, **Then** it is still there, cloaked, with its loot, and glides on, and the wall is still there too.
25. **Given** a mage ordered to break the cloak of a moving ghost, **When** they come to stand next to it, **Then** the cloak breaks at once. **When** the ghost is inside a wall or out of reach, **Then** the mage follows and waits, and doesn't give up the order.
26. **Given** default options, **When** the encounter happens at a colony wealth just below and at each step, **Then** 2, 3, 5, 6 and 8 ghosts come, as in the table (Clarifications, 2026-12-30).
27. **Given** default options and a very large stack, **When** a ghost takes from it, **Then** it takes whole items worth at most 700 silver and at least 300 less one item, and the rest stays. **Given** a stack worth less than the ghost's own value, **Then** it takes the whole stack and leaves.
28. **Given** one stack that holds enough for several ghosts, **When** they come, **Then** several go for it at once, and together they take no more than is there.

---

### User Story 7 - Make it safer (Priority: P4)

The player upgrades the altar in three steps. Each costs more than the last, shows on the altar, and makes both encounters rarer.

**Why this priority**: It lets the player manage the risk, and matters only once there is a risk.

**Independent Test**: Upgrade one altar through all three steps and compare the odds at each.

**Acceptance Scenarios**:

1. **Given** an altar, **When** the player orders the next upgrade and the materials are there, **Then** colonists bring them and do the work, and the altar gains one step.
2. **Given** the three steps, **When** their costs are compared, **Then** each costs more than the one before, the first needs magicyte and no aether crystals, and the second and third need aether crystals.
3. **Given** each step in turn, **When** the player looks at the altar, **Then** it looks clearly different from the step before: two floating crystals at the first, four at the second, and four with everything glowing brighter at the third.
4. **Given** each step in turn, **When** the odds of elementals and ghosts are compared, **Then** both are lower than at the step before.
5. **Given** the third step, **When** many open portals are sampled, **Then** ghosts are really rare, but do still come.
6. **Given** an altar at the third step, **When** the player looks for another upgrade, **Then** there is none.
7. **Given** an upgraded altar, **When** the game is saved and loaded, **Then** its step is kept.

---

### User Story 8 - Set it to taste (Priority: P4)

The player changes the cooldown, how long the portal stays open, and which encounters can happen.

**Why this priority**: The customer asked for these, but the defaults are playable without them.

**Independent Test**: Change each option, then check its effect in a running game.

**Acceptance Scenarios**:

1. **Given** the mod options, **When** the player opens them, **Then** there is a setting for the cooldown (five days by default), one for how long the portal stays open (three days by default), and a switch for each encounter (on by default).
2. **Given** the cooldown is halved, **When** an altar charges at the same flow, **Then** it takes about half as long.
3. **Given** the time open is changed, **When** the next portal opens, **Then** it uses the new time, and one that is already open keeps its own.
4. **Given** changed options, **When** the game is restarted, **Then** they are kept, and a way back to the defaults is offered.
5. **Given** the charge from pumps and pipes is at its default of 100%, **When** it is halved or doubled, **Then** the same aether through the pipes raises the altar's charge half or twice as much, and the time left follows.
6. **Given** the charge from pumps and pipes is changed, **When** a mage or psycaster charges the altar, or anyone works on the first opening, **Then** it goes as fast as before.
7. **Given** no pump has run long enough to be measured, **When** the player opens the mod options, **Then** they read "No pump measured yet" and no setting is suggested.
8. **Given** pumps that deliver about two and a half times what the altar was balanced for have been measured, **When** the player opens the mod options, **Then** they read that strength and a suggested setting of 40%, and the slider has not moved.
9. **Given** a suggested setting is shown, **When** the player chooses "Use suggested", **Then** the slider takes that value.
10. **Given** the slider is not at 100%, **When** pumps are measured, **Then** the strength and the suggestion are the same as at 100%.
11. **Given** the mod options, **When** the player looks under ghost thieves, **Then** there is one number of ghosts for each of the five wealth steps (2, 3, 5, 6 and 8 by default) and a range for what one ghost takes (300 to 700 silver by default).
12. **Given** a number of ghosts is changed, **When** ghosts next come at that wealth, **Then** that many come. The other steps keep theirs.
13. **Given** the range is changed, **When** ghosts next come, **Then** each takes by the new range. Ghosts already here keep the value they picked.
14. **Given** these options are changed, **When** the game is restarted, **Then** they are kept, and the way back to the defaults resets them too.

### Edge Cases

- **No valid destination** (a colony on an island or in orbit): the portal doesn't open, the altar says why, and the charge is kept.
- **The altar is destroyed, deconstructed or taken off the map** while a portal is open: it counts as the portal closing. Travellers are stranded, not lost.
- **The portal back is attacked:** it can't be damaged, moved or deconstructed.
- **Someone is on the way to the portal when it closes:** they stay on the side they are on. No crossing is ever half done.
- **Everyone is away:** the game doesn't end while colonists are on the far map or walking home, and the portal can't be closed from the far side.
- **The colony is lost or abandoned** while travellers are away: they are stranded, and the far map and its people carry on.
- **The arrival spot:** travellers and the portal back never appear in solid rock, deep water or a sealed room, and can always reach the map's edge.
- **Animals:** those that can't be led can't be sent. Modded animals that belong to the colony can.
- **Babies and small children** (Biotech): those who can't walk can be carried through in both directions, also while crying or giggling.
- **A ghost cut off from the portal by walls:** a cloaked one glides through. One whose cloak is broken finds another way or waits. It never attacks and never causes errors.
- **Nothing free beyond an aether wall** (it is backed by rock or more wall): the ghost comes out at the nearest free spot to where it was going, or, failing that, to where it is. It is never left inside something solid.
- **A cloaked ghost with nothing left to take** waits on a free spot, not inside a wall, so that it can be reached.
- **Goods in places the player hasn't discovered:** ghosts don't go for them, as before.
- **A ghost's loot is dropped** when it is uncloaked and killed outright, or its pawn is removed in any other way.
- **Aether is switched off with ghosts about:** grenades and suppressors stop working, but mages and closing the portal still stop them.
- **Both encounters at once:** they don't start in the same moment, and neither breaks the other.
- **Added to an existing save:** the altar can be built and used without starting a new game.

## Requirements *(mandatory)*

### Functional Requirements

**The altar**

- **FR-001**: The altar MUST need the base mod's Magic Circle research and no later one, and cost a large amount of stone, other materials and work. Nothing in its cost may need Industrial research to make.
- **FR-002**: There MUST be at most one altar per map.
- **FR-003**: A new altar MUST need a first opening, once, made by mages channelling on it or, with Royalty, any psycasters meditating by it, whatever their focus types. Progress MUST add up and be kept.
- **FR-004**: The altar MUST always show its state: not opened yet, charging, nothing charging it, ready, open, or unavailable, with the reason.

**Charging**

- **FR-005**: The altar MUST charge in three ways that add up: mages channelling mana into it; with Royalty, any psycaster meditating by it; and aether from the base mod's own pumps, conduits and reservoirs, of every kind equally. A reservoir touching the altar MUST work without conduits.
- **FR-005a**: Mages MUST charge it by themselves as part of the base mod's magic work, starting only with full mana, stopping at the share they keep (20% by default, set at the altar), and resting until full before the next time. The player MUST be able to switch this off at the altar.
- **FR-006**: A full charge MUST take about five days at normal flow by default, and less with better flow (how much it varies: SC-003). One mage or psycaster alone MUST be slower than one standard pump that skips no flow steps, but still able to fill it. It MUST show an estimate of the time left.
- **FR-007**: Opening the portal MUST use the full charge. Charging MUST start again only when the portal closes.
- **FR-008**: With the base mod's aether switched off, the altar MUST NOT charge or open, and MUST say why. An open portal MUST keep its normal time.

**The trip**

- **FR-009**: Any colonist able to reach the altar MUST be able to switch on a ready portal. Only one portal MUST be open at a time.
- **FR-010**: The destination MUST be random for each trip, unoccupied, a place where the game would let a colony settle, and connected by a walkable route to the home colony. It may be at any distance and in any climate. The player MUST be told the kind of land and the temperature when the portal opens.
- **FR-011**: The far map MUST be the normal one for its place, with the game's own rare extras.
- **FR-012**: Colonists, slaves and colony animals MUST be able to cross both ways with everything they wear and carry, alone or as a group. Nobody else can be sent.
- **FR-013**: Downed colonists, and babies and children who can't walk, MUST be able to be carried through.
- **FR-014**: The portal back MUST stay open for three days by default. It MUST take up 2x2 tiles, stand out on any ground, and be reachable by the camera in one click while the trip lasts. Both ends MUST show the time left, and one warning MUST be given when it runs low.
- **FR-015**: The player MUST be able to close the portal early from home, after confirming.
- **FR-016**: When a portal closes for any reason, everyone MUST stay unharmed on the side they are on, and colonists MUST be able to form a caravan and walk home with their animals. The far map MUST stay while any colonist, slave or colony animal is on it, unless the player chooses to give up animals left there alone.
- **FR-017**: No crossing, closing, save or load may delete, duplicate or trap a pawn or item. The only exceptions are loot a ghost carries through the portal, and items left lying on a far map that is removed.
- **FR-032**: While the portal is open, the puddle MUST offer "View the altar", which moves the view home and selects the altar.
- **FR-033**: Both ends MUST give off a subtle golden glow while the portal is open (a slowly pulsing shine, visible by day, and a faint golden light that cannot grow crops), and the puddle's ripples MUST move gently. A closed altar MUST NOT glow. The strengths MUST be in XML.
- **FR-034**: The opening message MUST include a short line about the far side, picked from those that fit its land and temperature, and MUST NOT promise anything that may not be there. The lines MUST be in XML or Keyed text.
- **FR-035**: Every creature that can be sent through the altar by right-click MUST be offered the same right-click order on the puddle.
- **FR-031**: On rare openings (one in ten to begin with) the altar MUST show a surprise picture instead of the black hole, picked at random from a list, until that portal closes. It MUST change nothing but the look. The chance and the list MUST be in XML, so that adding a picture needs no code.

**Encounters**

- **FR-018**: Encounters MUST share one base that decides when one can happen, how likely it is, at which end, its alert, the player's choices if it has any, and whether it is switched on.
- **FR-019**: Adding an encounter to that base MUST NOT need changes to the portal.
- **FR-020**: Elementals MUST be hostile, able to appear at either end, likelier the longer the portal has been open, and scaled to the colony's strength. They MUST NOT vanish while the portal is open.
- **FR-041**: When the portal closes for any reason, every living elemental its encounters brought MUST vanish, at both ends, and leave nothing behind. Whether an encounter's creatures are tethered in this way MUST be a setting in its XML. No other creature may vanish.
- **FR-021**: Ghost thieves MUST steal only the listed materials, never attack, move fast with empty hands and slower with loot, and leave through the portal.
- **FR-022**: Cloaked ghosts MUST take no damage, and colonists and turrets MUST NOT shoot at them unprompted. The cloak MUST be broken by the base mod's aether silence grenades, by its field suppressors, or by a mage, and MUST stay broken. The order to a mage MUST be a button on the cloaked ghost, which sends the nearest mage who can, and a line in the ghost's right-click menu for the selected mage. Both MUST say why when it can't be done. The mage MUST have to stand next to the ghost, which can't be touched while it is inside something solid, and the cloak then breaks at once. An order given MUST last until the cloak is broken, the ghost is gone, the mage's mana no longer suffices or the player ends it.
- **FR-037**: A cloaked ghost MUST move in a straight line through anything solid, without damaging or opening it. The base mod's aether walls and doors MUST break its cloak as it goes through and let it out on the side it was heading for. The list of what breaks a cloak in this way MUST be in XML, by name, so that a rename in the base mod is no error.
- **FR-038**: A ghost whose cloak is broken MUST be stopped by walls and let through by every door. It MUST never stand inside something solid.
- **FR-039**: How many ghosts come MUST follow the wealth of the colony in steps, not in between them. The steps and their default numbers MUST be in XML.
- **FR-040**: Each ghost MUST pick the value it takes once, when it arrives, from the range in the options, and keep it. It takes whole items from one stack up to that value, at least one, however large the stack. Several ghosts MAY share a stack that holds enough for all of them.
- **FR-023**: Uncloaked ghosts MUST be very tough and drop their loot after enough damage. If the portal closes first, they MUST drop it and fade away.
- **FR-024**: A cloaked and an uncloaked ghost MUST be easy to tell apart: see-through purple with the darker body showing inside, against solid blue. Loot MUST be visible, held at the chest of the ghost that carries it. Seen from behind, the solid blue ghost hides it, and it shows faintly through the purple one (the customer's picture, 2026-12-25).

**Upgrades and options**

- **FR-025**: The altar MUST have three upgrade steps, each costing more than the last (the first with magicyte and no aether crystals, the later two with crystals), each visible on it, and each making both encounters rarer. At the third, ghosts MUST be really rare but possible.
- **FR-036**: While the portal is open, the altar's card MUST show, for each encounter, the chance that it comes at least once in the next day, or before the portal closes if that is less than a day away. The figures MUST come from the same odds the encounters are rolled with (the portal's age hour by hour, and the present upgrade step). An encounter that is switched off, or that can't happen at all at that moment, MUST NOT be listed; with none left there is no line. A chance above zero that would round to 0% MUST read as under 1%. The puddle and a closed altar show no odds. Reading the card MUST NOT change what happens in the game.
- **FR-026**: The mod options MUST cover the cooldown, the time open, the charge from pumps and pipes, an on/off switch for each encounter, the number of ghosts for each wealth step (1 to 20), and the lowest and highest value one ghost takes (50 to 5,000 silver). The charge from pumps and pipes is a percentage (100% by default, 10% to 500%) that scales only what the altar takes from pipes, pumps and reservoirs alike; not mages, psycasters or the first opening. The time left and the altar's texts MUST follow it. It works on top of the cooldown option, which scales every way of charging. Its tooltip MUST say to lower it if an update to A RimWorld of Magic makes the altar charge too fast, and to raise it if too slow.
- **FR-026a**: Beside that slider the options MUST show how strong the player's measured pumps are against what the altar was balanced for, the suggested percentage (kept within the slider's range) and a "Use suggested" button, and MUST never move the slider by itself. It needs a loaded game and about a day of pump running; until then it reads "No pump measured yet". Each pump type is compared with its own baseline, reservoirs are left out, and the measure MUST NOT depend on the slider, and MUST NOT let thin aether or skipped flow steps pass for a weaker pump. If the base mod offers no readout, the suggestion is hidden and the slider still works.

**Compatibility**

- **FR-027**: The mod MUST NOT change, copy or patch the base mod or the mods it needs.
- **FR-028**: Everything here MUST work with and without Combat Extended, and with no DLC.
- **FR-029**: If an update to the base mod removes something we rely on, the affected part MUST switch itself off and say so, without breaking the game or stranding anyone for good.
- **FR-030**: Everything the mod keeps track of MUST survive saving and loading.

### Key Entities

- **Portal altar**: The building at home. Has its first-opening progress, charge, and upgrade step (0 to 3).
- **Trip**: One opening of the portal. Has the altar, the destination, when it opened, how long it lasts, and what has come through.
- **Portal back**: The far end of a trip. Exists only while the trip lasts.
- **Encounter**: One kind of thing that can happen while a portal is open. Has its odds, how age and upgrades change them, which ends it can happen at, its alert, and its on/off switch.
- **Ghost thief**: Has its cloak (whole or broken) and its loot.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In 200 sampled destinations, none is occupied, in water, impassable or without a walkable route home.
- **SC-002**: In round trips with every allowed kind of traveller, 100% of pawns and items are accounted for, including when the game is saved and loaded before, during and after the trip.
- **SC-003**: At normal flow and default options, a full charge takes between 3 and 5 days when the base mod skips none of its flow steps, longer when it does, and measurably less with twice the flow. A colony with one mage and no aether buildings can fill it too, in more time than the pump takes.
- **SC-004**: Stranded travellers can always form a caravan and set out for home.
- **SC-005**: Over a large sample, each upgrade step lowers how often each encounter happens, and an encounter that is switched off happens 0 times.
- **SC-006**: Over a large sample, 100% of what ghosts steal is on the approved list, and cloaked ghosts take 0 damage.
- **SC-007**: The game starts and plays through every scenario with no errors or warnings from this mod, with and without Combat Extended, and with and without the DLCs.
- **SC-008**: A player who has never seen the mod can tell from the altar alone what it needs next.

## Assumptions

**Decisions the customer accepted with the PRD** (PRD section 9): one trip at a time and one altar per colony, the cooldown starts when the portal closes, the player can close it early, no prisoners, and a cut-off ghost drops its loot and fades.

**Decisions we made, accepted by the customer in the scenario review** (2026-12-24)

- **How a mage breaks a cloak:** the player orders it at the ghost, and any colonist with the base mod's magic can do it (who goes: change C5, Clarifications). It costs some mana and needs no spell to be learned. It was a short cast from a distance until change C10; now it is a touch.
- **Ghosts come only to the home side.** There is nothing to steal on the far side but what travellers carry, and ghosts never take that.
- **A broken cloak doesn't come back.**
- **Several can channel at once** for the first opening, and mages and psycasters can mix.
- **The low-time warning** comes when half a day is left.
- **One altar per colony** is read as one per map. A player with two colonies can have two altars, but only one open portal.
- **"Something special" on the far side** in the MVP is what the game itself puts on such maps now and then, such as ruins. We add nothing of our own yet.
- **Charging speed by hand (C1):** one mage or psycaster alone takes about ten days for a full charge, and two about five, like one standard pump. The mage rate was set from measurements on 2026-12-25 (Clarifications); to tune in the playtest.
- **Mages charge without being told (C1),** like at the base mod's mana siphon, and the player can switch that off at the altar.
- **Before Aether engineering,** a mage is the usual way to break a ghost's cloak. Silence grenades need that research, and the base mod's early field suppressors appear only with Medieval Overhaul. Closing the portal always works.

**Decisions the owner agreed to** (2026-12-23)

- **Charge from pumps and pipes** (2026-12-25): an update to the base mod made its pumps about 2.5 times as strong, so players get an option to correct for such a change themselves (FR-026). We still update our own defaults when the base mod changes.

- **Elementals:** we use the base mod's own. It has earth, fire, water and wind elementals in three strengths, with a hostile faction. We only refer to them, so none of its files or art are copied. PRD section 9 left this open.
- **Release plan** (PRD section 9): the MVP goes on the Workshop once the customer has approved its playtest, without waiting for step 2. It doesn't affect the build.

**Technical and balance**

- **"Normal flow"** means one standard aether pump, in average surroundings, working only for the altar.
- **The cooldown option** changes how much a full charge takes, by any way of charging, so good flow always shortens it.
- **The upgrades' aether crystals** are the base mod's mana crystals, and the magicyte is its unrefined magicyte. Without Medieval Overhaul, crystals can only be made after Aether engineering, so the first upgrade is the one an early colony can count on.
- **Medieval Overhaul** isn't needed. With it, the base mod's Neolithic and Medieval pumps and conduits should charge the altar like the standard ones, only slower.
- **Balance numbers** (costs, odds, toughness, how much an upgrade helps) are first guesses, kept where they are easy to change, and tuned in the playtest.
- **Combat Extended:** the base mod says its own compatibility is unverified. We make sure our part works with it, but can't fix problems in the base mod itself.
- **Art** starts as placeholders. The customer would like to draw the final art herself (PRD section 5.8), so our mockups and art rounds give her concept pictures and a list of the files needed. She can hand any piece back to us.

**Out of scope for this step** (PRD sections 3, 5.9 and 10): stabilizing with crystals and its research (the customer's idea: a first one at the base mod's Portals, another at Aether engineering), visions, raids, the tentacle, choosing a destination, travel between colonies, effects of the kind of aether, and sending mechanoids, golems, vehicles, prisoners or guests.
