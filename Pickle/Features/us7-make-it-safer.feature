Feature: US7 - Make it safer
  Spec 001 (specs/001-aether-portal/spec.md), User Story 7. Needs phases 3 to 9 of tasks.md.
  Costs and odds are first guesses, so the checks compare the steps with each other.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And an opened portal altar stands at (100, 100)

  Scenario: US7-1 - colonists bring the materials and do the work, and the altar gains one step
    Given all the materials for the next upgrade lie beside the altar
    And a colonist named "Hal" stands at (95, 100)
    And "Hal" does only the work "Hauling, Construction"
    When I order the altar's next upgrade
    And the game runs until the altar is at upgrade step 1, at most 60000 ticks
    Then the materials for that upgrade have been used up
    And no errors were logged

  Scenario: US7-2 FR-025 - each upgrade costs more than the last, and only the later two need aether crystals
    Then each of the three upgrades costs more than the one before
    And upgrade 1 needs unrefined magicyte and no aether crystals
    And upgrade 2 needs aether crystals
    And upgrade 3 needs aether crystals

  Scenario: US7-3 - two floating crystals, then four, then four with everything glowing brighter
    Then the altar shows 0 floating crystals
    When the altar is set to upgrade step 1
    Then the altar shows 2 floating crystals
    When the altar is set to upgrade step 2
    Then the altar shows 4 floating crystals
    And the altar is not drawn with the brighter glow
    When the altar is set to upgrade step 3
    Then the altar shows 4 floating crystals
    And the altar is drawn with the brighter glow

  Scenario Outline: US7-4 SC-005 - each step makes both encounters rarer
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    When I sample 400000 hourly rolls of "<encounter>" at 2 days open and upgrade step 0 as "step 0"
    And I sample 400000 hourly rolls of "<encounter>" at 2 days open and upgrade step 1 as "step 1"
    And I sample 400000 hourly rolls of "<encounter>" at 2 days open and upgrade step 2 as "step 2"
    And I sample 400000 hourly rolls of "<encounter>" at 2 days open and upgrade step 3 as "step 3"
    Then the sample "step 0" is larger than the sample "step 1"
    And the sample "step 1" is larger than the sample "step 2"
    And the sample "step 2" is larger than the sample "step 3"

    Examples:
      | encounter     |
      | elementals    |
      | ghost thieves |

  Scenario: US7-5 - at the third step ghosts are really rare but still come
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    When I sample 400000 hourly rolls of "ghost thieves" at 2 days open and upgrade step 0 as "step 0"
    And I sample 400000 hourly rolls of "ghost thieves" at 2 days open and upgrade step 3 as "step 3"
    Then the sample "step 3" is above 0
    And the sample "step 3" is at most 25 percent of the sample "step 0"

  Scenario: US7-4 - an upgraded altar's open portal uses its step for the odds
    Given 500 "Silver" are stored at (112, 100)
    And the altar is set to upgrade step 3
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the encounter clock uses upgrade step 3

  Scenario: US7-4 - an upgrade can be ordered and built while the portal is open, and counts from the next roll
    Given the altar's progress is set to 100 percent
    And the portal is opened
    And all the materials for the next upgrade lie beside the altar
    And a colonist named "Hal" stands at (95, 100)
    And "Hal" does only the work "Hauling, Construction"
    Then the encounter clock uses upgrade step 0
    When I order the altar's next upgrade
    And the game runs until the altar is at upgrade step 1, at most 60000 ticks
    Then the portal is open
    And the encounter clock uses upgrade step 1
    And no errors were logged

  Scenario: US7-6 - after the third step there is no further upgrade
    Given the altar is set to upgrade step 3
    Then the altar offers no further upgrade

  Scenario: US7-7 - saving and loading keeps the step
    Given the altar is set to upgrade step 2
    When I save and reload the game
    Then the altar is at upgrade step 2
    And the altar shows 4 floating crystals
    And no errors were logged

  Scenario: FR-017 - cancelling an upgrade gives the materials back
    Given all the materials for the next upgrade lie beside the altar
    And a colonist named "Hal" stands at (95, 100)
    And "Hal" does only the work "Hauling"
    And I take a census of the colony
    When I order the altar's next upgrade
    And the game runs until the altar holds all the materials for the upgrade, at most 20000 ticks
    And I cancel the altar's upgrade
    Then the altar is at upgrade step 0
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: FR-017 - destroying the altar in the middle of an upgrade gives the materials back
    Given all the materials for the next upgrade lie beside the altar
    And a colonist named "Hal" stands at (95, 100)
    And "Hal" does only the work "Hauling"
    And I take a census of the colony
    When I order the altar's next upgrade
    And the game runs until the altar holds all the materials for the upgrade, at most 20000 ticks
    And the portal altar is destroyed
    Then the census shows nothing lost and nothing duplicated
    And no errors were logged
