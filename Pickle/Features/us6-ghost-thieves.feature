Feature: US6 - Ghost thieves
  Spec 001 (specs/001-aether-portal/spec.md), User Story 6. Needs phases 3, 4, 7 and 8 of tasks.md.
  Scenarios tagged @phase13 also need phase 13 (changes C9 to C11); @c9, @c10 and @c11 say which.
  US6-15 and the rerun of this file in a Combat Extended setup are on hold (owner, 2026-12-25).

  "a ghost thief stands at" spawns one cloaked ghost that behaves like one from the encounter.

  Ghosts take raw resources that mineable rock yields, never components or other manufactured
  things. Stolen loot floats in front of the ghost that carries it.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And a fully charged portal altar stands at (100, 100)
    And the portal is opened

  # --- arriving and stealing: US6-1, US6-2, US6-3, US6-10, US6-12 ----------------------------------------

  Scenario: US6-1 - ghosts appear at the altar, the player is alerted and each heads for something it may steal
    Given 200 "Silver" are stored at (112, 100)
    And 100 "Gold" are stored at (112, 104)
    When the "ghost thieves" encounter happens at the home end
    Then the newcomers are cloaked ghost thieves
    And the newcomers are beside the altar
    And an alert has arrived that points at the newcomers
    When the game runs for 60 ticks
    Then each of the newcomers is heading for something ghosts may steal
    And no errors were logged

  Scenario: US6-2 SC-006 - whatever the colony holds, ghosts only ever choose from the approved list
    Given one of everything ghosts may steal lies around (115, 100)
    And one of everything ghosts may never take lies around (115, 110)
    And a colonist named "Ana" stands at (112, 100)
    And everyone in "Ana" is outfitted for the trip
    Then 1000 choices of loot by ghosts are all from the approved list
    And every kind of thing on the approved list was chosen at least once

  Scenario: US6-2 - with only forbidden things about, a ghost takes nothing
    Given there is nothing on the home side that ghosts may steal
    And one of everything ghosts may never take lies around (112, 100)
    And a ghost thief "Boo" stands at (106, 100)
    When the game runs for 1500 ticks
    Then nothing of what ghosts may never take has been moved

  Scenario: US6-3 - a ghost that picks something up turns back and is clearly slower
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (103, 100)
    And I note the speed of the ghost "Boo"
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    Then the ghost "Boo" moves at most 0.75 times as fast as noted
    And the ghost "Boo" is heading for the altar
    And the ghost "Boo" shows "Silver" floating in front of it

  Scenario: US6-3 - a ghost with loot shows it in front of itself, in all four directions, cloaked or not
    Given there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (110, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    And the ghost "Boo" is held where it is
    When the ghost "Boo" faces north
    Then the ghost "Boo" shows "Silver" floating in front of it
    When the ghost "Boo" faces east
    Then the ghost "Boo" shows "Silver" floating in front of it
    When the ghost "Boo" faces south
    Then the ghost "Boo" shows "Silver" floating in front of it
    When the ghost "Boo" faces west
    Then the ghost "Boo" shows "Silver" floating in front of it
    Given the cloak of "Boo" is broken
    When the ghost "Boo" faces north
    Then the ghost "Boo" shows "Silver" floating in front of it
    When the ghost "Boo" faces east
    Then the ghost "Boo" shows "Silver" floating in front of it
    When the ghost "Boo" faces south
    Then the ghost "Boo" shows "Silver" floating in front of it
    When the ghost "Boo" faces west
    Then the ghost "Boo" shows "Silver" floating in front of it
    And no errors were logged

  Scenario: US6-3 - a ghost with empty hands shows nothing, in any direction
    Given there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (110, 100)
    And the ghost "Boo" is held where it is
    When the ghost "Boo" faces north
    Then the ghost "Boo" shows no loot
    When the ghost "Boo" faces east
    Then the ghost "Boo" shows no loot
    When the ghost "Boo" faces south
    Then the ghost "Boo" shows no loot
    When the ghost "Boo" faces west
    Then the ghost "Boo" shows no loot
    Given the cloak of "Boo" is broken
    When the ghost "Boo" faces south
    Then the ghost "Boo" shows no loot

  Scenario: US6-10 SC-002 - a ghost that reaches the portal takes its loot away, and the player is told what
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (112, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has left, at most 6000 ticks
    Then the home side has no "Silver"
    And the player was told that ghosts took "Silver"
    And no errors were logged

  Scenario: US6-12 - with nothing in the colony that ghosts steal, the encounter does not happen
    Given there is nothing on the home side that ghosts may steal
    When the "ghost thieves" encounter is tried at the home end
    Then nothing has come through
    When I sample 100000 hourly rolls of "ghost thieves" at 2 days open and upgrade step 0 as "empty"
    Then the sample "empty" is 0

  Scenario: FR-018 - ghosts come only to the home side
    Given 200 "Silver" are stored at (112, 100)
    And a colonist named "Ana" stands at (94, 100)
    And everyone in "Ana" is placed on the far side
    Then the "ghost thieves" encounter cannot happen at the far end

  Scenario: US6-13 - with ghost thieves switched off in the options they never come
    Given 200 "Silver" are stored at (112, 100)
    And the "ghost thieves" encounter is switched off in the options
    When I sample 100000 hourly rolls of "ghost thieves" at 2 days open and upgrade step 0 as "off"
    Then the sample "off" is 0
    When the encounter clock runs for 240 hours
    Then no ghost thieves are on the map

  Scenario: Edge - elementals and ghosts do not start in the same moment, and neither breaks the other
    Given 2000 "Silver" are stored at (125, 100)
    When the encounter clock runs for 1000 hours
    Then every two encounters were at least an hour apart
    Given the "elementals" encounter happens at the home end
    And the "ghost thieves" encounter happens at the home end
    When the game runs for 1000 ticks
    Then no errors were logged

  # --- the cloak: US6-4, US6-5, US6-6, US6-16 --------------------------------------------------------------

  Scenario Outline: US6-4 SC-006 - a cloaked ghost takes no damage from anything
    Given a ghost thief "Boo" stands at (110, 100)
    When the ghost "Boo" is hit 20 times with "<damage>" damage
    Then the ghost "Boo" has taken no damage
    And the ghost "Boo" still has its cloak
    And no errors were logged

    Examples:
      | damage |
      | Bullet |
      | Cut    |
      | Blunt  |
      | Bomb   |
      | Flame  |
      | Stab   |

  Scenario Outline: US6-5 - an aether silence grenade of either kind breaks the cloak for good
    Given a ghost thief "Boo" stands at (115, 100)
    When a <kind> aether silence grenade goes off beside the ghost "Boo"
    Then the ghost "Boo" has lost its cloak
    When the game runs for 2500 ticks
    Then the ghost "Boo" has lost its cloak
    And no errors were logged

    Examples:
      | kind     |
      | necrotic |
      | void     |

  Scenario: US6-5 - a silence grenade going off far away leaves the cloak whole
    Given a ghost thief "Boo" stands at (115, 100)
    When a void aether silence grenade goes off 15 cells from the ghost "Boo"
    Then the ghost "Boo" still has its cloak

  Scenario: US6-5 - a working field suppressor breaks the cloak for good
    Given a ghost thief "Boo" stands at (115, 100)
    When a working aether field suppressor is put up beside the ghost "Boo"
    And the game runs for 120 ticks
    Then the ghost "Boo" has lost its cloak
    When the field suppressor is removed
    And the game runs for 600 ticks
    Then the ghost "Boo" has lost its cloak
    And no errors were logged

  Scenario: US6-5 - a suppressor that is not working leaves the cloak whole
    Given a ghost thief "Boo" stands at (115, 100)
    When an unpowered aether field suppressor is put up beside the ghost "Boo"
    And the game runs for 120 ticks
    Then the ghost "Boo" still has its cloak

  # The button is on the cloaked ghost; the right-click line is for the selected mage. Ghosts are held
  # so that which mage is nearer does not change.

  @phase13 @c10
  Scenario: US6-6 - the ghost's button sends the nearest mage, who breaks the cloak by touch for mana
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Cal" stands at (115, 76)
    And "Cal" is a mage with full mana
    And a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    Then "Ana" has no Break cloak button of their own
    When I press the Break cloak button of the ghost "Boo"
    Then "Ana" is on the way to break the cloak of "Boo"
    And "Cal" is not breaking any cloak
    When the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    Then "Ana" was next to the ghost "Boo" when the cloak broke
    And the cloak of "Boo" broke as soon as "Ana" stood next to it
    And the mana of "Ana" is between 0 and 95 percent
    And the mana of "Cal" is between 99 and 100 percent
    And no errors were logged

  Scenario: US6-6 - the button passes over a nearer mage who has not enough mana
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    And the mana of "Ana" is set to 0 percent
    And a colonist named "Cal" stands at (115, 76)
    And "Cal" is a mage with full mana
    When I press the Break cloak button of the ghost "Boo"
    Then "Cal" is on the way to break the cloak of "Boo"
    And "Ana" is not breaking any cloak
    When the game runs until the ghost "Boo" has lost its cloak, at most 2000 ticks
    Then no errors were logged

  @phase13 @c10
  Scenario: US6-17 - right-clicking the ghost with a mage selected sends that mage, though another is nearer
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    And a colonist named "Cal" stands at (115, 76)
    And "Cal" is a mage with full mana
    When I order "Cal" to break the cloak of "Boo"
    Then "Cal" is on the way to break the cloak of "Boo"
    And "Ana" is not breaking any cloak
    When the game runs until the ghost "Boo" has lost its cloak, at most 2000 ticks
    Then "Cal" was next to the ghost "Boo" when the cloak broke
    And the cloak of "Boo" broke as soon as "Cal" stood next to it
    And the mana of "Cal" is between 0 and 95 percent
    And the mana of "Ana" is between 99 and 100 percent
    And no errors were logged

  Scenario: US6-18 - with no mage who can, the button and the menu line are greyed out and say why
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Dee" stands at (115, 92)
    Then the ghost "Boo" has a greyed out Break cloak button that says why
    And right-clicking the ghost "Boo" with "Dee" selected shows no Break cloak line
    And "Dee" has no Break cloak button of their own
    Given a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    And the mana of "Ana" is set to 0 percent
    Then the ghost "Boo" has a greyed out Break cloak button that says why
    And right-clicking the ghost "Boo" with "Ana" selected offers Break cloak greyed out, with a reason
    And no errors were logged

  Scenario: US6-6 - two ghosts and two presses send two mages, and a ghost with a mage on the way says so
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a ghost thief "Hiss" stands at (115, 104)
    And the ghost "Hiss" is held where it is
    And a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    And a colonist named "Cal" stands at (115, 76)
    And "Cal" is a mage with full mana
    When I press the Break cloak button of the ghost "Boo"
    Then "Ana" is on the way to break the cloak of "Boo"
    And the ghost "Boo" has a greyed out Break cloak button that says why
    When I press the Break cloak button of the ghost "Hiss"
    Then "Cal" is on the way to break the cloak of "Hiss"
    And "Ana" is on the way to break the cloak of "Boo"
    When the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    And the game runs until the ghost "Hiss" has lost its cloak, at most 2000 ticks
    Then no errors were logged

  Scenario: US6-19 - a ghost whose cloak is broken has neither the button nor the menu line
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    When the cloak of "Boo" is broken
    Then the ghost "Boo" has no Break cloak button
    And right-clicking the ghost "Boo" with "Ana" selected shows no Break cloak line
    And no errors were logged

  Scenario: US6-16 - nobody and no turret shoots at a cloaked ghost unprompted, and they do once the cloak breaks
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (150, 100)
    And a colonist named "Ana" stands at (112, 108)
    And "Ana" is armed with a rifle and ammunition
    And "Ana" is drafted and free to fire
    And a powered turret stands at (116, 92)
    And a ghost thief "Boo" stands at (112, 100)
    And the ghost "Boo" is held where it is
    When the game runs for 900 ticks
    Then nobody has shot at the ghost "Boo"
    When the cloak of "Boo" is broken
    And the game runs for 900 ticks
    Then "Ana" has shot at the ghost "Boo"
    And the turret has shot at the ghost "Boo"
    And no errors were logged

  # --- uncloaked: US6-7, US6-8, US6-9, US6-11, US6-14 -------------------------------------------------------

  Scenario: US6-7 - an uncloaked ghost takes damage and is much tougher than a person
    Given a ghost thief "Boo" stands at (110, 100)
    When the cloak of "Boo" is broken
    And the ghost "Boo" is hit 10 times with "Bullet" damage
    Then the ghost "Boo" has taken damage
    And the ghost "Boo" is still on the map and on its feet
    And it takes more damage to stop the ghost "Boo" than to kill a person
    And no errors were logged

  Scenario: US6-7 FR-024 - cloaked and uncloaked ghosts are drawn differently
    Given a ghost thief "Boo" stands at (110, 100)
    And I note how the ghost "Boo" is drawn
    When the cloak of "Boo" is broken
    And the game runs for 30 ticks
    Then the ghost "Boo" is drawn differently from what was noted

  Scenario: US6-8 SC-002 - enough damage makes an uncloaked ghost drop all its loot where it stands, still usable
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (125, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (120, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the cloak of "Boo" is broken
    And the ghost "Boo" is damaged until it gives up
    Then the ghost "Boo" is gone
    And the loot of "Boo" lies where it stood, usable
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario Outline: US6-9 - a ghost never attacks, whatever is done to it
    Given 75 "Silver" are stored at (125, 100)
    And a colonist named "Ana" stands at (111, 100)
    And a ghost thief "Boo" stands at (110, 100)
    When <treatment>
    And the game runs for 2500 ticks
    Then no ghost has attacked anyone or damaged anything
    And no errors were logged

    Examples:
      | treatment                                         |
      | the ghost "Boo" is hit 3 times with "Cut" damage  |
      | the ghost "Boo" is walled in                      |

  Scenario: US6-9 - an uncloaked ghost that is being beaten does not hit back
    Given 75 "Silver" are stored at (125, 100)
    And a colonist named "Ana" stands at (111, 100)
    And a ghost thief "Boo" stands at (110, 100)
    And the ghost "Boo" is held where it is
    And the cloak of "Boo" is broken
    When "Ana" is ordered to attack the ghost "Boo" with fists
    And the game runs for 900 ticks
    Then the ghost "Boo" has taken damage
    And no ghost has attacked anyone or damaged anything
    And no errors were logged

  @phase13 @c9
  Scenario: Edge - a ghost whose cloak is broken, cut off from the portal, waits and causes no errors
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (125, 101)
    And the cloak of "Boo" is broken
    And the altar is sealed off by walls
    When the game runs for 6000 ticks
    Then the ghost "Boo" is still on the map and on its feet
    And no ghost has attacked anyone or damaged anything
    And the home side still has its 75 "Silver"
    And no errors were logged

  Scenario: US6-11 SC-002 - when the portal closes ghosts drop what they carry and fade away
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (140, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (135, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the portal is closed early
    Then no ghost thieves are on the map
    And the loot of "Boo" lies where it stood, usable
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario Outline: Edge SC-002 - an uncloaked ghost's loot is dropped however it goes
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (125, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (120, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the cloak of "Boo" is broken
    And the ghost "Boo" is <end>
    Then the loot of "Boo" lies where it stood, usable
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | end                   |
      | killed outright       |
      | removed from the game |

  Scenario Outline: US6-14 - saving and loading keeps the ghost, its cloak and its loot
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (140, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (135, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the cloak of "Boo" is <cloak>
    And I save and reload the game
    Then the ghost "Boo" <shows> its cloak
    And the ghost "Boo" carries loot
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | cloak      | shows     |
      | left whole | still has |
      | broken     | has lost  |

  Scenario: Edge - with aether switched off, grenades and suppressors stop working but a mage still can
    Given a ghost thief "Boo" stands at (115, 100)
    And a colonist named "Ana" stands at (115, 88)
    And "Ana" is a mage with full mana
    And the base mod's aether system is switched off
    When a void aether silence grenade goes off beside the ghost "Boo"
    And a working aether field suppressor is put up beside the ghost "Boo"
    And the game runs for 120 ticks
    Then the ghost "Boo" still has its cloak
    When I order "Ana" to break the cloak of "Boo"
    And the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    Then no errors were logged

  Scenario: Edge - with aether switched off, closing the portal still stops the ghosts
    Given a ghost thief "Boo" stands at (115, 100)
    And the base mod's aether system is switched off
    When the portal is closed early
    Then no ghost thieves are on the map
    And no errors were logged

  # --- through walls and doors (C9): US6-20 to US6-24 and their edges ----------------------------------------
  # Ghost, goods and altar share row 100 wherever possible, so that the straight line is that row.
  # The altar covers x 99 to 101.

  @phase13 @c9
  Scenario Outline: US6-20 - a cloaked ghost glides through a room of <solid> with no door, takes its loot and glides back
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "<solid>" stands from (122, 97) to (128, 103)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    Then the ghost "Boo" has been on the cell (122, 100)
    And the ghost "Boo" still has its cloak
    When the game runs until the ghost "Boo" has left, at most 6000 ticks
    Then the home side has no "Silver"
    And every cell the ghost "Boo" has been on is in row 100
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

    Examples:
      | solid   |
      | Wall    |
      | Granite |

  @phase13 @c9
  Scenario Outline: US6-20 - a gliding ghost is drawn where it is at speed <speed>
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (110, 97) to (114, 103)
    And a ghost thief "Boo" stands at (122, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    When I move the camera to (114, 100)
    And I zoom the camera to 12 cells
    And the game runs at speed <speed> until the ghost "Boo" is on the cell (112, 100), at most 3000 ticks
    Then the ghost "Boo" is inside something solid
    And the ghost "Boo" is drawn within <cells> cells of where it is
    And no errors were logged

    Examples:
      | speed | cells |
      | 1     | 1.5   |
      | 3     | 2.5   |

  @phase13 @c9
  Scenario: US6-20 - a closed door doesn't stop a cloaked ghost, and stays closed
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And a "Door" is set in the wall at (122, 100)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has left, at most 8000 ticks
    Then the home side has no "Silver"
    And the ghost "Boo" has been on the cell (122, 100)
    And no door has been opened
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

  @phase13 @c9
  Scenario: US6-20 - with all goods indoors the encounter still comes and the ghosts get them
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And 75 "Silver" are stored at (125, 100)
    When the "ghost thieves" encounter happens at the home end
    Then the newcomers are cloaked ghost thieves
    When the game runs for 4000 ticks
    Then the home side has no "Silver"
    And no errors were logged

  @phase13 @c9
  Scenario: Edge - a cloaked ghost cut off from the portal by walls glides through
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (115, 100)
    And the altar is sealed off by walls
    When the game runs until the ghost "Boo" has left, at most 8000 ticks
    Then the home side has no "Silver"
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

  @phase13 @c9
  Scenario: Edge - cloaked ghosts don't go for goods in places the player hasn't discovered
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And 75 "Silver" are stored at (125, 100)
    And the cells from (123, 98) to (127, 102) are undiscovered
    When the "ghost thieves" encounter is tried at the home end
    Then nothing has come through
    Given a ghost thief "Boo" stands at (108, 100)
    When the game runs for 2500 ticks
    Then the home side still has its 75 "Silver"
    And no errors were logged

  @phase13 @c9
  Scenario Outline: US6-21 - going into a room of <wall> breaks the cloak for good, and the ghost comes out inside
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "<wall>" stands from (122, 97) to (128, 103)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has lost its cloak, at most 3000 ticks
    Then the ghost "Boo" stands inside the walls from (122, 97) to (128, 103)
    When the game runs for 1500 ticks
    Then the ghost "Boo" has lost its cloak
    And the ghost "Boo" stands inside the walls from (122, 97) to (128, 103)
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

    Examples:
      | wall                    |
      | TM_AetherConductingWall |
      | TM_AetherBlockingWall   |
      | TM_AetherFilteringWall  |

  @phase13 @c9
  Scenario Outline: US6-21 - going through a <door> breaks the cloak
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And a "<door>" is set in the wall at (122, 100)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has lost its cloak, at most 3000 ticks
    Then the ghost "Boo" stands inside the walls from (122, 97) to (128, 103)
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

    Examples:
      | door                        |
      | TM_AetherConductingDoor     |
      | TM_AetherBlockingDoor       |
      | TM_AetherFilteringDoor      |
      | TM_AetherConductingAutodoor |
      | TM_AetherBlockingAutodoor   |
      | TM_AetherFilteringAutodoor  |

  @phase13 @c9
  Scenario: US6-21 - an open aether door breaks the cloak too
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And a "TM_AetherBlockingDoor" is set in the wall at (122, 100)
    And the door at (122, 100) is standing open
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has lost its cloak, at most 3000 ticks
    Then the ghost "Boo" stands inside the walls from (122, 97) to (128, 103)
    And no errors were logged

  @phase13 @c9
  Scenario: US6-21 - a ghost heading out through aether walls comes out on the outside
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "TM_AetherBlockingWall" stands from (97, 97) to (103, 103)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (102, 100)
    When the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    Then the ghost "Boo" stands on a free cell within 1 cells of (104, 100)
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And no errors were logged

  @phase13 @c9
  Scenario Outline: Edge - an aether wall backed by <backing> lets the ghost out at the first free spot beyond
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "TM_AetherBlockingWall" stands from (118, 96) to (118, 104)
    And a solid block of "<backing>" stands from (119, 96) to (120, 104)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has lost its cloak, at most 3000 ticks
    Then the ghost "Boo" stands on a free cell within 1 cells of (121, 100)
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And no errors were logged

    Examples:
      | backing |
      | Granite |
      | Wall    |

  @phase13 @c9
  Scenario Outline: US6-22 - with its cloak broken a ghost goes in and out through a <door>, which opens for it
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And a "<door>" is set in the wall at (122, 100)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    And the cloak of "Boo" is broken
    When the game runs until the ghost "Boo" carries loot, at most 4000 ticks
    Then the door at (122, 100) has been opened
    When the game runs until the ghost "Boo" has left, at most 8000 ticks
    Then the home side has no "Silver"
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

    Examples:
      | door                       |
      | Door                       |
      | Autodoor                   |
      | TM_AetherConductingDoor    |
      | TM_AetherBlockingDoor      |
      | TM_AetherFilteringAutodoor |

  @phase13 @c9
  Scenario: US6-22 - a door the player has forbidden opens for an uncloaked ghost too
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And a "Door" is set in the wall at (122, 100)
    And the door at (122, 100) is forbidden
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    And the cloak of "Boo" is broken
    When the game runs until the ghost "Boo" carries loot, at most 4000 ticks
    Then the door at (122, 100) has been opened
    And no errors were logged

  @phase13 @c9
  Scenario: US6-22 - walls stop a ghost whose cloak is broken
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    And the cloak of "Boo" is broken
    When the game runs for 4000 ticks
    Then the home side still has its 75 "Silver"
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

  @phase13 @c9
  Scenario Outline: US6-23 - a cloak broken inside a wall by <means> puts the ghost on the nearest free spot, and it walks on with its loot
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (112, 96) to (112, 104)
    And a ghost thief "Boo" stands at (118, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    When the game runs until the ghost "Boo" is on the cell (112, 100), at most 3000 ticks
    And the ghost "Boo" is stunned where it is
    And <breaking>
    And the game runs for 120 ticks
    Then the ghost "Boo" has lost its cloak
    And the ghost "Boo" stands on a free cell within 3 cells of (112, 100)
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And the ghost "Boo" carries loot
    When the game runs until the ghost "Boo" has left, at most 8000 ticks
    Then no errors were logged

    Examples:
      | means        | breaking                                                               |
      | a grenade    | a void aether silence grenade goes off beside the ghost "Boo"          |
      | a suppressor | a working aether field suppressor is put up beside the ghost "Boo"     |

  @phase13 @c9
  Scenario Outline: US6-24 SC-002 - a cloaked ghost saved inside <solid> is still there after loading, so is the <solid>, and it glides on
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "<solid>" stands from (110, 96) to (114, 104)
    And 75 "Silver" are stored at (125, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (122, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the game runs until the ghost "Boo" is on the cell (112, 100), at most 3000 ticks
    And I note where the ghost "Boo" is
    And I save and reload the game
    Then the ghost "Boo" is where it was noted
    And the ghost "Boo" is inside something solid
    And the ghost "Boo" still has its cloak
    And the ghost "Boo" carries loot
    And nothing built for the test has been damaged or destroyed
    And the census shows nothing lost and nothing duplicated
    When the game runs until the ghost "Boo" has left, at most 6000 ticks
    Then the home side has no "Silver"
    And no errors were logged

    Examples:
      | solid   |
      | Wall    |
      | Granite |

  @phase13 @c9
  Scenario: US6-24 SC-002 - a ghost saved in a closed door leaves the door there and closed after loading
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (112, 96) to (112, 104)
    And a "Door" is set in the wall at (112, 100)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (122, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the game runs until the ghost "Boo" is on the cell (112, 100), at most 3000 ticks
    And I note where the ghost "Boo" is
    And I save and reload the game
    Then the ghost "Boo" is where it was noted
    And the ghost "Boo" still has its cloak
    And the door at (112, 100) is closed
    And nothing built for the test has been damaged or destroyed
    When the game runs until the ghost "Boo" has left, at most 6000 ticks
    Then the home side has no "Silver"
    And no errors were logged

  @phase13 @c9
  Scenario: Edge - a cloaked ghost with nothing left to take is not left waiting inside a wall
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (112, 96) to (118, 104)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" is on the cell (115, 100), at most 3000 ticks
    Given there is nothing on the home side that ghosts may steal
    When the game runs for 3000 ticks
    Then the ghost "Boo" is gone or stands on a free cell
    And no errors were logged

  # --- tag (C10): US6-25 and FR-022 --------------------------------------------------------------------------

  @phase13 @c10
  Scenario: US6-25 - a mage chases a moving ghost and the cloak breaks the moment they stand next to it
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (145, 100)
    And a colonist named "Ana" stands at (125, 92)
    And "Ana" is a mage with full mana
    And a ghost thief "Boo" stands at (108, 100)
    When I press the Break cloak button of the ghost "Boo"
    And the game runs until the ghost "Boo" has lost its cloak, at most 4000 ticks
    Then "Ana" was next to the ghost "Boo" when the cloak broke
    And the cloak of "Boo" broke as soon as "Ana" stood next to it
    And the mana of "Ana" is between 0 and 95 percent
    And no errors were logged

  @phase13 @c10
  Scenario: US6-25 - with the ghost inside a wall the mage follows and waits, and keeps the order
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (106, 96) to (112, 104)
    And a colonist named "Ana" stands at (115, 75)
    And "Ana" is a mage with full mana
    And a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    When I press the Break cloak button of the ghost "Boo"
    And the game runs until the ghost "Boo" is on the cell (109, 100), at most 3000 ticks
    And the ghost "Boo" is stunned where it is
    Then the ghost "Boo" still has its cloak
    When the game runs for 1500 ticks
    Then the ghost "Boo" still has its cloak
    And "Ana" is on the way to break the cloak of "Boo"
    And "Ana" is within 8 cells of the ghost "Boo"
    When what was built from (106, 96) to (112, 104) is taken down
    And the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    Then "Ana" was next to the ghost "Boo" when the cloak broke
    And no errors were logged

  @phase13 @c10
  Scenario: US6-25 - with the ghost walled off out of reach the mage doesn't give up the order
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Ana" stands at (115, 75)
    And "Ana" is a mage with full mana
    When I press the Break cloak button of the ghost "Boo"
    And the ghost "Boo" is walled in
    And the game runs for 2500 ticks
    Then the ghost "Boo" still has its cloak
    And "Ana" is on the way to break the cloak of "Boo"
    When what was built from (113, 98) to (117, 102) is taken down
    And the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    Then "Ana" was next to the ghost "Boo" when the cloak broke
    And no errors were logged

  @phase13 @c10
  Scenario Outline: FR-022 - the order ends when <end>
    Given a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a colonist named "Ana" stands at (115, 70)
    And "Ana" is a mage with full mana
    When I press the Break cloak button of the ghost "Boo"
    And <what happens>
    And the game runs for 120 ticks
    Then "Ana" is not breaking any cloak
    And no errors were logged

    Examples:
      | end                                | what happens                             |
      | the mage's mana no longer suffices | the mana of "Ana" is set to 0 percent    |
      | the ghost is gone                  | the ghost "Boo" is removed from the game |
      | the cloak is broken another way    | the cloak of "Boo" is broken             |
      | the player ends it                 | everyone in "Ana" is interrupted and drafted |

  # --- findings of the first code review (task T099, a to d and f) -------------------------------------------

  # Ana stands on the ghost's way, so that it comes to her: an empty-handed ghost is faster than she is
  # and would get past her to the goods if she had to chase it.
  @phase13 @t099
  Scenario Outline: T099a - a cloak broken by <means> halfway to the goods, and the ghost walks on without jumping back
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (145, 100)
    And a colonist named "Ana" stands at (130, 100)
    And "Ana" is a mage with full mana
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" is on the cell (120, 100), at most 3000 ticks
    And <breaking>
    And the game runs until the ghost "Boo" has lost its cloak, at most 1500 ticks
    Then the ghost "Boo" carries nothing
    And the cloak of "Boo" broke at least 8 cells from (108, 100)
    When the game runs until the ghost "Boo" carries loot, at most 4000 ticks
    Then from the break of its cloak on, the ghost "Boo" has never moved more than one cell at a time
    When the game runs until the ghost "Boo" has left, at most 10000 ticks
    Then from the break of its cloak on, the ghost "Boo" has never moved more than one cell at a time
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And the home side has no "Silver"
    And no errors were logged

    Examples:
      | means          | breaking                                                  |
      | a mage's touch | I press the Break cloak button of the ghost "Boo"         |
      | a grenade      | the blast of an aether silence grenade hits the ghost "Boo" |

  @phase13 @t099
  Scenario Outline: T099a - a cloak broken by <means> on the way back with loot, and the ghost walks on without jumping back
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (145, 100)
    And a colonist named "Ana" stands at (124, 103)
    And "Ana" is a mage with full mana
    And a ghost thief "Boo" stands at (135, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the game runs until the ghost "Boo" is on the cell (132, 100), at most 3000 ticks
    And <breaking>
    And the game runs until the ghost "Boo" has lost its cloak, at most 2000 ticks
    Then the ghost "Boo" carries loot
    And the cloak of "Boo" broke at least 8 cells from (145, 100)
    When the game runs until the ghost "Boo" has left, at most 10000 ticks
    Then from the break of its cloak on, the ghost "Boo" has never moved more than one cell at a time
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And the home side has no "Silver"
    And no errors were logged

    Examples:
      | means          | breaking                                                  |
      | a mage's touch | I press the Break cloak button of the ghost "Boo"         |
      | a grenade      | the blast of an aether silence grenade hits the ghost "Boo" |

  @phase13 @t099
  Scenario: T099a - a cloak broken at a room's aether door, and the ghost walks on without jumping back
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "Wall" stands from (122, 97) to (128, 103)
    And a "TM_AetherBlockingDoor" is set in the wall at (122, 100)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (108, 100)
    When the game runs until the ghost "Boo" has lost its cloak, at most 3000 ticks
    And the game runs until the ghost "Boo" carries loot, at most 4000 ticks
    Then from the break of its cloak on, the ghost "Boo" has never moved more than one cell at a time
    When the game runs until the ghost "Boo" has left, at most 10000 ticks
    Then from the break of its cloak on, the ghost "Boo" has never moved more than one cell at a time
    And the home side has no "Silver"
    And no errors were logged

  # The straight line from the ghost to the goods is a diagonal through the missing corner (122, 97),
  # and on to (123, 98) between the two walls beside it.
  @phase13 @t099
  Scenario: T099b - an aether room without its corner blocks, approached diagonally, still breaks the cloak
    Given there is nothing on the home side that ghosts may steal
    And a closed room of "TM_AetherBlockingWall" stands from (122, 97) to (128, 103)
    And what was built from (122, 97) to (122, 97) is taken down
    And what was built from (128, 97) to (128, 97) is taken down
    And what was built from (122, 103) to (122, 103) is taken down
    And what was built from (128, 103) to (128, 103) is taken down
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (115, 90)
    When the game runs until the ghost "Boo" has lost its cloak, at most 3000 ticks
    Then the ghost "Boo" has been on the cell (122, 97)
    And the ghost "Boo" stands inside the walls from (122, 97) to (128, 103)
    And the ghost "Boo" has never been inside something solid with its cloak broken
    And nothing built for the test has been damaged or destroyed
    And no errors were logged

  @phase13 @t099
  Scenario: T099c SC-002 - the portal closes on a ghost gliding over an undiscovered place, and its loot lands in a discovered one
    Given there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (122, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    And the cells from (108, 94) to (118, 106) are undiscovered
    And I take a census of the colony
    When the game runs until the ghost "Boo" is on the cell (113, 100), at most 3000 ticks
    And the portal is closed early
    Then no ghost thieves are on the map
    And what the ghost "Boo" dropped lies in a discovered place, free to use
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  @phase13 @t099
  Scenario: T099c - a cloak broken over an undiscovered place puts the ghost in a discovered one, with its loot
    Given there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (122, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    And the cells from (108, 94) to (118, 106) are undiscovered
    When the game runs until the ghost "Boo" is on the cell (113, 100), at most 3000 ticks
    And the blast of an aether silence grenade hits the ghost "Boo"
    Then the ghost "Boo" has lost its cloak
    And the ghost "Boo" stands on a free cell within 8 cells of (113, 100)
    And the ghost "Boo" carries loot
    And no errors were logged

  @phase13 @t099
  Scenario: T099d - a mage beside a ghost in a closed door can't touch it until it is out of the door
    Given there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (112, 96) to (112, 104)
    And a "Door" is set in the wall at (112, 100)
    And a ghost thief "Boo" stands at (122, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    When the game runs until the ghost "Boo" is on the cell (112, 100), at most 3000 ticks
    And the ghost "Boo" is stunned where it is
    Then the ghost "Boo" is inside something solid
    Given a colonist named "Ana" stands at (113, 100)
    And "Ana" is a mage with full mana
    When everyone in "Ana" is interrupted and drafted
    And I press the Break cloak button of the ghost "Boo"
    And the game runs for 600 ticks
    Then the ghost "Boo" still has its cloak
    And "Ana" is on the way to break the cloak of "Boo"
    And the mana of "Ana" is between 99 and 100 percent
    When what was built from (112, 100) to (112, 100) is taken down
    And the game runs until the ghost "Boo" has lost its cloak, at most 300 ticks
    Then "Ana" was next to the ghost "Boo" when the cloak broke
    And no errors were logged

  # Walls north, south, east and west of the ghost: every diagonal cell is across a sealed corner.
  @phase13 @t099
  Scenario: T099d - a mage across a sealed corner from a ghost can't touch it until a wall is gone
    Given there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is held where it is
    And a solid block of "Wall" stands from (116, 100) to (116, 100)
    And a solid block of "Wall" stands from (114, 100) to (114, 100)
    And a solid block of "Wall" stands from (115, 101) to (115, 101)
    And a solid block of "Wall" stands from (115, 99) to (115, 99)
    And a colonist named "Ana" stands at (116, 101)
    And "Ana" is a mage with full mana
    When everyone in "Ana" is interrupted and drafted
    And I press the Break cloak button of the ghost "Boo"
    And the game runs for 600 ticks
    Then the ghost "Boo" still has its cloak
    And "Ana" is on the way to break the cloak of "Boo"
    And the mana of "Ana" is between 99 and 100 percent
    When what was built from (116, 100) to (116, 100) is taken down
    And the game runs until the ghost "Boo" has lost its cloak, at most 300 ticks
    Then "Ana" was next to the ghost "Boo" when the cloak broke
    And no errors were logged

  # 700 silver of cloth is several stacks' worth; the source stack stays 17 cells from the drop.
  @phase13 @t099
  Scenario: T099f SC-002 - a load of more than one stack is dropped in pieces that are all free to use
    Given there is nothing on the home side that ghosts may steal
    And a single stack of 1000 "Cloth" lies at (135, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (125, 100)
    And the value the ghost "Boo" takes is set to 700 silver
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    Then the ghost "Boo" carries more than one stack of "Cloth"
    When the game runs until the ghost "Boo" is on the cell (118, 100), at most 3000 ticks
    And the portal is closed early
    Then what the ghost "Boo" dropped lies in several pieces, every one free to use
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  # --- how many, how much (C11): US6-26 to US6-28 ------------------------------------------------------------

  @phase13 @c11
  Scenario Outline: US6-26 - at a colony wealth of <wealth>, <count> ghosts come
    Given 200 "Silver" are stored at (112, 100)
    And the colony's wealth is taken to be <wealth>
    When the "ghost thieves" encounter happens at the home end
    Then <count> newcomers have come through
    And the newcomers are cloaked ghost thieves
    And no errors were logged

    Examples:
      | wealth  | count |
      | 0       | 2     |
      | 49999   | 2     |
      | 50000   | 3     |
      | 149999  | 3     |
      | 150000  | 5     |
      | 299999  | 5     |
      | 300000  | 6     |
      | 499999  | 6     |
      | 500000  | 8     |
      | 2000000 | 8     |

  @phase13 @c11
  Scenario Outline: US6-27 - from a very large stack of <item> a ghost takes 300 to 700 silver's worth, and the rest stays
    Given there is nothing on the home side that ghosts may steal
    And a single stack of 10000 "<item>" lies at (125, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (115, 100)
    Then the value the ghost "Boo" takes is between 300 and 700 silver
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    Then the loot of the ghost "Boo" is worth at most 700 silver and at least 300 silver less one item
    And the stack at (125, 100) holds 10000 "<item>" less what the ghost "Boo" carries
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | item   |
      | Silver |
      | Gold   |

  @phase13 @c11
  Scenario: US6-27 - a stack worth less than the ghost's own value is taken whole, and the ghost leaves
    Given there is nothing on the home side that ghosts may steal
    And a single stack of 100 "Silver" lies at (125, 100)
    And a ghost thief "Boo" stands at (115, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    Then the ghost "Boo" carries 100 "Silver"
    And the ghost "Boo" is heading for the altar
    And no errors were logged

  @phase13 @c11
  Scenario: US6-27 FR-040 - a ghost takes at least one item, however much that item is worth
    Given there is nothing on the home side that ghosts may steal
    And a single stack of 20 "Gold" lies at (125, 100)
    And a ghost thief "Boo" stands at (115, 100)
    And the value the ghost "Boo" takes is set to 5 silver
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    Then the ghost "Boo" carries 1 "Gold"
    And no errors were logged

  @phase13 @c11
  Scenario: FR-040 - each ghost picks its own value once, and keeps it through saving and loading
    Given there is nothing on the home side that ghosts may steal
    Then 30 ghosts arriving pick values between 300 and 700 silver, not all the same
    Given a ghost thief "Boo" stands at (115, 100)
    And I note the value the ghost "Boo" takes
    When the game runs for 250 ticks
    And I save and reload the game
    Then the value the ghost "Boo" takes is the noted one
    And no errors were logged

  @phase13 @c11
  Scenario: US6-28 - several ghosts go for one stack that holds enough for all of them
    Given there is nothing on the home side that ghosts may steal
    And a single stack of 10000 "Silver" lies at (125, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (115, 100)
    And a ghost thief "Hiss" stands at (115, 102)
    And a ghost thief "Wisp" stands at (115, 98)
    When the game runs for 30 ticks
    Then the ghost "Boo" is heading for the stack at (125, 100)
    And the ghost "Hiss" is heading for the stack at (125, 100)
    And the ghost "Wisp" is heading for the stack at (125, 100)
    When the game runs until the ghost "Boo" carries loot, at most 3000 ticks
    And the game runs until the ghost "Hiss" carries loot, at most 1500 ticks
    And the game runs until the ghost "Wisp" carries loot, at most 1500 ticks
    Then the ghosts together carry at most 2100 "Silver"
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  @phase13 @c11
  Scenario: US6-28 - ghosts sharing a stack never take more than is there
    Given there is nothing on the home side that ghosts may steal
    And a single stack of 500 "Silver" lies at (125, 100)
    And I take a census of the colony
    And a ghost thief "Boo" stands at (115, 100)
    And the value the ghost "Boo" takes is set to 400 silver
    And a ghost thief "Hiss" stands at (115, 102)
    And the value the ghost "Hiss" takes is set to 400 silver
    And a ghost thief "Wisp" stands at (115, 98)
    And the value the ghost "Wisp" takes is set to 400 silver
    When the game runs for 600 ticks
    Then the ghosts together carry at most 500 "Silver"
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  # --- Combat Extended: US6-15 -------------------------------------------------------------------------------

  # on hold: Combat Extended, owner 2026-12-25
  @ce @wip
  Scenario: US6-15 - with Combat Extended real gunfire leaves a cloaked ghost unharmed and hurts an uncloaked one
    Then mod "CETeam.CombatExtended" is loaded
    Given a colonist named "Ana" stands at (110, 108)
    And "Ana" is armed with a rifle and ammunition
    And a ghost thief "Boo" stands at (110, 100)
    And the ghost "Boo" is held where it is
    When I order "Ana" to shoot the ghost "Boo"
    And the game runs for 900 ticks
    Then "Ana" has shot at the ghost "Boo"
    And the ghost "Boo" has taken no damage
    When the cloak of "Boo" is broken
    And I order "Ana" to shoot the ghost "Boo"
    And the game runs for 900 ticks
    Then the ghost "Boo" has taken damage
    And no errors were logged
