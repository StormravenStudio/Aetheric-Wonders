Feature: Aether Portal - look states
  One scenario per way the feature can look, each ending in named screenshots, for the Lead
  Developer's look check. Run with -Filter @looks. The pictures are the point; the steps before them
  only put the thing in the state. The art starts as placeholders, so run these again after art rounds.
  Each scenario says in a tag which phase of tasks.md it needs (@phase3 to @phase13).

  The altar's centre is at (100, 100). Its crystals reach about 2.5 cells out, so a 10 cell zoom
  fits everything.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready

  # --- the altar in each state, clean and then selected (buttons and inspect text) ------------------------

  @looks @phase5
  Scenario: Look - altar not opened, closed
    Given a new portal altar stands at (100, 100)
    And the altar's progress is set to 40 percent
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then I take a screenshot "altar-not-opened"
    When I select the portal altar
    And the game runs for 30 ticks
    Then I take a screenshot "altar-not-opened-selected"

  @looks @phase6
  Scenario: Look - altar charging
    Given an opened portal altar stands at (100, 100)
    And 1 aether pumps are joined to the altar by conduits
    And the altar's progress is set to 40 percent
    When the game runs for 2500 ticks
    And I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    Then the altar reports the state "charging"
    And I take a screenshot "altar-charging"
    When I select the portal altar
    And the game runs for 30 ticks
    Then I take a screenshot "altar-charging-selected"

  @looks @phase6
  Scenario: Look - altar with nothing charging it
    Given an opened portal altar stands at (100, 100)
    And the altar's progress is set to 40 percent
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar reports the state "nothing charging"
    And I take a screenshot "altar-nothing-charging"
    When I select the portal altar
    And the game runs for 30 ticks
    Then I take a screenshot "altar-nothing-charging-selected"

  @looks @phase3
  Scenario: Look - altar ready
    Given a fully charged portal altar stands at (100, 100)
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar reports the state "ready"
    And I take a screenshot "altar-ready"
    When I select the portal altar
    And the game runs for 30 ticks
    Then I take a screenshot "altar-ready-selected"

  @looks @phase3
  Scenario: Look - altar open
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar reports the state "open"
    And I take a screenshot "altar-open"
    When I select the portal altar
    And the game runs for 30 ticks
    Then I take a screenshot "altar-open-selected"

  @looks @phase6
  Scenario: Look - altar unavailable with aether switched off
    Given an opened portal altar stands at (100, 100)
    And the base mod's aether system is switched off
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar reports the state "unavailable"
    And I take a screenshot "altar-unavailable"
    When I select the portal altar
    And the game runs for 30 ticks
    Then I take a screenshot "altar-unavailable-selected"

  @looks @phase3
  Scenario: Look - colonists standing around the open altar
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (100, 98)
    And a colonist named "Ben" stands at (102, 101)
    And the portal is opened
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 1 ticks
    Then I take a screenshot "altar-open-with-colonists"

  # --- surprises in the open altar (FR-031). The black hole is "altar-open" above -------------------------

  @looks @phase11
  Scenario Outline: Look - altar open, showing the surprise <name>
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And the open portal is changed to the surprise "<name>"
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar shows the surprise "<name>"
    And I take a screenshot "altar-surprise-<name>"

    Examples:
      | name       |
      | Eye        |
      | Backrooms  |
      | Earth      |
      | VoidPlanet |
      | BlockyWorld |

  # --- upgrade steps 0 to 3, closed and open -------------------------------------------------------------
  # Step 0 closed is "altar-ready" and step 0 open is "altar-open" above.

  @looks @phase9
  Scenario Outline: Look - upgrade step <step>, closed
    Given a fully charged portal altar stands at (100, 100)
    And the altar is set to upgrade step <step>
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar is at upgrade step <step>
    And I take a screenshot "altar-step-<step>-closed"

    Examples:
      | step |
      | 1    |
      | 2    |
      | 3    |

  @looks @phase9
  Scenario Outline: Look - upgrade step <step>, open
    Given a fully charged portal altar stands at (100, 100)
    And the altar is set to upgrade step <step>
    And the portal is opened
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then the altar is at upgrade step <step>
    And I take a screenshot "altar-step-<step>-open"

    Examples:
      | step |
      | 1    |
      | 2    |
      | 3    |

  @looks @phase9
  Scenario: Look - an upgrade ordered and not yet done
    Given an opened portal altar stands at (100, 100)
    And I order the altar's next upgrade
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And I select the portal altar
    And the game runs for 60 ticks
    Then I take a screenshot "altar-upgrade-ordered-selected"

  # --- the portal back on four grounds -------------------------------------------------------------------

  @looks @phase3
  Scenario Outline: Look - the portal back on <ground>
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And the ground around the portal back is <ground>
    When I move the camera to the portal back
    And I zoom the camera to 10 cells
    And the game runs for 60 ticks
    Then I take a screenshot "portal-back-<ground>"
    When I zoom the camera to 30 cells
    And the game runs for 30 ticks
    Then I take a screenshot "portal-back-<ground>-far"

    Examples:
      | ground |
      | grass  |
      | sand   |
      | snow   |
      | stone  |

  @looks @phase4
  Scenario: Look - the portal back selected, with a colonist on it
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the portal back
    When I move the camera to the portal back
    And I zoom the camera to 8 cells
    And I select the portal back
    And the game runs for 1 ticks
    Then I take a screenshot "portal-back-selected-with-colonist"

  # --- the golden glow, the ripples and the button home (FR-032, FR-033) ---------------------------------
  # The shine brightens and fades and the ripples move, so each takes pictures a little apart: they
  # should differ.

  @looks @phase12
  Scenario Outline: Look - the open altar's glow by <time>
    Given it is a clear <time> at home
    And a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 12 cells
    And the game runs for 60 ticks
    Then the altar reports the state "open"
    And I take a screenshot "altar-glow-<time>-1"
    When the game runs for 60 ticks
    Then I take a screenshot "altar-glow-<time>-2"
    When the game runs for 60 ticks
    Then I take a screenshot "altar-glow-<time>-3"

    Examples:
      | time     |
      | midday   |
      | midnight |

  @looks @phase12
  Scenario: Look - a closed altar at night does not glow
    Given it is a clear midnight at home
    And a fully charged portal altar stands at (100, 100)
    When I move the camera to (100, 100)
    And I zoom the camera to 12 cells
    And the game runs for 60 ticks
    Then the altar reports the state "ready"
    And I take a screenshot "altar-closed-midnight-no-glow"

  @looks @phase12
  Scenario Outline: Look - the portal back's glow and ripples by <time>
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    When it is a clear <time> on the far side
    And I move the camera to the portal back
    And I zoom the camera to 8 cells
    And the game runs for 60 ticks
    Then I take a screenshot "portal-back-glow-<time>-1"
    When the game runs for 45 ticks
    Then I take a screenshot "portal-back-glow-<time>-2"
    When the game runs for 45 ticks
    Then I take a screenshot "portal-back-glow-<time>-3"

    Examples:
      | time     |
      | midday   |
      | midnight |

  @looks @phase12
  Scenario: Look - the portal back selected, with its View the altar button
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    When I move the camera to the portal back
    And I zoom the camera to 8 cells
    And I select the portal back
    And the game runs for 1 ticks
    Then the portal back has the button "View the altar"
    And I take a screenshot "portal-back-selected-view-altar-button"

  # --- the odds on the open altar's card (FR-036) ---------------------------------------------------------
  # The silver is there so that ghost thieves are listed too.
  @looks @phase12
  Scenario Outline: Look - the open altar selected, with the odds on its card at step <step>
    Given a fully charged portal altar stands at (100, 100)
    And the altar is set to upgrade step <step>
    And 500 "Silver" are stored at (112, 100)
    And the portal is opened
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 10 cells
    And I select the portal altar
    And the game runs for 30 ticks
    Then the altar's card shows odds for "elementals"
    And the altar's card shows odds for "ghost thieves"
    And I take a screenshot "altar-open-odds-step-<step>"

    Examples:
      | step |
      | 0    |
      | 3    |

  # --- ghosts ---------------------------------------------------------------------------------------------

  # One picture per cloak look. Columns, left to right: facing north, east, south, west.
  # Back row (z 102): carrying loot, which floats in front of the ghost. Front row (z 98): empty handed.
  @looks @phase8
  Scenario: Look - cloaked ghosts in all four directions, with and without loot
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a ghost thief "N" stands at (108, 98)
    And a ghost thief "E" stands at (111, 98)
    And a ghost thief "S" stands at (114, 98)
    And a ghost thief "W" stands at (117, 98)
    And a ghost thief "NL" stands at (108, 102)
    And a ghost thief "EL" stands at (111, 102)
    And a ghost thief "SL" stands at (114, 102)
    And a ghost thief "WL" stands at (117, 102)
    And the ghost "NL" is given 75 "Silver" as loot
    And the ghost "EL" is given 75 "Gold" as loot
    And the ghost "SL" is given 75 "Cloth" as loot
    And the ghost "WL" is given 40 "Jade" as loot
    And the ghost "N" is held where it is
    And the ghost "E" is held where it is
    And the ghost "S" is held where it is
    And the ghost "W" is held where it is
    And the ghost "NL" is held where it is
    And the ghost "EL" is held where it is
    And the ghost "SL" is held where it is
    And the ghost "WL" is held where it is
    And the ghost "N" faces north
    And the ghost "E" faces east
    And the ghost "S" faces south
    And the ghost "W" faces west
    And the ghost "NL" faces north
    And the ghost "EL" faces east
    And the ghost "SL" faces south
    And the ghost "WL" faces west
    When I move the camera to (112, 100)
    And I zoom the camera to 12 cells
    And the game runs for 30 ticks
    Then I take a screenshot "ghosts-cloaked-four-directions"

  @looks @phase8
  Scenario: Look - uncloaked ghosts in all four directions, with and without loot
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a ghost thief "N" stands at (108, 98)
    And a ghost thief "E" stands at (111, 98)
    And a ghost thief "S" stands at (114, 98)
    And a ghost thief "W" stands at (117, 98)
    And a ghost thief "NL" stands at (108, 102)
    And a ghost thief "EL" stands at (111, 102)
    And a ghost thief "SL" stands at (114, 102)
    And a ghost thief "WL" stands at (117, 102)
    And the ghost "NL" is given 75 "Silver" as loot
    And the ghost "EL" is given 75 "Gold" as loot
    And the ghost "SL" is given 75 "Cloth" as loot
    And the ghost "WL" is given 40 "Jade" as loot
    And the ghost "N" is held where it is
    And the ghost "E" is held where it is
    And the ghost "S" is held where it is
    And the ghost "W" is held where it is
    And the ghost "NL" is held where it is
    And the ghost "EL" is held where it is
    And the ghost "SL" is held where it is
    And the ghost "WL" is held where it is
    And the cloak of "N" is broken
    And the cloak of "E" is broken
    And the cloak of "S" is broken
    And the cloak of "W" is broken
    And the cloak of "NL" is broken
    And the cloak of "EL" is broken
    And the cloak of "SL" is broken
    And the cloak of "WL" is broken
    And the ghost "N" faces north
    And the ghost "E" faces east
    And the ghost "S" faces south
    And the ghost "W" faces west
    And the ghost "NL" faces north
    And the ghost "EL" faces east
    And the ghost "SL" faces south
    And the ghost "WL" faces west
    When I move the camera to (112, 100)
    And I zoom the camera to 12 cells
    And the game runs for 30 ticks
    Then I take a screenshot "ghosts-uncloaked-four-directions"

  @looks @phase8
  Scenario: Look - a damaged ghost selected, with its inspect text
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (112, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    And the ghost "Boo" is held where it is
    And the cloak of "Boo" is broken
    And the ghost "Boo" is hit 3 times with "Bullet" damage
    When I move the camera to (112, 100)
    And I zoom the camera to 8 cells
    And I select the ghost "Boo"
    And the game runs for 30 ticks
    Then I take a screenshot "ghost-uncloaked-selected"

  @looks @phase8
  Scenario: Look - both ghost looks next to a colonist
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a ghost thief "Boo" stands at (110, 100)
    And a colonist named "Ana" stands at (112, 100)
    And a ghost thief "Hiss" stands at (114, 100)
    And the ghost "Boo" is held where it is
    And the ghost "Hiss" is held where it is
    And the cloak of "Hiss" is broken
    When I move the camera to (112, 100)
    And I zoom the camera to 9 cells
    And the game runs for 30 ticks
    Then I take a screenshot "ghosts-both-beside-colonist"

  @looks @phase8
  Scenario: Look - a cloaked ghost selected, with its Break cloak button
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And a colonist named "Ana" stands at (112, 94)
    And "Ana" is a mage with full mana
    And a ghost thief "Boo" stands at (112, 100)
    And the ghost "Boo" is held where it is
    When I move the camera to (112, 97)
    And I zoom the camera to 12 cells
    And I select the ghost "Boo"
    And the game runs for 30 ticks
    Then I take a screenshot "ghost-break-cloak-button"

  @looks @phase8
  Scenario: Look - the right-click menu on a cloaked ghost with a mage selected
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And a colonist named "Ana" stands at (112, 94)
    And "Ana" is a mage with full mana
    And a ghost thief "Boo" stands at (112, 100)
    And the ghost "Boo" is held where it is
    When I move the camera to (112, 97)
    And I zoom the camera to 12 cells
    And the game runs for 30 ticks
    And I open the right-click menu of the ghost "Boo" with "Ana" selected
    Then I take a screenshot "ghost-break-cloak-menu"
    And I close all dialogs

  # The game really runs, so that the ghost is drawn following its place, and pauses as soon as the
  # ghost is in the middle of the wall.
  @looks @phase13 @c9
  Scenario: Look - a cloaked ghost gliding through a wall with its loot
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a solid block of "Wall" stands from (110, 97) to (112, 103)
    And a ghost thief "Boo" stands at (115, 100)
    And the ghost "Boo" is given 75 "Silver" as loot
    When I move the camera to (111, 100)
    And I zoom the camera to 8 cells
    And the game runs at speed 1 until the ghost "Boo" is on the cell (111, 100), at most 3000 ticks
    Then the ghost "Boo" is inside something solid
    And the ghost "Boo" is drawn within 1.5 cells of where it is
    And I take a screenshot "ghost-gliding-through-wall"

  @looks @phase13 @c9
  Scenario: Look - a ghost just uncloaked beside an aether wall
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And there is nothing on the home side that ghosts may steal
    And a closed room of "TM_AetherBlockingWall" stands from (122, 97) to (128, 103)
    And 75 "Silver" are stored at (125, 100)
    And a ghost thief "Boo" stands at (115, 100)
    When I move the camera to (124, 100)
    And I zoom the camera to 9 cells
    And the game runs at speed 1 until the ghost "Boo" has lost its cloak, at most 3000 ticks
    And the game runs at speed 1 for 60 ticks
    Then the ghost "Boo" is drawn within 1.2 cells of where it is
    And I take a screenshot "ghost-uncloaked-by-aether-wall"

  # --- windows, alerts and messages -------------------------------------------------------------------------

  @looks @phase3
  Scenario: Look - the send-through window
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a colony-animal named "Rex" stands at (94, 98)
    And a prisoner named "Pim" stands at (92, 102)
    And the portal is opened
    And the view is on the home side with nothing selected
    When I open the send-through window at the altar
    And the game runs for 30 ticks
    Then I take a screenshot "send-through-window"
    And I close all dialogs

  @looks @phase3
  Scenario: Look - the open portal in the alert list, and the opening message
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    And the view is on the home side with nothing selected
    When I move the camera to (100, 100)
    And I zoom the camera to 12 cells
    And the game runs for 30 ticks
    Then I take a screenshot "portal-alert"
    When I open the opening message
    And the game runs for 30 ticks
    Then I take a screenshot "opening-message"
    And I close all dialogs

  @looks @phase4
  Scenario: Look - the low-time warning, and the alert with little time left
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    And the view is on the home side with nothing selected
    When the portal has 0.49 days left
    And the game runs for 600 ticks
    Then I take a screenshot "low-time-warning"

  @looks @phase4
  Scenario: Look - the confirmation for closing early
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    When I choose to close the portal at the altar
    And the game runs for 30 ticks
    Then I take a screenshot "close-early-confirmation"
    And I close all dialogs

  @looks @phase10
  Scenario: Look - the options window
    When I open the mod options
    And the game runs for 30 ticks
    Then I take a screenshot "options-window"
    And I close all dialogs

  @looks @phase13 @c11
  Scenario: Look - the options window with the ghosts' options
    When I open the mod options
    And I scroll the mod options to the ghosts' options
    And the game runs for 30 ticks
    Then the mod options show 2 ghosts from a colony wealth of 0
    And I take a screenshot "options-window-ghosts"
    And I close all dialogs

  @looks @phase13 @c11
  Scenario: Look - the options window with ghost thieves switched off
    Given the "ghost thieves" encounter is switched off in the options
    When I open the mod options
    And the game runs for 30 ticks
    Then the mod options show no ghost numbers and no loot range
    And I take a screenshot "options-window-ghosts-off"
    And I close all dialogs

  # "options-window" above is the look with no pump measured.
  @looks @phase10
  Scenario: Look - the options window with a suggested setting
    Given the pump meter records 4000 samples of 0.5 from "TM_AetherPump"
    When I open the mod options
    And the game runs for 30 ticks
    Then the mod options read a strength of 250 percent and suggest 40 percent
    And I take a screenshot "options-window-pump-suggestion"
    And I close all dialogs
