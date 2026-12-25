Feature: US8 - Set it to taste
  Spec 001 (specs/001-aether-portal/spec.md), User Story 8. Needs phases 3 to 10 of tasks.md.
  Mod options outlive a loaded save, so "the test colony is ready" puts them back to their defaults
  at the start of every scenario in every file.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And an opened portal altar stands at (100, 100)

  Scenario: US8-1 - the options have the cooldown, the time open and a switch for each encounter, with their defaults
    When I open the mod options
    Then the mod options show the cooldown at 5 days
    And the mod options show the time open at 3 days
    And the mod options show the "elementals" switch on
    And the mod options show the "ghost thieves" switch on
    And no errors were logged

  # A pump's output changes from one stretch of time to the next, so "the same flow" is given as the
  # same amount of aether through the pipes. US4 covers the real pumps.
  Scenario: US8-2 - with the cooldown halved, the same flow charges in about half the time
    Given the cooldown option is set to 10 days
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "long cooldown"
    Given the cooldown option is set to 5 days
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "half cooldown"
    Then the rise "half cooldown" is about 2 times the rise "long cooldown"

  Scenario: US8-3 - a changed time open applies to the next portal, and an open one keeps its own
    Given the altar's progress is set to 100 percent
    And the portal is opened
    When the time open option is set to 6 days
    Then the portal has between 2.95 and 3 days left
    When the portal is closed early
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the portal has between 5.95 and 6 days left
    And no errors were logged

  Scenario: US8-4 - changed options are written to disk and read back
    Given the cooldown option is set to 8 days
    And the time open option is set to 2 days
    And the "ghost thieves" encounter is switched off in the options
    When the mod options are saved and read back from disk
    Then the cooldown option is 8 days
    And the time open option is 2 days
    And the "ghost thieves" encounter is off in the options
    And the "elementals" encounter is on in the options

  Scenario: US8-4 - the options offer a way back to the defaults
    Given the cooldown option is set to 8 days
    And the time open option is set to 2 days
    And the "ghost thieves" encounter is switched off in the options
    And I open the mod options
    When I press the back to defaults button in the mod options
    Then the cooldown option is 5 days
    And the time open option is 3 days
    And the "ghost thieves" encounter is on in the options
    And no errors were logged

  # --- charge from pumps and pipes: US8-5, US8-6, FR-026 ---------------------------------------------------

  Scenario: US8-5 - the charge from pumps and pipes is 100 percent by default
    When I open the mod options
    Then the mod options show the charge from pumps and pipes at 100 percent
    And the mod options offer the charge from pumps and pipes from 10 to 500 percent
    And no errors were logged

  Scenario: US8-5 - the same aether through the pipes raises the charge half or twice as much
    Given the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "default"
    Given the charge from pumps and pipes option is set to 50 percent
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "halved"
    Given the charge from pumps and pipes option is set to 200 percent
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "doubled"
    Then the rise "default" is about 2 times the rise "halved"
    And the rise "doubled" is about 2 times the rise "default"
    And no errors were logged

  # A new altar for each estimate, so that neither counts the aether that came in for the one before.
  Scenario Outline: US8-5 - the time left follows the charge from pumps and pipes
    Given the altar's progress is set to 0 percent
    When 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's time-left estimate as "default"
    Given an opened portal altar stands at (100, 100)
    And the charge from pumps and pipes option is set to <percent> percent
    And the altar's progress is set to 0 percent
    When 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's time-left estimate as "changed"
    Then the estimate "changed" is about <times> times the estimate "default"
    And the altar's inspect text shows the charge and the time left at the present flow

    Examples:
      | percent | times |
      | 50      | 2.0   |
      | 200     | 0.5   |

  Scenario: FR-026 - the charge from pumps and pipes works on top of the cooldown option
    Given the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "defaults"
    # Twice as much to fill, and every unit from the pipes counting twice.
    Given the cooldown option is set to 10 days
    And the charge from pumps and pipes option is set to 200 percent
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "both doubled"
    Then the rise "both doubled" is about 1 times the rise "defaults"

  # "a new" altar is on its first opening, "an opened" one is charging. 500 percent, so that an option
  # that wrongly reached the colonists would show far outside the 15 percent allowed.
  Scenario Outline: US8-6 - a mage goes as fast as before on <altar> altar
    Given <altar> portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 1500 ticks
    And I record the altar's rise as "default"
    And everyone in "Ana" is interrupted and drafted
    Given the charge from pumps and pipes option is set to 500 percent
    And "Ana" is a mage with full mana
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 1500 ticks
    And I record the altar's rise as "changed"
    Then the rise "changed" is within 15 percent of the rise "default"
    And no errors were logged

    Examples:
      | altar     |
      | an opened |
      | a new     |

  @royalty
  Scenario Outline: US8-6 - a psycaster goes as fast as before on <altar> altar
    Given <altar> portal altar stands at (100, 100)
    And a colonist named "Cal" stands at (97, 100)
    And "Cal" is a psycaster with no meditation focus type
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And everyone in "Cal" is ordered to meditate at the altar
    And the game runs for 2500 ticks
    And I record the altar's rise as "default"
    And everyone in "Cal" is interrupted and drafted
    Given the charge from pumps and pipes option is set to 500 percent
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And everyone in "Cal" is ordered to meditate at the altar
    And the game runs for 2500 ticks
    And I record the altar's rise as "changed"
    Then the rise "changed" is within 15 percent of the rise "default"
    And no errors were logged

    Examples:
      | altar     |
      | an opened |
      | a new     |

  Scenario: US8-4 FR-026 - a changed charge from pumps and pipes is written to disk and read back
    Given the charge from pumps and pipes option is set to 40 percent
    When the mod options are saved and read back from disk
    Then the charge from pumps and pipes option is 40 percent

  Scenario: US8-4 FR-026 - back to defaults puts the charge from pumps and pipes at 100 percent
    Given the charge from pumps and pipes option is set to 250 percent
    And I open the mod options
    When I press the back to defaults button in the mod options
    Then the charge from pumps and pipes option is 100 percent
    And no errors were logged
