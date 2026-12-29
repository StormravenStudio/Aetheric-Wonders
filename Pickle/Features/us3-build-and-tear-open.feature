Feature: US3 - Build the altar and tear the portal open
  Spec 001 (specs/001-aether-portal/spec.md), User Story 3. Needs phases 3 to 5 of tasks.md and
  nothing later.

  "the altar's progress" is the bar the altar is filling now: the first opening on a new altar, the
  charge on an opened one. It is always given as a percentage of that bar.

  Mages work on the first opening by themselves too, under the same rules and the same switch as
  when they charge the altar.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready

  # --- US3-1 and US3-9: research and cost -----------------------------------------------------------

  Scenario: US3-1 - without Magic Circle the altar is not available, with it it is, without Aether engineering
    Given the research "TM_MagicCircle" is not finished
    And the research "TM_AetherEngineering" is not finished
    Then the portal altar cannot be built from the Architect menu
    When the research "TM_MagicCircle" is finished
    Then the portal altar can be built from the Architect menu
    And the portal altar is listed with the base mod's buildings
    And no errors were logged

  Scenario: FR-001 - the altar needs no later research than Magic Circle
    Then the only research the portal altar asks for is "TM_MagicCircle"

  Scenario: US3-9 FR-001 - the altar costs stone, other materials and work, and nothing Industrial
    Then the portal altar costs stone, at least one other material and building work
    And nothing in the portal altar's cost needs Industrial research or later to make

  # Session 2026-12-28 (first playtest): the number the player reads on the build card, not ticks.
  @phase12
  Scenario: US3-9 T073 - the altar's build card shows 2500 work when built of granite
    Then the portal altar's build card shows 2500 work when built of granite

  # --- US3-2: a new altar ---------------------------------------------------------------------------

  Scenario: US3-2 - a new altar says it has not been opened, what it needs and how far along that is
    Given a new portal altar stands at (100, 100)
    Then the altar reports the state "not opened"
    And the altar's inspect text says what the first opening needs and how far along it is
    And the altar's progress is between 0 and 0 percent
    And the portal cannot be switched on, and the altar says why

  # --- US3-3, US3-4, US3-5: who can channel ------------------------------------------------------------

  Scenario: US3-3 - a mage channelling raises the progress, and two are faster than one
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And a colonist named "Ben" stands at (103, 100)
    And "Ana" is a mage with full mana
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 1500 ticks
    Then the altar's progress has risen
    When I record the altar's rise as "one mage"
    # Ben only becomes a mage now, so that he did not join in by himself during the first measurement.
    Given "Ana" is a mage with full mana
    And "Ben" is a mage with full mana
    When I note the altar's progress
    And everyone in "Ana, Ben" is ordered to channel at the altar
    And the game runs for 1500 ticks
    And I record the altar's rise as "two mages"
    Then the rise "two mages" is larger than the rise "one mage"
    And no errors were logged

  Scenario: US3-3 - a free mage with full mana goes to a new altar by themselves, and stops at the share they keep
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (85, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When I note the altar's progress
    And the game runs until "Ana" is channelling, at most 3000 ticks
    And the game runs until "Ana" is not channelling, at most 9000 ticks
    Then the altar's progress has risen
    And the mana of "Ana" is between 18 and 24 percent
    And no errors were logged

  Scenario: US3-3 - a mage who is not full of mana does not start on the first opening by themselves
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And the mana of "Ana" is set to 90 percent
    And "Ana" does only the work "TM_Magic"
    When I note the altar's progress
    And the game runs for 2500 ticks
    Then "Ana" is not channelling
    And the altar's progress is unchanged

  Scenario: US3-3 - with mage charging switched off, mages leave a new altar alone by themselves
    Given a new portal altar stands at (100, 100)
    And mage charging is switched off at the altar
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When I note the altar's progress
    And the game runs for 3000 ticks
    Then "Ana" is not channelling
    And the altar's progress is unchanged

  @royalty
  Scenario Outline: US3-4 - any psycaster can meditate by the altar, whatever their focus types
    Given a new portal altar stands at (100, 100)
    And a colonist named "Cal" stands at (97, 100)
    And "Cal" is a psycaster with <focus>
    When I note the altar's progress
    And everyone in "Cal" is ordered to meditate at the altar
    And the game runs for 1500 ticks
    Then the altar's progress has risen
    And no errors were logged

    Examples:
      | focus                      |
      | no meditation focus type   |
      | the usual meditation focus |

  @royalty
  Scenario: US3-4 - a mage and a psycaster share the work
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And a colonist named "Cal" stands at (103, 100)
    And "Ana" is a mage with full mana
    And "Cal" is a psycaster with no meditation focus type
    And everyone in "Cal" is interrupted and drafted
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 1500 ticks
    And I record the altar's rise as "mage"
    Given "Ana" is a mage with full mana
    When I note the altar's progress
    And everyone in "Ana" is ordered to channel at the altar
    And everyone in "Cal" is ordered to meditate at the altar
    And the game runs for 1500 ticks
    And I record the altar's rise as "both"
    Then the rise "both" is larger than the rise "mage"

  Scenario: US3-5 - a colonist who is neither mage nor psycaster cannot channel, and the game says why
    Given a new portal altar stands at (100, 100)
    And a colonist named "Dee" stands at (97, 100)
    Then the altar refuses to let "Dee" channel, and says why
    When the game runs for 1500 ticks
    Then the altar's progress is between 0 and 0 percent

  # --- US3-6, US3-7: keeping and finishing ----------------------------------------------------------------

  Scenario: US3-6 - progress is kept when the channelling is interrupted and through saving and loading
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And everyone in "Ana" is ordered to channel at the altar
    And the game runs for 1500 ticks
    And I note the altar's progress
    When everyone in "Ana" is interrupted and drafted
    And the game runs for 2500 ticks
    Then the altar's progress is unchanged
    When I save and reload the game
    Then the altar's progress is unchanged
    And the altar reports the state "not opened"
    And no errors were logged

  Scenario: US3-7 - when the progress completes the portal tears open, the player is told, and never again
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And the altar's progress is set to 99 percent
    When everyone in "Ana" is ordered to channel at the altar
    And the game runs until the altar is opened, at most 6000 ticks
    Then the player was told that the portal has torn open
    When I save and reload the game
    Then the altar is opened
    And the altar's progress is set to 100 percent
    When the portal is opened
    And the portal is closed early
    Then the altar is opened
    And the altar reports the state "nothing charging"
    And no errors were logged

  # Decided (research.md R6): the first opening also fills the first charge.
  @r6
  Scenario: R6 - the finished first opening leaves the altar ready for the first trip
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And the altar's progress is set to 99 percent
    When everyone in "Ana" is ordered to channel at the altar
    And the game runs until the altar is opened, at most 6000 ticks
    Then the altar reports the state "ready"

  # --- US3-8: one altar per map --------------------------------------------------------------------------

  Scenario Outline: US3-8 - a second altar on the same map is refused with a reason
    Given a portal altar is <there> at (100, 100)
    Then placing a portal altar at (120, 100) is refused with a reason

    Examples:
      | there       |
      | built       |
      | planned     |
      | half built  |

  # The step loads a temporary copy of the master with every trace of this mod cut out of the save
  # file, which is what a colony looks like that has never had the mod.
  Scenario: Edge - added to an existing save, the altar can be built, opened and used
    When I load a copy of the master test save "aw-colony" with every trace of Aetheric Wonders removed
    And the test colony is ready
    And the research "TM_MagicCircle" is finished
    Then the portal altar can be built from the Architect menu
    Given a new portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And the altar's progress is set to 99 percent
    When everyone in "Ana" is ordered to channel at the altar
    And the game runs until the altar is opened, at most 6000 ticks
    And the altar's progress is set to 100 percent
    And "Ana" is ordered to switch on the portal
    And the game runs until the portal is open, at most 3000 ticks
    And I save and reload the game
    Then the portal is open
    And the master test save "aw-colony" was not changed
    And no errors were logged
