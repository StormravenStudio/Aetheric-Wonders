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
