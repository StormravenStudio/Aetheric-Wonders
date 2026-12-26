Feature: US6 - Ghost thieves
  Spec 001 (specs/001-aether-portal/spec.md), User Story 6. Needs phases 3, 4, 7 and 8 of tasks.md.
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

  Scenario: US6-6 - the ghost's button sends the nearest mage, who breaks the cloak from a distance for mana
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
    Then "Ana" stayed at least 5 cells away from the ghost "Boo"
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
    Then "Cal" stayed at least 5 cells away from the ghost "Boo"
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

  Scenario: Edge - a ghost cut off from the portal waits or finds another way, and causes no errors
    Given there is nothing on the home side that ghosts may steal
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (125, 101)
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
