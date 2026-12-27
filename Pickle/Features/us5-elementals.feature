Feature: US5 - Elementals slip through
  Spec 001 (specs/001-aether-portal/spec.md), User Story 5. Needs phases 3, 4 and 7 of tasks.md
  (and no upgrades: those odds are in us7-make-it-safer.feature).
  US5-7 and the rerun of this file in a Combat Extended setup are on hold (owner, 2026-12-25).

  "the newcomers" are whatever the last encounter brought. An encounter never happens by itself in a
  test; a step starts it, or a step runs the hourly encounter clock or samples its rolls.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And a fully charged portal altar stands at (100, 100)
    And the portal is opened

  Scenario: US5-1 - at home, hostile elementals appear at the altar, the player is alerted and they attack
    Given a colonist named "Ana" stands at (112, 100)
    When the "elementals" encounter happens at the home end
    Then the newcomers are hostile elementals
    And the newcomers are beside the altar
    And an alert has arrived that points at the newcomers
    When the game runs for 600 ticks
    Then the newcomers attack the colony
    And no errors were logged

  Scenario: US5-2 - with colonists on the far side, elementals appear at the portal back with the same alert
    Given a colonist named "Ana" stands at (94, 100)
    And everyone in "Ana" is placed 15 cells from the portal back
    When the "elementals" encounter happens at the far end
    Then the newcomers are hostile elementals
    And the newcomers are beside the portal back
    And an alert has arrived that points at the newcomers
    When the game runs for 600 ticks
    Then the newcomers attack the colony
    And no errors were logged

  Scenario: FR-020 - elementals do not vanish on their own
    When the "elementals" encounter happens at the home end
    And the game runs for 5000 ticks
    Then the newcomers that were not killed are still there

  Scenario: US5-3 - the longer the portal has been open, the likelier they are
    When I sample 200000 hourly rolls of "elementals" at 0.5 days open and upgrade step 0 as "young"
    And I sample 200000 hourly rolls of "elementals" at 2.5 days open and upgrade step 0 as "old"
    Then the sample "young" is above 0
    And the sample "old" is larger than the sample "young"
    And the odds of "elementals" at 2.5 days open are higher than at 0.5 days open

  Scenario: US5-4 - a new colony gets a single lesser elemental, a rich one a stronger attack
    Then the elementals chosen for 35 threat points are a single lesser one
    And the elementals chosen for 6000 threat points are stronger than those for 35 threat points

  Scenario: US5-4 - the small test colony meets a single lesser elemental
    When the "elementals" encounter happens at the home end
    Then the newcomers are a single lesser elemental

  Scenario: US5-5 - once the portal closes no more come through, and those here stay and fight
    Given a colonist named "Ana" stands at (112, 100)
    And the "elementals" encounter happens at the home end
    When the portal is closed early
    Then the newcomers that were not killed are still there
    When the encounter clock runs for 240 hours
    Then nothing more has come through
    When the game runs for 600 ticks
    Then the newcomers attack the colony
    And no errors were logged

  Scenario: US5-6 SC-005 - with elementals switched off in the options they never come
    Given the "elementals" encounter is switched off in the options
    When I sample 200000 hourly rolls of "elementals" at 2.5 days open and upgrade step 0 as "off"
    Then the sample "off" is 0
    When the encounter clock runs for 240 hours
    Then nothing has come through

  Scenario: FR-018 - the encounter clock can bring elementals by itself
    When the encounter clock runs for 1000 hours
    Then something has come through
    And every two encounters were at least an hour apart

  Scenario: SC-002 - save and load with elementals about
    Given a colonist named "Ana" stands at (94, 100)
    And everyone in "Ana" is placed 15 cells from the portal back
    And the "elementals" encounter happens at the far end
    When I save and reload the game
    And the game runs for 600 ticks
    Then the newcomers that were not killed are still there
    And no errors were logged

  # on hold: Combat Extended, owner 2026-12-25
  @ce @wip
  Scenario: US5-7 - with Combat Extended elementals can hurt and be hurt
    Then mod "CETeam.CombatExtended" is loaded
    Given a colonist named "Ana" stands at (106, 100)
    And "Ana" is armed with a rifle and ammunition
    When the "elementals" encounter happens at the home end
    And the game runs until an elemental has been hurt by "Ana", at most 6000 ticks
    And the game runs until an elemental has hurt "Ana", at most 6000 ticks
    Then no errors were logged
