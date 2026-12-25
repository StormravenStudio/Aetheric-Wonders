@probe
Feature: PROBE - temporary, charging measured again on base mod 1.7.2.121, to be deleted afterwards
  Writes to Player.log with the prefix [AWProbe]; the RESULT line of each scenario is the summary.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And an opened portal altar stands at (100, 100)

  @probeB @timeout:3600
  Scenario: PROBE B1 - a reservoir worked by hand
    Given the probe puts a reservoir holding 0 units beside the altar
    When the probe measures "B1 reservoir by hand" for 0.4 days at exact speed

  @probeB @timeout:3600
  Scenario: PROBE B2 - a stocked reservoir left alone
    Given the probe puts a reservoir holding 150 units beside the altar
    When the probe measures "B2 reservoir 150" for 0.5 days at exact speed

  @probeB @timeout:3600
  Scenario: PROBE B3 - one new mage
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is a mage with full mana
    And "Ana" does only the work "TM_Magic"
    When the probe measures "B3 basic mage" for 2 days at exact speed

  @probeB @timeout:3600
  Scenario: PROBE B4 - one experienced mage
    Given a colonist named "Ana" stands at (97, 100)
    And "Ana" is an experienced mage with full mana
    And "Ana" does only the work "TM_Magic"
    When the probe measures "B4 experienced mage" for 2.6 days at exact speed

  @probeB @timeout:3600
  Scenario Outline: PROBE B5 - a <tier> pump
    Given the probe joins a <tier> pump to the altar with conduits
    When the probe measures "B5 <tier>" for 1 days at exact speed

    Examples:
      | tier      |
      | Medieval  |
      | Neolithic |
