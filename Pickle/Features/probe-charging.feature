@probe
Feature: PROBE - temporary measurements for T036, to be deleted afterwards
  Writes to Player.log with the prefix [AWProbe]; the RESULT line of each scenario is the summary.
  No scenario judges a number: they only fail if something could not be set up.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And an opened portal altar stands at (100, 100)

  # --- one pump (research item 2) --------------------------------------------------------------------

  @timeout:3600
  Scenario: PROBE pump-five-days - one standard pump, every aether step run
    Given the probe joins a standard pump to the altar with conduits
    When the probe measures "standard pump" for 5 days at exact speed

  @timeout:3600
  Scenario: PROBE pump-normal - one standard pump in the game's own loop at normal speed
    Given the probe joins a standard pump to the altar with conduits
    When the probe measures "standard pump, normal" for 0.25 days at normal speed

  @timeout:3600
  Scenario: PROBE pump-topspeed - one standard pump at the fastest speed a player has
    Given the probe joins a standard pump to the altar with conduits
    When the probe measures "standard pump, superfast" for 5 days at superfast speed

  @timeout:3600
  Scenario: PROBE pump-devspeed - one standard pump at the development mode's fastest speed
    Given the probe joins a standard pump to the altar with conduits
    When the probe measures "standard pump, ultrafast" for 1 days at ultrafast speed

  @timeout:3600
  Scenario: PROBE pump-teststeps - one standard pump, fast-forwarded as the US4 tests do it
    Given the probe joins a standard pump to the altar with conduits
    When the probe measures "standard pump, test fast-forward" for 1 days at test speed

  # --- the older pumps ------------------------------------------------------------------------------------

  @timeout:3600
  Scenario: PROBE pump-medieval - one Medieval pump
    Given the probe joins a Medieval pump to the altar with conduits
    When the probe measures "Medieval pump" for 2 days at exact speed

  @timeout:3600
  Scenario: PROBE pump-neolithic - one Neolithic pump
    Given the probe joins a Neolithic pump to the altar with conduits
    When the probe measures "Neolithic pump" for 2 days at exact speed

  # --- a reservoir touching the altar (research item 3) ---------------------------------------------------

  @timeout:3600
  Scenario Outline: PROBE reservoir-<id> - a reservoir alone, holding <units> at the start
    Given the probe puts a reservoir holding <units> units beside the altar
    When the probe measures "reservoir <id>" for 2 days at exact speed

    Examples:
      | id    | units |
      | empty | 0     |
      | full  | 150   |

  @timeout:3600
  Scenario Outline: PROBE leytap-<id> - a reservoir with a ley-tap under <kind> mountain, holding <units> at the start
    Given the probe puts a reservoir holding <units> units beside the altar
    And the probe puts a ley-tap under <kind> mountain beside the reservoir
    When the probe measures "ley-tap <id>" for 3 days at exact speed

    Examples:
      | id           | kind   | units |
      | open-empty   | open   | 0     |
      | open-full    | open   | 150   |
      | cavern-empty | cavern | 0     |
      | cavern-full  | cavern | 150   |

  # --- mages and psycasters (research item 4, FR-006) -----------------------------------------------------

  @probemage @timeout:3600
  Scenario: PROBE mage-basic - one new mage, living ordinary days
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When the probe measures "basic mage" for 3 days at exact speed

  @probemage @timeout:3600
  Scenario: PROBE mage-experienced - one experienced mage, living ordinary days
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    And the probe makes "Ana" an experienced mage
    When the probe measures "experienced mage" for 3 days at exact speed

  @royalty @probemage @timeout:3600
  Scenario: PROBE psycaster - one psycaster, ordered once to meditate, living ordinary days
    Given a colonist named "Cal" stands at (97, 100)
    And "Cal" is a psycaster with the usual meditation focus
    When everyone in "Cal" is ordered to meditate at the altar
    And the probe measures "psycaster" for 2 days at exact speed
