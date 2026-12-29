Feature: US2 - The clock runs out
  Spec 001 (specs/001-aether-portal/spec.md), User Story 2, plus the parts of US1 and the edge cases
  that need a portal to close. Needs phases 3 and 4 of tasks.md and nothing later.
  SC-002 / FR-017: no crossing, closing, save or load may delete, duplicate or trap a pawn or item.

  Time left is set by a step, so no scenario waits game days. One day is 60000 ticks.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And a fully charged portal altar stands at (100, 100)

  # --- US2-1 and US2-2: the clock and the warning -------------------------------------------------

  Scenario: US2-1 - with default options the portal starts at three days, shown the same at both ends
    When the portal is opened
    Then the portal has between 2.95 and 3 days left
    And the altar and the portal back show the same time left
    When the game runs for 2500 ticks
    Then the portal has between 2.9 and 2.96 days left
    And the altar and the portal back show the same time left

  Scenario: US2-2 - one warning when half a day is left, and it takes the player to the travellers
    Given a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    When the portal has 0.6 days left
    And the game runs for 600 ticks
    Then 0 low-time warnings have been sent
    When the portal has 0.505 days left
    And the game runs for 900 ticks
    Then 1 low-time warnings have been sent
    And the low-time warning points at "Ana"
    When the game runs for 2500 ticks
    Then 1 low-time warnings have been sent

  Scenario: US2-2 - the warning is not sent again after saving and loading
    Given a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    And the portal has 0.49 days left
    And the game runs for 600 ticks
    When I save and reload the game
    And the game runs for 600 ticks
    Then 1 low-time warnings have been sent

  # --- US2-3, US2-4: time runs out -----------------------------------------------------------------

  Scenario: US2-3 - time runs out, both ends close, nobody is hurt and the stranded are named
    Given a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (94, 102)
    And a colony-animal named "Rex" stands at (94, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And the portal is opened
    And everyone in "Ana, Rex" is placed on the far side
    And I take a census of the colony
    When the portal has 0.01 days left
    And the game runs for 900 ticks
    Then the portal is closed
    And no portal back stands on the far side
    And nobody can cross from the altar
    And everyone in "Ana, Rex" is on the far side
    And everyone in "Ben" is on the home side
    And everyone in "Ana, Ben, Rex" is alive and unhurt
    And the player was told that "Ana, Rex" are stranded
    And the alert list does not show the open portal
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: US2-4 SC-004 - stranded travellers form a caravan with their animals and set out for home
    Given a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (94, 102)
    And a colony-animal named "Rex" stands at (94, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And the portal is opened
    And everyone in "Ana, Ben, Rex" is placed on the far side
    And "Ben" is knocked down
    And I take a census of the colony
    When the portal is closed early
    And everyone in "Ana, Ben, Rex" forms a caravan on the far side and sets out for home
    Then everyone in "Ana, Ben, Rex" is in a caravan heading for the colony
    And the census shows nothing lost and nothing duplicated
    When the game runs for 1000 ticks
    Then the far map is gone
    And no errors were logged

  # --- US2-5: closing early -------------------------------------------------------------------------

  Scenario: US2-5 - closing early asks first, names who is away, and closes at once
    Given a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    When I choose to close the portal at the altar
    Then a confirmation is open that names "Ana"
    When I cancel the confirmation
    Then the portal is open
    When I choose to close the portal at the altar
    And I accept the confirmation
    Then the portal is closed
    And no portal back stands on the far side
    And everyone in "Ana" is on the far side
    And everyone in "Ana" is alive and unhurt
    And no errors were logged

  Scenario: US2-5 - closing early with everyone at home still asks, then closes
    Given the portal is opened
    When I choose to close the portal at the altar
    And I accept the confirmation
    Then the portal is closed
    And no errors were logged

  Scenario: Edge - the portal cannot be closed from the far side, and the game goes on with everyone away
    Given the portal is opened
    And every colonist of the colony is placed on the far side
    Then the portal back offers no way to close the portal
    When the game runs for 3000 ticks
    Then the game is not over
    When the portal is closed early
    And the game runs for 3000 ticks
    Then the game is not over
    And no errors were logged

  # --- First playtest (T078): closing leaves the altar allowed ------------------------------------------

  @phase12
  Scenario Outline: T078 - closing the portal by <way> does not forbid the altar or flip any of its on-off buttons
    Given I note the altar's on-off buttons
    And the portal is opened
    When <closing>
    And the game runs for 900 ticks
    Then the portal is closed
    And the altar is not forbidden
    And the altar's on-off buttons are as noted
    And no errors were logged

    Examples:
      | way           | closing                        |
      | closing early | the portal is closed early     |
      | time running out | the portal has 0.01 days left |

  # The closing cancels whatever was on its way to the altar: the likeliest place for a stray forbid.
  @phase12
  Scenario: T078 - closing while a group is on its way through does not forbid the altar
    Given a colonist named "Ana" stands at (80, 100)
    And a colony-animal named "Rex" stands at (76, 98)
    And I note the altar's on-off buttons
    And the portal is opened
    When I order "Ana, Rex" through from the altar
    And the game runs for 60 ticks
    And the portal is closed early
    And the game runs for 600 ticks
    Then the altar is not forbidden
    And the altar's on-off buttons are as noted
    And no errors were logged

  # --- US1-7 and the end of US1-10 -------------------------------------------------------------------

  Scenario: US1-7 - the next opening picks a new destination
    Given the portal is opened
    And I note the destination
    When the portal is closed early
    And the game runs for 600 ticks
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the destination differs from the noted one
    And no errors were logged

  Scenario: US1-10 - once the first portal has closed, the charged altar can be switched on again
    Given a colonist named "Ana" stands at (92, 100)
    And the portal is opened
    When the portal is closed early
    And the altar's progress is set to 100 percent
    And "Ana" is ordered to switch on the portal
    And the game runs until the portal is open, at most 3000 ticks
    Then the portal is open

  Scenario: FR-007 - the altar starts empty again only when the portal closes
    Given the portal is opened
    Then the altar's progress is between 0 and 0 percent
    When the portal is closed early
    Then the altar's progress is between 0 and 0 percent
    And the altar reports the state "nothing charging"

  # --- US2-6 and SC-002: saving and loading around a closing ------------------------------------------

  Scenario: US2-6 - saving and loading keeps everyone, the portal and the time left
    Given a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (94, 102)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    And the portal has 1.5 days left
    And I take a census of the colony
    And I note the time left
    When I save and reload the game
    Then the portal is open
    And the time left is the noted one
    And everyone in "Ana" is on the far side
    And everyone in "Ben" is on the home side
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: SC-002 - save and load after closing keeps the stranded and their map
    Given a colonist named "Ana" stands at (94, 100)
    And a colony-animal named "Rex" stands at (94, 98)
    And everyone in "Ana, Rex" is outfitted for the trip
    And the portal is opened
    And everyone in "Ana, Rex" is placed on the far side
    And I take a census of the colony
    And the portal is closed early
    When I save and reload the game
    And the game runs for 1000 ticks
    Then the portal is closed
    And everyone in "Ana, Rex" is on the far side
    And the census shows nothing lost and nothing duplicated
    When everyone in "Ana, Rex" forms a caravan on the far side and sets out for home
    Then everyone in "Ana, Rex" is in a caravan heading for the colony
    And no errors were logged

  # --- Edge: the portal closes in the middle of a crossing ---------------------------------------------

  Scenario Outline: SC-002 Edge - the portal closes while a group is going through, and nobody is half across
    Given a colonist named "Ana" stands at (96, 100)
    And a colonist named "Ben" stands at (80, 102)
    And a colony-animal named "Rex" stands at (76, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And I take a census of the colony
    And the portal is opened
    When I order "Ana, Ben, Rex" through from the altar
    And the game runs for <ticks> ticks
    And the portal is closed early
    And I note where everyone in "Ana, Ben, Rex" is
    And the game runs for 2000 ticks
    Then everyone in "Ana, Ben, Rex" is on the side noted
    And everyone in "Ana, Ben, Rex" is alive and unhurt
    And nobody is still trying to use the portal
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | ticks |
      | 1     |
      | 150   |
      | 300   |
      | 420   |

  Scenario Outline: SC-002 Edge - the portal closes while travellers are on their way home
    Given a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (94, 102)
    And a colony-animal named "Rex" stands at (94, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And the portal is opened
    And everyone in "Ana, Ben, Rex" is placed 20 cells from the portal back
    And I take a census of the colony
    When I order "Ana, Ben, Rex" through from the portal back
    And the game runs for <ticks> ticks
    And the portal is closed early
    And I note where everyone in "Ana, Ben, Rex" is
    And the game runs for 2000 ticks
    Then everyone in "Ana, Ben, Rex" is on the side noted
    And nobody is still trying to use the portal
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | ticks |
      | 1     |
      | 200   |
      | 320   |

  Scenario: SC-002 Edge - the portal closes while a downed colonist is being carried towards it
    Given a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (70, 100)
    And "Ben" is knocked down
    And I take a census of the colony
    And the portal is opened
    When I order "Ana, Ben" through from the altar
    And the game runs until "Ana" is carrying "Ben", at most 3000 ticks
    And the portal is closed early
    And the game runs for 2000 ticks
    Then everyone in "Ana, Ben" is on the home side
    And everyone in "Ben" is alive and unhurt
    And nobody is still trying to use the portal
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  # --- Edge: the altar or the colony is lost ------------------------------------------------------------

  Scenario Outline: Edge - losing the altar closes the portal and strands the travellers, unharmed
    Given a colonist named "Ana" stands at (94, 100)
    And a colony-animal named "Rex" stands at (94, 98)
    And everyone in "Ana, Rex" is outfitted for the trip
    And the portal is opened
    And everyone in "Ana, Rex" is placed on the far side
    And I take a census of the colony
    When the portal altar is <lost>
    And the game runs for 600 ticks
    Then the portal is closed
    And no portal back stands on the far side
    And everyone in "Ana, Rex" is on the far side
    And everyone in "Ana, Rex" is alive and unhurt
    And the census shows nothing lost and nothing duplicated
    When everyone in "Ana, Rex" forms a caravan on the far side and sets out for home
    Then everyone in "Ana, Rex" is in a caravan heading for the colony
    And no errors were logged

    Examples:
      | lost                  |
      | destroyed             |
      | deconstructed         |
      | taken off the map     |

  Scenario: Edge - the colony is abandoned while travellers are away, and they and their map carry on
    Given a colonist named "Ana" stands at (94, 100)
    And everyone in "Ana" is outfitted for the trip
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    When the home colony is abandoned
    And the game runs for 1000 ticks
    Then the portal is closed
    And everyone in "Ana" is on the far side
    And everyone in "Ana" is alive and unhurt
    And everyone in "Ana" still carries what they set out with
    And the game is not over
    And no errors were logged

  # --- US2-7, US2-8, US2-9: the far map ------------------------------------------------------------------

  Scenario: US2-7 - with nobody of the colony there, the far map is removed with the items left on it
    Given the portal is opened
    And 40 "Gold" are stored on the far side
    When the portal is closed early
    And the game runs for 2000 ticks
    Then the far map is gone
    And no errors were logged

  Scenario: FR-016 - the far map stays while the portal is open, even with nobody on it
    Given the portal is opened
    When the game runs for 2000 ticks
    Then the far map is still there

  Scenario Outline: US2-8 - the far map stays while a stranded colonist is on it, downed or not
    Given a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    And "Ana" is <condition>
    When the portal is closed early
    And the game runs for 5000 ticks
    Then the far map is still there
    And everyone in "Ana" is on the far side

    Examples:
      | condition    |
      | kept healthy |
      | knocked down |

  Scenario: US2-9 - with only colony animals left the map stays, until a caravan fetches them
    Given a colony-animal named "Rex" stands at (94, 98)
    And the portal is opened
    And everyone in "Rex" is placed on the far side
    And I take a census of the colony
    When the portal is closed early
    And the game runs for 5000 ticks
    Then the far map is still there
    When a caravan from the colony reaches the far site and takes "Rex" away
    And the game runs for 2000 ticks
    Then everyone in "Rex" is in a caravan
    And the far map is gone
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: US2-9 - with only colony animals left, the player can give them up, after confirming
    Given a colony-animal named "Rex" stands at (94, 98)
    And the portal is opened
    And everyone in "Rex" is placed on the far side
    And the portal is closed early
    And the game runs for 600 ticks
    When I choose to give up the animals on the far site
    Then a confirmation is open that names "Rex"
    When I cancel the confirmation
    And the game runs for 1000 ticks
    Then the far map is still there
    When I choose to give up the animals on the far site
    And I accept the confirmation
    And the game runs for 2000 ticks
    Then the far map is gone
    And no errors were logged

  Scenario: FR-016 - animals cannot be given up while a colonist is still there
    Given a colonist named "Ana" stands at (94, 100)
    And a colony-animal named "Rex" stands at (94, 98)
    And the portal is opened
    And everyone in "Ana, Rex" is placed on the far side
    And the portal is closed early
    Then the far site offers no way to give up the animals
