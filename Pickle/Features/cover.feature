Feature: Aether Portal - Workshop cover pictures
  Clean close-ups of a tidy colony scene, for the collage on the Steam Workshop cover. Run with
  -Filter @cover. No interface is drawn, and the camera goes closer than the player can zoom.

  The altar's middle is drawn at (100.5, 100.5). At step 3 its crystals reach from about z 98.2 to
  103.4, so cover-hero can be cropped to 3:1 around the middle of the picture.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready
    And it is a clear midday at home

  @cover
  Scenario: Cover - the altar open at upgrade step 3, with colonists around it
    Given a fully charged portal altar stands at (100, 100)
    And the altar is set to upgrade step 3
    And a tiled stage from (86, 91) to (115, 108) with a stone wall along row 103
    And a burning torch stands at (96, 99)
    And a burning torch stands at (104, 99)
    And a burning torch stands at (96, 102)
    And a burning torch stands at (104, 102)
    And a pot of roses stands at (94, 102)
    And a pot of roses stands at (106, 102)
    And the portal is opened
    When the game runs for 60 ticks
    And a colonist named "Ana" stands at (95, 100)
    And a colonist named "Ben" stands at (105, 100)
    And a colonist named "Cal" stands at (103, 99)
    And "Ana" turns to the east
    And "Ben" turns to the west
    And "Cal" turns to the west
    And I frame the home side on (100.5, 100.8) at camera size 5.0
    Then the altar is at upgrade step 3
    And I take a screenshot "cover-hero"

  @cover
  Scenario: Cover - the portal back on the far side, on grass, with two colonists
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And the ground around the portal back is grass
    When it is a clear midday on the far side
    And the game runs for 60 ticks
    # The grass is laid again in case anything wandered in while the game ran.
    And the ground around the portal back is grass
    And "Ana" and "Ben" stand beside the portal back
    And I frame the portal back at camera size 3.0
    Then I take a screenshot "cover-puddle"

  @cover
  Scenario: Cover - a cloaked ghost with loot beside an uncloaked ghost
    Given a fully charged portal altar stands at (100, 100)
    And a tiled stage from (112, 94) to (129, 106) with a stone wall along row 102
    And a burning torch stands at (118, 101)
    And a burning torch stands at (122, 101)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (119, 100)
    And a ghost thief "Hiss" stands at (121, 100)
    And the ghost "Boo" is given 75 "Gold" as loot
    And the ghost "Boo" is held where it is
    And the ghost "Hiss" is held where it is
    And the cloak of "Hiss" is broken
    And the ghost "Boo" faces south
    And the ghost "Hiss" faces south
    When the game runs for 60 ticks
    And I frame the home side on (120.5, 100.8) at camera size 1.9
    Then I take a screenshot "cover-ghost"

  @cover
  Scenario Outline: Cover - the open altar showing the surprise <name>
    Given a fully charged portal altar stands at (100, 100)
    And a tiled stage from (86, 91) to (115, 108) with a stone wall along row 103
    And a burning torch stands at (97, 99)
    And a burning torch stands at (103, 99)
    And a burning torch stands at (97, 102)
    And a burning torch stands at (103, 102)
    And the portal is opened
    And the open portal is changed to the surprise "<name>"
    When the game runs for 60 ticks
    And I frame the home side on (100.5, 100.7) at camera size 2.8
    Then the altar shows the surprise "<name>"
    And I take a screenshot "cover-<file>"

    Examples:
      | name  | file  |
      | Eye   | eye   |
      | Earth | earth |
