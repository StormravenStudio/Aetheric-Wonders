Feature: US7 - Make it safer
  Spec 001 (specs/001-aether-portal/spec.md), User Story 7. Needs phases 3 to 9 of tasks.md.
  Costs and odds are first guesses, so the checks compare the steps with each other.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And an opened portal altar stands at (100, 100)

  # Only what was laid out and what the altar took in is counted: an event that isn't ours may bring
  # more of the same materials while this runs (seen with a "New Year's Ship").
  Scenario: US7-1 - colonists bring the materials and do the work, and the altar gains one step
    Given all the materials for the next upgrade lie beside the altar
    And a colonist named "Hal" stands at (95, 100)
    And "Hal" does only the work "Hauling, Construction"
    When I order the altar's next upgrade
    And the game runs until the altar is at upgrade step 1, at most 60000 ticks
    Then the altar has used up exactly that upgrade's materials, and none of those laid out were lost or duplicated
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

  # --- C12 (task T096): how often visitors come with the shipped odds and no upgrades ------------
  # The simulated trips call EncounterScheduler.Roll hour by hour. The silver gives ghosts
  # something to steal.

  @phase13 @c12
  Scenario Outline: C12 - without upgrades <encounter> come at the agreed odds, more often the longer the portal is open
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the "<encounter>" encounter over 20000 simulated three-day trips of hourly rolls starts on <day low> to <day high> percent of days, rising from day to day, and in <trip low> to <trip high> percent of trips
    And no errors were logged

    Examples:
      | encounter     | day low | day high | trip low | trip high |
      | ghost thieves | 18      | 22       | 45       | 53        |
      | elementals    | 4       | 6        | 12       | 17        |

  # --- FR-036 (change C7, task T079): the odds on the open altar's card -------------------------
  # "The card" is what the game shows for the selected altar. A figure is for at least one start in
  # the next 24 hours, or before closing if sooner. The simulated days call EncounterScheduler.Roll
  # hour by hour, so they do not depend on whatever works out the figure that is shown.
  # Ghost thieves are only listed while there is something to steal, hence the silver.

  @phase12
  Scenario: FR-036 - the open altar's card lists both encounters, never on the portal back, and not once closed
    Given 500 "Silver" are stored at (112, 100)
    Then the altar's card has no odds line
    When the altar's progress is set to 100 percent
    And the portal is opened
    Then the altar's card shows odds for "elementals"
    And the altar's card shows odds for "ghost thieves"
    And the portal back's card shows no odds
    When the portal is closed early
    Then the altar's card has no odds line
    And no errors were logged

  @phase12
  Scenario: FR-036 - at step 0 the figures match the hourly rolls, and are higher when the portal is older
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    When the portal has been open 0 days
    Then the altar's card odds of "elementals" match 20000 simulated days of hourly rolls, within 1.5 points
    And the altar's card odds of "ghost thieves" match 20000 simulated days of hourly rolls, within 1.5 points
    When I note the odds on the altar's card as "new"
    And the portal has been open 3 days
    And I note the odds on the altar's card as "older"
    Then the odds of "elementals" noted as "older" are higher than noted as "new"
    And the odds of "ghost thieves" noted as "older" are higher than noted as "new"
    And the altar's card odds of "elementals" match 20000 simulated days of hourly rolls, within 1.5 points
    And the altar's card odds of "ghost thieves" match 20000 simulated days of hourly rolls, within 1.5 points
    And no errors were logged

  @phase12
  Scenario: FR-036 - an upgrade step lowers the figures at once, and at step 3 they still match the hourly rolls
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    And the portal has been open 3 days
    When I note the odds on the altar's card as "step 0"
    And the altar is set to upgrade step 1
    And I note the odds on the altar's card as "step 1"
    Then the odds of "elementals" noted as "step 0" are higher than noted as "step 1"
    And the odds of "ghost thieves" noted as "step 0" are higher than noted as "step 1"
    When the altar is set to upgrade step 3
    And I note the odds on the altar's card as "step 3"
    Then the odds of "elementals" noted as "step 1" are higher than noted as "step 3"
    And the odds of "ghost thieves" noted as "step 1" are higher than noted as "step 3"
    And the altar's card odds of "elementals" match 20000 simulated days of hourly rolls, within 1.5 points
    And the altar's card odds of "ghost thieves" match 20000 simulated days of hourly rolls, within 1.5 points
    And no errors were logged

  # 0.25 days is 5 hourly rolls and 0.125 days is 2, as the portal closes before the roll on its
  # closing tick. At step 3 on a new portal, 2 hours give each encounter well under half a percent
  # with the shipped odds.
  @phase12
  Scenario: FR-036 - with less than a day left the figures cover only that time, and a tiny chance reads as under 1%
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    And the portal has been open 3 days
    When I note the odds on the altar's card as "full day"
    And the portal has 0.25 days left
    And I note the odds on the altar's card as "6 hours"
    Then the odds of "elementals" noted as "full day" are higher than noted as "6 hours"
    And the odds of "ghost thieves" noted as "full day" are higher than noted as "6 hours"
    And the altar's card odds of "elementals" match 20000 simulated days of hourly rolls, within 1.5 points
    And the altar's card odds of "ghost thieves" match 20000 simulated days of hourly rolls, within 1.5 points
    When the altar is set to upgrade step 3
    And the portal has been open 0 days
    And the portal has 0.125 days left
    Then the altar's card says under 1% for "elementals"
    And the altar's card says under 1% for "ghost thieves"
    And no errors were logged

  @phase12
  Scenario: FR-036 - an encounter switched off in the options is not listed, and with both off there is no line
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    And the "elementals" encounter is switched off in the options
    Then the altar's card shows no odds for "elementals"
    And the altar's card shows odds for "ghost thieves"
    Given the "elementals" encounter is switched on in the options
    And the "ghost thieves" encounter is switched off in the options
    Then the altar's card shows odds for "elementals"
    And the altar's card shows no odds for "ghost thieves"
    Given the "elementals" encounter is switched off in the options
    Then the altar's card has no odds line
    And no errors were logged

  @phase12
  Scenario: FR-036 - ghost thieves are not listed while there is nothing they would steal
    Given there is nothing on the home side that ghosts may steal
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the altar's card shows odds for "elementals"
    And the altar's card shows no odds for "ghost thieves"
    Given 500 "Silver" are stored at (112, 100)
    When the game runs for 250 ticks
    Then the altar's card shows odds for "ghost thieves"
    And no errors were logged

  @phase12
  Scenario: FR-036 - reading the card again and again changes nothing in the game
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the altar's card shows odds for "elementals"
    And the altar's card shows odds for "ghost thieves"
    And reading the altar's card 200 times leaves the game's random state unchanged
    And no errors were logged

  # With someone away, each roll of an encounter for both ends picks one of the two. Elementals are
  # such a one, so with no room to arrive on the far side only the rolls that pick home count.
  @phase12
  Scenario: FR-036 - with a colonist away, an end where elementals can't arrive halves their rolls
    Given 500 "Silver" are stored at (112, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    And a colonist named "Ana" stands at (94, 100)
    And everyone in "Ana" is placed 15 cells from the portal back
    When the portal has been open 3 days
    Then the altar's card odds of "elementals" match 20000 simulated days of hourly rolls, within 1.5 points
    When I note the odds on the altar's card as "both ends"
    And the portal back is walled in
    And the game runs for 250 ticks
    And the portal has been open 3 days
    And I note the odds on the altar's card as "one end"
    Then the odds of "elementals" noted as "both ends" are higher than noted as "one end"
    And the altar's card odds of "elementals" match 20000 simulated days of hourly rolls, within 1.5 points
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
