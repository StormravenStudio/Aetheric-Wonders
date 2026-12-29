Feature: US1 - Step through and come home
  Spec 001 (specs/001-aether-portal/spec.md), User Story 1. Needs phase 3 of tasks.md and nothing later,
  except the surprises at the end (@phase11, task T069), which also close the portal (phase 4).
  Scenarios that close a portal are in us2-clock-runs-out.feature (US1-7 and the end of US1-10).

  Custom steps and the master test map are described in specs/001-aether-portal/test-plan.md.
  The test code builds that map once and saves it as Pickle/Fixtures/aw-colony.rws with a
  fingerprint; every scenario loads it fresh and never saves over it. It has a cleared test field
  around (100, 100) and no items. "the test colony is ready" quiets the game, switches the base
  mod's aether on, puts the mod options back to their defaults and keeps any encounter from
  happening by itself. The altar always stands with its centre at (100, 100).
  "home side" is the colony's map, "far side" is the map at the other end of the portal.

  Background:
    Given the master test save "aw-colony" is up to date
    And the save "aw-colony" is loaded
    And the loaded map matches the master test map definition
    And the test colony is ready

  # --- US1-1: switching on ---------------------------------------------------------------------

  Scenario: US1-1 - a colonist switches on a charged altar, the charge is used and a portal back appears elsewhere
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    When "Ana" is ordered to switch on the portal
    And the game runs until the portal is open, at most 3000 ticks
    Then the portal is open
    And the altar reports the state "open"
    And the altar's progress is between 0 and 0 percent
    And a portal back stands on the far side
    And the far side is a different place on the planet from the colony
    And no errors were logged

  Scenario: US1-1 - a colonist who is no mage and no psycaster can switch it on too, and an altar that is not full cannot be switched on
    Given an opened portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    When the altar's progress is set to 99 percent
    Then the portal cannot be switched on, and the altar says why
    When the altar's progress is set to 100 percent
    And "Ana" is ordered to switch on the portal
    And the game runs until the portal is open, at most 3000 ticks
    Then the portal is open

  # --- US1-2, US1-3, US1-4: there and back -------------------------------------------------------

  Scenario: US1-2 - colonists and a colony animal go through together and arrive with everything they wore, held and carried
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    And a colonist named "Ben" stands at (92, 102)
    And a colony-animal named "Rex" stands at (92, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And I take a census of the colony
    And the portal is opened
    When I send "Ana, Ben, Rex" through to the far side and wait until they arrive
    Then everyone in "Ana, Ben, Rex" is on the far side
    And everyone in "Ana, Ben, Rex" is beside the portal back
    And everyone in "Ana, Ben, Rex" is alive and unhurt
    # The enter job tells pawns to unload after a crossing: give them time to drop things if they would.
    When the game runs for 1500 ticks
    Then everyone in "Ana, Ben, Rex" still carries what they set out with
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  @ideology
  Scenario: US1-2 - a slave goes through and back with the colonists, with everything they carry
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    And a slave named "Sol" stands at (92, 102)
    And everyone in "Ana, Sol" is outfitted for the trip
    And I take a census of the colony
    And the portal is opened
    When I send "Ana, Sol" through to the far side and wait until they arrive
    Then everyone in "Ana, Sol" is beside the portal back
    When the game runs for 1500 ticks
    Then everyone in "Ana, Sol" still carries what they set out with
    When I send "Ana, Sol" back home and wait until they arrive
    Then everyone in "Ana, Sol" is beside the altar
    And everyone in "Ana, Sol" still carries what they set out with
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: US1-3 - travellers come back beside the altar with their things and the loot they picked up there
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    And a colony-animal named "Rex" stands at (92, 98)
    And everyone in "Ana, Rex" is outfitted for the trip
    And the portal is opened
    When I send "Ana, Rex" through to the far side and wait until they arrive
    And "Ana" picks up 40 "Gold" on the far side
    And I take a census of the colony
    And I send "Ana, Rex" back home and wait until they arrive
    Then everyone in "Ana, Rex" is on the home side
    And everyone in "Ana, Rex" is beside the altar
    And everyone in "Ana, Rex" still carries what they set out with
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: US1-4 - crossing works in both directions again and again while the portal is open
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And everyone in "Ana" is outfitted for the trip
    And I take a census of the colony
    And the portal is opened
    When I send "Ana" through to the far side and wait until they arrive
    And I send "Ana" back home and wait until they arrive
    And I send "Ana" through to the far side and wait until they arrive
    And I send "Ana" back home and wait until they arrive
    Then the portal is open
    And everyone in "Ana" is on the home side
    And everyone in "Ana" still carries what they set out with
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  # --- US1-5 and babies: being carried -----------------------------------------------------------

  Scenario: US1-5 - a downed colonist on the far side is carried to the portal back and both arrive home
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (94, 102)
    And the portal is opened
    And everyone in "Ana, Ben" is placed on the far side
    And "Ben" is knocked down
    And I take a census of the colony
    When I order "Ana" to carry "Ben" home
    And the game runs until everyone in "Ana, Ben" is on the home side, at most 5000 ticks
    Then everyone in "Ana, Ben" is beside the altar
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  Scenario: FR-013 - a downed colonist at home is carried through to the far side
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (92, 102)
    And "Ben" is knocked down
    And I take a census of the colony
    And the portal is opened
    When I send "Ana, Ben" through to the far side and wait until they arrive
    Then everyone in "Ana, Ben" is beside the portal back
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  @biotech
  Scenario: Edge - a baby who cannot walk is carried through in both directions
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a baby named "Kit" stands at (92, 102)
    And I take a census of the colony
    And the portal is opened
    When I send "Ana, Kit" through to the far side and wait until they arrive
    Then everyone in "Ana, Kit" is on the far side
    When I send "Ana, Kit" back home and wait until they arrive
    Then everyone in "Ana, Kit" is on the home side
    And everyone in "Kit" is alive and unhurt
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  @biotech
  Scenario Outline: Edge - a <mood> baby can be sent through and brought home
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a baby named "Kit" stands at (92, 102)
    And I take a census of the colony
    And the portal is opened
    When "Kit" starts <mood>
    And I send "Ana, Kit" through to the far side and wait until they arrive
    Then everyone in "Ana, Kit" is on the far side
    When "Kit" starts <mood>
    And I send "Ana, Kit" back home and wait until they arrive
    Then everyone in "Ana, Kit" is on the home side
    And everyone in "Kit" is alive and unhurt
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | mood     |
      | crying   |
      | giggling |

  Scenario: Edge - an adult in a mental state is still refused, and the game says why
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (92, 102)
    And the portal is opened
    When "Ben" has a mental break
    Then "Ben" cannot be sent through from the altar
    And "Ana" can be sent through from the altar

  @biotech
  Scenario: Edge - a child who can walk goes through like any colonist
    Given a fully charged portal altar stands at (100, 100)
    And a child named "Pip" stands at (94, 100)
    And the portal is opened
    When I send "Pip" through to the far side and wait until they arrive
    Then everyone in "Pip" is beside the portal back

  # --- US1-6: who cannot go ----------------------------------------------------------------------

  Scenario: US1-6 - a prisoner and a guest cannot be sent, and the game says why
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a prisoner named "Pim" stands at (92, 102)
    And a guest named "Gus" stands at (92, 98)
    And the portal is opened
    Then "Ana" can be sent through from the altar
    And "Pim" cannot be sent through from the altar
    And "Gus" cannot be sent through from the altar

  Scenario: US1-6 FR-012 - a drafted colonist cannot take a prisoner through by carrying them, but can take a downed colonist
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a prisoner named "Pim" stands at (93, 100)
    And a colonist named "Cal" stands at (94, 104)
    And a colonist named "Ben" stands at (93, 104)
    And "Pim" is knocked down
    And "Ben" is knocked down
    And the portal is opened
    And "Ana" is drafted and carrying "Pim"
    Then the altar's enter option for "Ana" is refused, and says why
    When the game runs for 1500 ticks
    Then everyone in "Ana, Pim" is on the home side
    Given "Cal" is drafted and carrying "Ben"
    When "Cal" takes the altar's enter option
    And the game runs until everyone in "Cal, Ben" is on the far side, at most 5000 ticks
    Then everyone in "Ana, Pim" is on the home side
    And no errors were logged

  Scenario: US1-6 - a golem of the colony cannot be sent
    Given a fully charged portal altar stands at (100, 100)
    And a golem named "Gol" stands at (92, 100)
    And the portal is opened
    Then "Gol" cannot be sent through from the altar

  @biotech
  Scenario: US1-6 - a mechanoid of the colony cannot be sent
    Given a fully charged portal altar stands at (100, 100)
    And a mechanoid named "Bolt" stands at (92, 100)
    And the portal is opened
    Then "Bolt" cannot be sent through from the altar

  Scenario: FR-012 - a wild animal cannot be sent
    Given a fully charged portal altar stands at (100, 100)
    And a wild-animal named "Wil" stands at (92, 100)
    And the portal is opened
    Then "Wil" cannot be sent through from the altar

  # --- US1-8 and SC-001: destinations ------------------------------------------------------------

  Scenario: US1-8 SC-001 - 200 sampled destinations are all usable
    Given a fully charged portal altar stands at (100, 100)
    Then 200 sampled destinations are all unoccupied, on land, settleable and walkable home
    And the sampled destinations include at least 3 kinds of land

  Scenario: US1-8 - the destination the portal really picked is usable
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    Then the open portal's destination is unoccupied, on land, settleable and walkable home

  Scenario: Edge - with no valid destination the portal does not open, the altar says why and the charge is kept
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    And the planet offers no valid destination
    When "Ana" is ordered to switch on the portal
    And the game runs for 1500 ticks
    Then the portal is closed
    And the altar is full
    And the player was told why the portal did not open
    And no errors were logged

  # --- US1-9, arrival spot, portal back ----------------------------------------------------------

  Scenario: US1-9 - the far side is an ordinary map for its place
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    Then the far side is an ordinary map for its place, with its usual plants, animals and rock

  Scenario: Edge - the portal back and the arrivals are never in rock, deep water or a sealed room
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a colony-animal named "Rex" stands at (94, 98)
    And the portal is opened
    When I send "Ana, Rex" through to the far side and wait until they arrive
    Then the portal back is on dry open ground with a way to the map's edge
    And everyone in "Ana, Rex" has a way to the far map's edge

  Scenario: FR-014 - the portal back takes up 2 by 2 tiles, is drawn and can be walked over
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    Then the portal back covers 2 by 2 cells and is drawn
    And the portal back can be walked over

  Scenario: Edge - the portal back cannot be damaged, moved or deconstructed
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    Then the portal back cannot be damaged, moved, claimed or deconstructed
    When the portal back is hit by a large explosion
    Then a portal back stands on the far side
    And the portal is open

  # --- US1-10: one at a time ----------------------------------------------------------------------

  Scenario: US1-10 - while the portal is open the altar cannot be switched on again
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    When the altar's progress is set to 100 percent
    Then the portal cannot be switched on, and the altar says why

  @slow @timeout:600
  Scenario: FR-009 - a second colony's charged altar cannot open a second portal while one is open
    Given a fully charged portal altar stands at (100, 100)
    And a second colony has a fully charged portal altar
    And the portal is opened
    Then the second colony's portal cannot be switched on, and its altar says why
    And no errors were logged

  # --- US1-11 and US1-12: the player is told, and finds the way back ------------------------------

  Scenario: US1-11 - the message at opening names the kind of land and the temperature, before anyone crosses
    Given a fully charged portal altar stands at (100, 100)
    When the portal is opened
    Then the opening message names the far side's kind of land and temperature
    And no colonist is on the far side

  Scenario: US1-12 - one click takes the camera to the portal back, with nothing selected first
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    And the view is on the home side with nothing selected
    Then the alert list shows the open portal
    When I click the open portal's entry in the alert list
    Then the camera is on the portal back
    And no errors were logged

  # --- First playtest (2026-12-28): FR-032 to FR-035, tasks T074 to T077 --------------------------

  @phase12
  Scenario: FR-032 - "View the altar" on the portal back takes the view home and selects the altar
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And the portal is opened
    And everyone in "Ana" is placed on the far side
    When I move the camera to the portal back
    And I select the portal back
    Then the portal back has the button "View the altar"
    When I press the portal back's button "View the altar"
    Then the view is on the altar with the altar selected
    And the portal is open
    And everyone in "Ana" is on the far side
    And no errors were logged

  # The stand-in is a colony monkey that can be drafted and ordered, as another mod's creature can.
  @phase12
  Scenario: FR-035 - a drafted creature sent through by right-click on the altar comes home by right-click on the portal back
    Given a fully charged portal altar stands at (100, 100)
    And a drafted creature "Zed" like another mod's stands at (94, 100)
    And I take a census of the colony
    And the portal is opened
    When "Zed" takes the altar's enter option
    And the game runs until everyone in "Zed" is on the far side, at most 5000 ticks
    And everyone in "Zed" is interrupted and drafted
    And "Zed" takes the portal back's enter option
    And the game runs until everyone in "Zed" is on the home side, at most 5000 ticks
    Then everyone in "Zed" is beside the altar
    And the census shows nothing lost and nothing duplicated
    And no errors were logged

  @phase12
  Scenario: FR-035 - a drafted creature and a drafted colonist selected together come home by one right-click
    Given a fully charged portal altar stands at (100, 100)
    And a drafted creature "Zed" like another mod's stands at (94, 100)
    And a colonist named "Ana" stands at (94, 102)
    And the portal is opened
    And everyone in "Zed, Ana" is placed on the far side
    And everyone in "Zed, Ana" is interrupted and drafted
    When "Zed, Ana" takes the portal back's enter option
    And the game runs until everyone in "Zed, Ana" is on the home side, at most 5000 ticks
    Then everyone in "Zed, Ana" is beside the altar
    And no errors were logged

  # FR-034. Which line is picked is random: only that it is one of the fitting ones is checked.
  @phase12
  Scenario: FR-034 - the opening message also carries a line that fits the far side
    Given a fully charged portal altar stands at (100, 100)
    When the portal is opened
    Then the opening message carries one of the far side lines that fit its land and temperature
    And the opening message names the far side's kind of land and temperature
    And no errors were logged

  # The next two ask the line picker directly, for every land the portal can open onto. The word
  # lists are words that would be untrue there; they match from the start of a word.
  @phase12
  Scenario Outline: FR-034 - at <degrees> degrees every land has a line, and none says <wrong>
    Then every land the portal can open onto has a far side line at <degrees> degrees
    And no far side line at <degrees> degrees uses the words "<words>"

    Examples:
      | degrees | wrong          | words                                          |
      | -40     | it is warm     | warm, hot, heat, swelter, balmy, sunbaked      |
      | -10     | it is warm     | warm, hot, heat, swelter, balmy, sunbaked      |
      | 12      | it is extreme  | swelter, scorch, blizzard, freez               |
      | 45      | it is cold     | cold, chill, frost, snow, ice, icy, freez      |

  @phase12
  Scenario Outline: FR-034 - no line for <land> speaks of what that land does not have
    Then no far side line for "<land>" at any temperature uses the words "<words>"

    Examples:
      | land           | words                                                  |
      | Desert         | forest, jungle, snow, moss, treasure, ruin, village    |
      | ExtremeDesert  | forest, jungle, snow, moss, grass, treasure, village   |
      | IceSheet       | forest, jungle, leaves, grass, flower, sand, village   |
      | TemperateForest | dune, jungle, treasure, ruin, village                 |

  # FR-033. "Light" is the lamp light the mod casts, measured without the sky, so no hour matters.
  # Crops need about half of full light to grow.
  @phase12
  Scenario: FR-033 - the altar glows only while the portal is open, and the portal back glows too
    Given a fully charged portal altar stands at (100, 100)
    When the game runs for 60 ticks
    Then the altar casts no light
    When the portal is opened
    And the game runs for 60 ticks
    Then the altar casts a faint golden light, too weak for crops
    And the portal back casts a faint golden light, too weak for crops
    When the portal is closed early
    And the game runs for 60 ticks
    Then the altar casts no light
    And no errors were logged

  @phase12
  Scenario: FR-033 - both ends still glow after saving and loading
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    When the game runs for 60 ticks
    And I save and reload the game
    And the game runs for 60 ticks
    Then the altar casts a faint golden light, too weak for crops
    And the portal back casts a faint golden light, too weak for crops
    And no errors were logged

  # T080: the portal back can't be taken down, so the game must not offer to.
  @phase12
  Scenario: T080 - the selected portal back offers no Deconstruct button
    Given a fully charged portal altar stands at (100, 100)
    And the portal is opened
    When I move the camera to the portal back
    And I select the portal back
    Then the portal back offers no Deconstruct button
    And a deconstruct designation on the portal back is refused
    And no errors were logged

  # --- SC-002 / FR-017: saving and loading around a round trip -------------------------------------

  Scenario: SC-002 - save and load before the trip, during it on the far side, and after coming home
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (94, 100)
    And a colonist named "Ben" stands at (94, 102)
    And a colony-animal named "Rex" stands at (94, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And I take a census of the colony
    When I save and reload the game
    Then the altar is full
    And the census shows nothing lost and nothing duplicated
    When the portal is opened
    And I send "Ana, Ben, Rex" through to the far side and wait until they arrive
    And I save and reload the game
    Then the portal is open
    And everyone in "Ana, Ben, Rex" is on the far side
    And the census shows nothing lost and nothing duplicated
    When I send "Ana, Ben, Rex" back home and wait until they arrive
    And I save and reload the game
    Then everyone in "Ana, Ben, Rex" is on the home side
    And everyone in "Ana, Ben, Rex" still carries what they set out with
    And the census shows nothing lost and nothing duplicated
    And the master test save "aw-colony" was not changed
    And no errors were logged

  Scenario Outline: SC-002 - save and load while a group is in the middle of crossing
    Given a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (96, 100)
    And a colonist named "Ben" stands at (80, 102)
    And a colony-animal named "Rex" stands at (76, 98)
    And everyone in "Ana, Ben, Rex" is outfitted for the trip
    And I take a census of the colony
    And the portal is opened
    When I order "Ana, Ben, Rex" through from the altar
    And the game runs for <ticks> ticks
    And I save and reload the game
    Then the census shows nothing lost and nothing duplicated
    When the game runs until everyone in "Ana, Ben, Rex" is on the far side, at most 6000 ticks
    Then the census shows nothing lost and nothing duplicated
    And no errors were logged

    Examples:
      | ticks |
      | 1     |
      | 150   |
      | 300   |

  # --- US1-13 to US1-15, FR-031: surprises in the portal ------------------------------------------
  # Every scenario sets the chance and weights it needs; the shipped ones are not relied on.
  # The sampling uses the pick a new trip makes, with a fixed seed, and opens nothing.

  @phase11
  Scenario: US1-13 - about one opening in ten shows a surprise, the weights decide which, and a weight of 0 never comes up
    Given the surprise chance is set to 0.1 with weights "Eye 1, Backrooms 1, Earth 1, VoidPlanet 1, BlockyWorld 1"
    When I sample 5000 surprise picks as "even"
    Then the surprise sample "even" has a surprise in between 8 and 12 percent of picks
    And the surprise sample "even" has "Eye" in between 1 and 3 percent of picks
    And the surprise sample "even" has "Backrooms" in between 1 and 3 percent of picks
    And the surprise sample "even" has "Earth" in between 1 and 3 percent of picks
    And the surprise sample "even" has "VoidPlanet" in between 1 and 3 percent of picks
    And the surprise sample "even" has "BlockyWorld" in between 1 and 3 percent of picks
    Given the surprise chance is set to 0.1 with weights "Eye 3, Backrooms 1, Earth 1, VoidPlanet 0"
    When I sample 5000 surprise picks as "uneven"
    Then the surprise sample "uneven" has a surprise in between 8 and 12 percent of picks
    And the surprise sample "uneven" has "Eye" in between 4.5 and 7.5 percent of picks
    And the surprise sample "uneven" has "Backrooms" in between 1 and 3 percent of picks
    And the surprise sample "uneven" has "Earth" in between 1 and 3 percent of picks
    And the surprise sample "uneven" has "VoidPlanet" in between 0 and 0 percent of picks
    And the surprise sample "uneven" has "BlockyWorld" in between 0 and 0 percent of picks

  @phase11
  Scenario: US1-13 - with every weight 0 there is never a surprise, even at a chance of 1
    Given the surprise list holds "Eye, Backrooms, Earth, VoidPlanet, BlockyWorld", each with a picture
    And the surprise chance is set to 1 with weights "Eye 0, Backrooms 0, Earth 0, VoidPlanet 0, BlockyWorld 0"
    When I sample 5000 surprise picks as "none"
    Then the surprise sample "none" has a surprise in between 0 and 0 percent of picks
    Given a fully charged portal altar stands at (100, 100)
    When the portal is opened
    Then the portal is open
    And the altar shows no surprise
    And no errors were logged

  @phase11
  Scenario: US1-14 - the same picture survives saving and loading until the portal closes, and the next opening is picked anew
    Given the surprise chance is set to 1 with weights "Eye 1, Backrooms 0, Earth 0, VoidPlanet 0"
    And a fully charged portal altar stands at (100, 100)
    And the portal is opened
    Then the altar shows the surprise "Eye"
    # A pick made again on load, or while open, would now come out as Earth.
    Given the surprise chance is set to 1 with weights "Eye 0, Backrooms 0, Earth 1, VoidPlanet 0"
    When the game runs for 600 ticks
    And I save and reload the game
    Then the portal is open
    And the altar shows the surprise "Eye"
    When the portal is closed early
    Then the altar shows no surprise
    When the altar's progress is set to 100 percent
    And the portal is opened
    Then the altar shows the surprise "Earth"
    Given the surprise chance is set to 0 with weights "Eye 1, Backrooms 1, Earth 1, VoidPlanet 1"
    When the portal is closed early
    And the altar's progress is set to 100 percent
    And the portal is opened
    Then the altar shows no surprise
    And no errors were logged

  @phase11
  Scenario: US1-14 - a saved surprise that is no longer in the list shows the black hole, without an error
    Given the surprise chance is set to 1 with weights "Eye 1, Backrooms 0, Earth 0, VoidPlanet 0"
    And a fully charged portal altar stands at (100, 100)
    And the portal is opened
    When the open trip's saved surprise is changed to "NoSuchPicture"
    And I save and reload the game
    And the game runs for 60 ticks
    Then the portal is open
    And the altar shows no surprise
    And no errors were logged

  @phase11
  Scenario: US1-15 - with a surprise showing, travellers go through and come back as with the black hole
    Given the surprise chance is set to 1 with weights "Eye 0, Backrooms 0, Earth 0, VoidPlanet 1"
    # Weight 0 is the only thing that keeps a picture out, so this one stands in for any of them.
    And a fully charged portal altar stands at (100, 100)
    And a colonist named "Ana" stands at (92, 100)
    And a colony-animal named "Rex" stands at (92, 98)
    And everyone in "Ana, Rex" is outfitted for the trip
    And I take a census of the colony
    And the portal is opened
    Then the altar shows the surprise "VoidPlanet"
    When I send "Ana, Rex" through to the far side and wait until they arrive
    Then everyone in "Ana, Rex" is beside the portal back
    And everyone in "Ana, Rex" is alive and unhurt
    When I send "Ana, Rex" back home and wait until they arrive
    Then everyone in "Ana, Rex" is beside the altar
    And everyone in "Ana, Rex" still carries what they set out with
    And the census shows nothing lost and nothing duplicated
    And the altar shows the surprise "VoidPlanet"
    And no errors were logged
