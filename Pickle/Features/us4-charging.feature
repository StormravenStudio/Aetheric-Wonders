Feature: US4 - Charge it with the colony's aether
  Spec 001 (specs/001-aether-portal/spec.md), User Story 4. Needs phases 3 to 6 of tasks.md and
  nothing later.

  "the altar's progress" on an opened altar is its charge, as a percentage of a full charge.
  Balance numbers are tunable, so most checks compare rises with each other. The numbers that
  the spec fixes are the 3 to 5 days a pump takes when no flow step is skipped (SC-003) and the
  20 percent that mages keep.
  A day is 60000 ticks. Scenarios tagged @slow run for game days.
  The pumps here skip no flow steps (the step code sees to that). Their output still changes from
  day to day: with the base mod's 1.7.2.121, one pump gave 895 to 976 units in the days measured,
  never less than the 800 that are pure mana, against a full charge of 3,400 (spec.md,
  Clarifications, "the base mod was updated").
  The timeout tags allow for a game that runs only 100 ticks a second.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And an opened portal altar stands at (100, 100)

  # --- pumps: US4-1 to US4-4, SC-003 ---------------------------------------------------------------------

  @us4short
  Scenario: US4-1 - an altar joined by conduits to a working pump charges
    Given 1 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 5000 ticks
    Then the altar's progress has risen
    And the altar reports the state "charging"
    And no errors were logged

  # A single day swings more than a whole charge does, so these limits are wider than the 3 to 5
  # days of the spec, which the next scenario checks. The lower one is the pure mana a pump always
  # gives (23.5 percent). The upper one is just over the three days' pace; the days measured were
  # 26 to 29 percent.
  @slow @timeout:900 @us4longa
  Scenario: US4-2 - one day of one pump fills about a quarter to a third of the altar
    Given 1 aether pumps are joined to the altar by conduits
    And the altar's progress is set to 0 percent
    When the game runs for 60000 ticks
    Then the altar's progress is between 23 and 34 percent

  @slow @timeout:4500 @us4longa
  Scenario: US4-2 SC-003 - with no flow step skipped, one pump fills the altar in 3 to 5 days
    Given 1 aether pumps are joined to the altar by conduits
    And the altar's progress is set to 0 percent
    When the game runs until the altar is full, at most 6 days
    Then filling the altar took between 3 and 5 days
    And the altar reports the state "ready"
    And no errors were logged

  @slow @timeout:1800 @us4longa
  Scenario: US4-3 SC-003 - twice the flow charges measurably faster
    Given 1 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 60000 ticks
    And I record the altar's rise as "one pump"
    Given the altar's progress is set to 0 percent
    And 2 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 60000 ticks
    And I record the altar's rise as "two pumps"
    Then the rise "two pumps" is at least 1.4 times the rise "one pump"

  # The reservoir's 150 units are about what the pump gives in the same 10,000 ticks, so together
  # they give nearly twice as much. "Larger" alone could pass on the pump's own swing.
  @slow @timeout:900 @us4short
  Scenario: US4-3 - a stocked reservoir on the conduits charges faster than the pump alone
    Given 1 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 10000 ticks
    And I record the altar's rise as "pump"
    Given the altar's progress is set to 0 percent
    And a stocked aether reservoir hangs on the same conduits
    When I note the altar's progress
    And the game runs for 10000 ticks
    And I record the altar's rise as "pump and reservoir"
    Then the rise "pump and reservoir" is at least 1.4 times the rise "pump"

  # The charge is set before each estimate, so that only more flow can make the second one shorter:
  # 80 percent is left at the first and all of it at the second.
  @timeout:900 @us4longa
  Scenario: US4-4 - a charging altar shows its charge and the time left, shorter with more flow
    Given 1 aether pumps are joined to the altar by conduits
    When the game runs for 5000 ticks
    Then the altar's inspect text shows the charge and the time left at the present flow
    Given the altar's progress is set to 20 percent
    When I record the altar's time-left estimate as "one pump"
    Given 3 aether pumps are joined to the altar by conduits
    # Half a day: in a whole one, three pumps can fill the altar, and then there is no estimate.
    When the game runs for 30000 ticks
    Given the altar's progress is set to 0 percent
    When I record the altar's time-left estimate as "three pumps"
    Then the estimate "three pumps" is shorter than the estimate "one pump"

  # --- US4-5 to US4-9 ------------------------------------------------------------------------------------

  @us4short
  Scenario: US4-5 - with nothing coming in the altar says so, names the ways to charge it and keeps its charge
    Given the altar's progress is set to 40 percent
    Then the altar reports the state "nothing charging"
    And the altar's inspect text names the ways to charge it
    When I note the altar's progress
    And the game runs for 10000 ticks
    Then the altar's progress is unchanged

  @us4short
  Scenario Outline: US4-6 - every kind of aether charges the altar equally well
    When I note the altar's progress
    And 100 units of pure aether arrive at the altar through the pipes
    And I record the altar's rise as "pure"
    Given the altar's progress is set to 0 percent
    When I note the altar's progress
    And 100 units of <kind> aether arrive at the altar through the pipes
    And I record the altar's rise as "other"
    Then the rise "other" is about 1 times the rise "pure"

    Examples:
      | kind     |
      | necrotic |
      | wild     |
      | anima    |
      | void     |

  @us4short
  Scenario: US4-7 - an open portal's altar does not charge, and charges again once it has closed
    Given 1 aether pumps are joined to the altar by conduits
    And the altar's progress is set to 100 percent
    And the portal is opened
    When I note the altar's progress
    And the game runs for 5000 ticks
    Then the altar's progress is unchanged
    When the portal is closed early
    And I note the altar's progress
    And the game runs for 5000 ticks
    Then the altar's progress has risen

  @us4short
  Scenario: US4-8 - with aether switched off a closed altar cannot charge or open, and says why
    Given 1 aether pumps are joined to the altar by conduits
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    And the altar's progress is set to 100 percent
    And the base mod's aether system is switched off
    Then the altar reports the state "unavailable"
    And the portal cannot be switched on, and the altar says why
    When the altar's progress is set to 40 percent
    And I note the altar's progress
    And the game runs for 5000 ticks
    Then the altar's progress is unchanged
    When the base mod's aether system is switched on
    And the game runs for 5000 ticks
    Then the altar's progress has risen
    And no errors were logged

  @us4short
  Scenario: US4-8 - an open portal keeps its normal time and stays usable when aether is switched off
    Given a colonist named "Ana" stands at (94, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    And I note the time left
    When the base mod's aether system is switched off
    Then the portal is open
    And the time left is the noted one
    When I send "Ana" through to the far side and wait until they arrive
    And I send "Ana" back home and wait until they arrive
    Then everyone in "Ana" is on the home side
    And no errors were logged

  @us4short
  Scenario: US4-9 - a full altar takes no more and the aether goes to other buildings
    Given 1 aether pumps are joined to the altar by conduits
    And an empty aether reservoir hangs on the same conduits
    And the altar's progress is set to 100 percent
    Then the altar asks the pipes for no more aether
    When the game runs for 5000 ticks
    Then the reservoir on the conduits has gained aether
    And the altar's progress is between 100 and 100 percent

  # --- mages: US4-10 to US4-12, US4-16 ----------------------------------------------------------------------

  @us4short
  Scenario: US4-10 - a free mage with full mana goes to the altar by themselves and channels
    Given a colonist named "Ana" stands at (85, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When I note the altar's progress
    And the game runs until "Ana" is channelling, at most 3000 ticks
    And the game runs for 1200 ticks
    Then the altar's progress has risen
    And the mana of "Ana" is between 0 and 95 percent
    And no errors were logged

  @slow @timeout:600 @us4short
  Scenario: US4-11 - a mage stops at the 20 percent they keep and waits for full mana before channelling again
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When the game runs until "Ana" is channelling, at most 3000 ticks
    And the game runs until "Ana" is not channelling, at most 9000 ticks
    Then the mana of "Ana" is between 18 and 24 percent
    Given the mana of "Ana" is set to 90 percent
    When I note the altar's progress
    And the game runs for 2500 ticks
    Then "Ana" is not channelling
    And the altar's progress is unchanged
    Given "Ana" is a mage with full mana
    When the game runs until "Ana" is channelling, at most 3000 ticks
    Then "Ana" is channelling

  @slow @timeout:600 @us4short
  Scenario: US4-12 - mages follow the share set at the altar
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    And the share that mages keep at the altar is set to 60 percent
    When the game runs until "Ana" is channelling, at most 3000 ticks
    And the game runs until "Ana" is not channelling, at most 9000 ticks
    Then the mana of "Ana" is between 58 and 64 percent
    When I save and reload the game
    Then the share that mages keep at the altar is 60 percent

  @us4short
  Scenario: US4-12 - with mage charging switched off at the altar, mages leave it alone
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    And mage charging is switched off at the altar
    When I note the altar's progress
    And the game runs for 3000 ticks
    Then "Ana" is not channelling
    And the altar's progress is unchanged
    When I save and reload the game
    Then mage charging is off at the altar

  @us4short
  Scenario: US4-16 - with a full altar, free mages spend no mana on it
    Given the altar's progress is set to 100 percent
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When the game runs for 3000 ticks
    Then "Ana" is not channelling
    And the mana of "Ana" is between 98 and 100 percent

  @us4short
  Scenario: US4-16 - with an open portal, free mages spend no mana on it
    Given the altar's progress is set to 100 percent
    And the portal is opened
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When the game runs for 3000 ticks
    Then "Ana" is not channelling
    And the mana of "Ana" is between 98 and 100 percent

  # --- the first opening is not done by pipes ------------------------------------------------------------------

  @us4short
  Scenario: FR-003 - pipes do not help with the first opening
    Given a new portal altar stands at (100, 100)
    And 2 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 5000 ticks
    Then the altar's progress is unchanged

  # --- psycasters and everything together: US4-13 and US4-14 -----------------------------------------------

  @royalty @us4short
  Scenario: US4-13 - a psycaster ordered to meditate at an opened altar charges it
    Given a colonist named "Cal" stands at (97, 100)
    And "Cal" is a psycaster with no meditation focus type
    When I note the altar's progress
    And everyone in "Cal" is ordered to meditate at the altar
    And the game runs for 2500 ticks
    Then the altar's progress has risen
    And no errors were logged

  @royalty @us4short
  Scenario: US4-13 - a psycaster meditating by the altar of their own accord charges it too
    Given a colonist named "Cal" stands at (97, 100)
    And "Cal" is a psycaster with the usual meditation focus
    When I note the altar's progress
    And "Cal" starts the game's own meditation 3 cells from the altar
    And the game runs for 2500 ticks
    Then the altar's progress has risen

  # Two pumps, so that their part is about a quarter of the sum: with one it is hardly more than the
  # 15 percent that "about" allows, and a sum that lost the pumps could pass.
  @slow @timeout:600 @us4short
  Scenario: US4-14 - what a mage and pumps give adds up
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And 2 aether pumps are joined to the altar by conduits
    And mage charging is switched off at the altar
    When I note the altar's progress
    And the game runs for 3000 ticks
    And I record the altar's rise as "pump"
    Given the conduits are removed
    And mage charging is switched on at the altar
    And "Ana" is a mage with full mana
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 3000 ticks
    And I record the altar's rise as "mage"
    Given 2 aether pumps are joined to the altar by conduits
    And "Ana" is a mage with full mana
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 3000 ticks
    And I record the altar's rise as "together"
    Then the rise "together" is about the rises "pump" and "mage" added up

  # --- by hand only: FR-006, SC-003 ----------------------------------------------------------------------------

  @timeout:900 @us4short
  Scenario: FR-006 - a mage can finish a charge alone
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    And the altar's progress is set to 95 percent
    When the game runs until the altar is full, at most 1 days
    Then the altar reports the state "ready"

  @slow @timeout:4800 @us4longa
  Scenario: SC-003 - one mage alone is slower than one pump
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    And the altar's progress is set to 0 percent
    When I note the altar's progress
    And the game runs for 180000 ticks
    And I record the altar's rise as "mage"
    # Able to fill it: at least 21 percent in 3 days is a full charge in about two weeks or less.
    Then the altar's progress is between 21 and 100 percent
    Given mage charging is switched off at the altar
    And the altar's progress is set to 0 percent
    And 1 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 180000 ticks
    And I record the altar's rise as "pump"
    Then the rise "pump" is larger than the rise "mage"

  # FR-006 says one mage alone, not a new one: a strong mage is slower than a pump too.
  # Whole charges are compared, not a few days: this mage gives one large visit about every 3.8
  # days, the first at once, so a short window counts more visits than their pace gives. A full
  # charge needs the third visit, after about 7.5 to 8 days.
  @slow @timeout:12000 @us4longb
  Scenario: FR-006 - one experienced mage alone is still slower than one pump
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is an experienced mage with full mana
    And "Ana" does only the work "TM_Magic"
    And the altar's progress is set to 0 percent
    When the game runs until the altar is full, at most 12 days
    And I record how long filling the altar took as "experienced mage"
    Given mage charging is switched off at the altar
    And the altar's progress is set to 0 percent
    And 1 aether pumps are joined to the altar by conduits
    When the game runs until the altar is full, at most 6 days
    And I record how long filling the altar took as "pump"
    Then the fill time "experienced mage" is longer than the fill time "pump"

  # Compared over ordinary days (sleeping and eating included), not over one unbroken session.
  @royalty @slow @timeout:4800 @us4longb
  Scenario: FR-006 - one psycaster alone, living ordinary days, is slower than one pump
    Given a colonist named "Cal" stands at (97, 100)
    And "Cal" is a psycaster with the usual meditation focus
    When I note the altar's progress
    And everyone in "Cal" is ordered to meditate at the altar
    And the game runs for 180000 ticks
    And I record the altar's rise as "psycaster"
    Given everyone in "Cal" is interrupted and drafted
    And the altar's progress is set to 0 percent
    And 1 aether pumps are joined to the altar by conduits
    When I note the altar's progress
    And the game runs for 180000 ticks
    And I record the altar's rise as "pump"
    Then the rise "pump" is larger than the rise "psycaster"

  # --- US4-15: a reservoir beside the altar -------------------------------------------------------------------

  @us4short
  Scenario: US4-15 - with Mana storage, a stocked reservoir right beside the altar charges it without conduits
    Given the research "TM_ManaStorage" is finished
    And the research "TM_AetherEngineering" is not finished
    And a stocked aether reservoir stands right beside the altar
    When I note the altar's progress
    And the game runs for 5000 ticks
    Then the altar's progress has risen
    And no errors were logged

  # 1,500 of 3,400 units is about 44 percent, emptied in about 30,000 ticks at full rate; the wait has
  # room to spare.
  @slow @timeout:900 @us4short
  Scenario: US4-15 - a full reservoir beside the altar gives a large part of a charge but not all of it
    Given the research "TM_ManaStorage" is finished
    And the altar's progress is set to 0 percent
    And a full aether reservoir stands right beside the altar
    When the game runs for 45000 ticks
    Then the altar's progress is between 35 and 48 percent
    And no errors were logged

  # --- FR-029: the base mod changed under us ------------------------------------------------------------------

  @fr029 @us4short
  Scenario: FR-029 - if the whole link to the base mod is lost, the altar says so and an open trip can still finish
    Given a colonist named "Ana" stands at (94, 100)
    And the altar's progress is set to 100 percent
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    When the link to the base mod is treated as broken
    Then the portal is open
    When I send "Ana" back home and wait until they arrive
    Then everyone in "Ana" is on the home side
    When the portal is closed early
    Then the altar reports the state "unavailable"
    And the altar's inspect text names what is not working
    And no errors were logged
