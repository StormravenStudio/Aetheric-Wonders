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

  # --- the ghosts' options: US8-11 to US8-14 (changes C11, phase 13) ----------------------------------------

  @phase13 @c11
  Scenario: US8-11 - under ghost thieves there is a number for each wealth step and a range for what one ghost takes
    When I open the mod options
    Then the mod options show 2 ghosts from a colony wealth of 0
    And the mod options show 3 ghosts from a colony wealth of 50000
    And the mod options show 5 ghosts from a colony wealth of 150000
    And the mod options show 6 ghosts from a colony wealth of 300000
    And the mod options show 8 ghosts from a colony wealth of 500000
    And the mod options show what one ghost takes as 300 to 700 silver
    And the mod options offer each number of ghosts from 1 to 20
    And the mod options offer what one ghost takes from 50 to 5000 silver
    And no errors were logged

  @phase13 @c11
  Scenario: US8-11 - with ghost thieves switched off their options are not shown
    Given the "ghost thieves" encounter is switched off in the options
    When I open the mod options
    Then the mod options show no ghost numbers and no loot range
    And no errors were logged

  @phase13 @c11
  Scenario: US8-11 FR-026 - the lowest value one ghost takes can't pass the highest
    Given I open the mod options
    When I set the lowest value one ghost takes to 900 silver in the mod options
    Then the lowest value one ghost takes is not above the highest
    And no errors were logged

  @phase13 @c11
  Scenario Outline: US8-12 - with 10 ghosts set for the 150,000 step, <count> come at a wealth of <wealth>
    Given the number of ghosts from a colony wealth of 150000 is set to 10
    And 200 "Silver" are stored at (112, 100)
    And the colony's wealth is taken to be <wealth>
    And the altar's progress is set to 100 percent
    And the portal is opened
    When the "ghost thieves" encounter happens at the home end
    Then <count> newcomers have come through
    And no errors were logged

    Examples:
      | wealth | count |
      | 50000  | 3     |
      | 150000 | 10    |
      | 299999 | 10    |
      | 300000 | 6     |

  @phase13 @c11
  Scenario: US8-13 - a changed range applies to ghosts that come next, and those already here keep their value
    Given the altar's progress is set to 100 percent
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a single stack of 10000 "Silver" lies at (125, 100)
    And a ghost thief "Boo" stands at (112, 100)
    And I note the value the ghost "Boo" takes
    When the option for what one ghost takes is set to 1000 to 1000 silver
    Then the value the ghost "Boo" takes is the noted one
    Given a ghost thief "Hiss" stands at (112, 102)
    Then the value the ghost "Hiss" takes is between 1000 and 1000 silver
    When the game runs until the ghost "Hiss" carries loot, at most 3000 ticks
    Then the ghost "Hiss" carries 1000 "Silver"
    And no errors were logged

  @phase13 @c11
  Scenario: US8-14 - the ghosts' options are written to disk and read back
    Given the number of ghosts from a colony wealth of 50000 is set to 7
    And the option for what one ghost takes is set to 100 to 2000 silver
    When the mod options are saved and read back from disk
    Then the number of ghosts from a colony wealth of 50000 is 7
    And the number of ghosts from a colony wealth of 0 is 2
    And the number of ghosts from a colony wealth of 500000 is 8
    And what one ghost takes is 100 to 2000 silver in the options

  @phase13 @c11
  Scenario: US8-14 - back to defaults resets the ghosts' options too
    Given the number of ghosts from a colony wealth of 0 is set to 20
    And the number of ghosts from a colony wealth of 500000 is set to 1
    And the option for what one ghost takes is set to 50 to 5000 silver
    And I open the mod options
    When I press the back to defaults button in the mod options
    Then the number of ghosts from a colony wealth of 0 is 2
    And the number of ghosts from a colony wealth of 500000 is 8
    And what one ghost takes is 300 to 700 silver in the options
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

  # --- measured pump strength: US8-7 to US8-10, FR-026a ----------------------------------------------------
  # Measuring takes about a day of pump running, so these hand samples straight to the meter. Only the
  # last scenario runs a real pump. A standard pump's baseline is 0.2 a step (data-model.md), so
  # samples of 0.5 are a pump at 250 percent. The meter counts from 3,000 samples.

  Scenario: US8-7 - with no pump measured, the options say so and suggest nothing
    When I open the mod options
    Then the mod options read "No pump measured yet"
    And the mod options suggest no setting
    And the mod options show the charge from pumps and pipes at 100 percent
    And no errors were logged

  Scenario: US8-7 FR-026a - too few samples count as not measured
    Given the pump meter records 2999 samples of 0.5 from "TM_AetherPump"
    When I open the mod options
    Then the mod options read "No pump measured yet"
    And the mod options suggest no setting
    Given the pump meter records 1 samples of 0.5 from "TM_AetherPump"
    When I open the mod options
    Then the mod options read a strength of 250 percent and suggest 40 percent

  Scenario: US8-8 - a pump at 250 percent gets 40 percent suggested, and the slider does not move
    Given the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    When I open the mod options
    Then the mod options read a strength of 250 percent and suggest 40 percent
    And the mod options show the charge from pumps and pipes at 100 percent
    And the charge from pumps and pipes option is 100 percent
    And no errors were logged

  Scenario: US8-9 - "Use suggested" sets the slider to the suggested value
    Given the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    And I open the mod options
    When I press the use suggested button in the mod options
    Then the charge from pumps and pipes option is 40 percent
    And the mod options show the charge from pumps and pipes at 40 percent
    And the mod options read a strength of 250 percent and suggest 40 percent
    And no errors were logged

  Scenario Outline: US8-10 - with the slider at <percent> percent, the strength and suggestion are the same
    Given the charge from pumps and pipes option is set to <percent> percent
    And the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    When I open the mod options
    Then the mod options read a strength of 250 percent and suggest 40 percent
    And the charge from pumps and pipes option is <percent> percent

    Examples:
      | percent |
      | 40      |
      | 200     |

  # 4.0 a step is 2000 percent (5 would be suggested); 0.02 is 10 percent (1000 would be suggested).
  Scenario Outline: FR-026a - the suggestion stays within the slider's range, at <suggested> percent
    Given the pump meter records 4000 samples of <sample> from "TM_AetherPump"
    And I open the mod options
    Then the mod options read a strength of <strength> percent and suggest <suggested> percent
    When I press the use suggested button in the mod options
    Then the charge from pumps and pipes option is <suggested> percent

    Examples:
      | sample | strength | suggested |
      | 4.0    | 2000     | 10        |
      | 0.02   | 10       | 500       |

  # Thin air is under 0.3 density. Each lot is as big as all the meter keeps, so one that was counted
  # would show, or would push the good samples out.
  Scenario: FR-026a - steps that moved nothing, thin air and a pump that is off are not counted
    Given the pump meter records 4000 samples of 0 from "TM_AetherPump"
    And the pump meter records 4000 samples of 0.1 from "TM_AetherPump" in air of density 0.2
    And the pump meter records 4000 samples of 0.1 from "TM_AetherPump" while it is switched off
    When I open the mod options
    Then the mod options read "No pump measured yet"
    And the mod options suggest no setting
    Given the pump meter records 3000 samples of 0.5 from "TM_AetherPump"
    And the pump meter records 4000 samples of 0 from "TM_AetherPump"
    And the pump meter records 4000 samples of 0.1 from "TM_AetherPump" in air of density 0.2
    And the pump meter records 4000 samples of 0.1 from "TM_AetherPump" while it is switched off
    When I open the mod options
    Then the mod options read a strength of 250 percent and suggest 40 percent

  # The Neolithic pump's baseline is 0.1375. Judged by the standard one it would read 69 percent.
  # With a standard pump at 250 percent the average is 175 percent, so 57 percent is suggested.
  Scenario: FR-026a - each pump type is compared with its own baseline
    Given the pump meter records 4000 samples of 0.1375 from "TM_AetherPump_Neolithic"
    When I open the mod options
    Then the mod options read a strength of 100 percent and suggest 100 percent
    Given the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    When I open the mod options
    Then the mod options read a strength of 175 percent and suggest 57 percent

  Scenario: FR-026a - the measure is not saved, so a loaded game starts again
    Given the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    When the save "aw-colony" is loaded
    And the test colony is ready
    And I open the mod options
    Then the mod options read "No pump measured yet"
    And the mod options suggest no setting

  Scenario: FR-026a - with no readout from the base mod, nothing is suggested and the slider stays
    Given the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    When the link to the base mod is treated as broken
    And I open the mod options
    Then the mod options suggest no setting
    And the mod options show the charge from pumps and pipes at 100 percent
    And the mod options offer the charge from pumps and pipes from 10 to 500 percent

  # The one real run. 30,000 ticks can give 2,000 samples at most, 60,000 give 4,000. The reservoir
  # empties into the same pipes several times faster than a pump works, so counting it would show.
  # The slider is at 40 percent, which must not reach the measure. The last check is for the pump as
  # the base mod has it now: if the base mod changes its flow, this is the number that moves.
  @slow @timeout:900
  Scenario: US8-8 US8-10 - a real pump is measured in about a day, leaving the reservoir out
    Given the charge from pumps and pipes option is set to 40 percent
    And the altar's progress is set to 0 percent
    And 1 aether pumps are joined to the altar by conduits
    And a full aether reservoir hangs on the same conduits and is kept full
    When the game runs for 30000 ticks
    And I open the mod options
    Then the mod options read "No pump measured yet"
    And I close all dialogs
    When the game runs for 30000 ticks
    And I open the mod options
    Then the mod options read a strength of 100 percent and suggest 100 percent
    And the charge from pumps and pipes option is 40 percent
    And no errors were logged
