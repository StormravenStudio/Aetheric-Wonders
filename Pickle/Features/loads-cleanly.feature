Feature: Aetheric Wonders loads cleanly
  The first check after any change. These scenarios need no save: they run at the main menu.
  Every phase runs this file (spec SC-007, FR-027, FR-028).

  Spec: specs/001-aether-portal/spec.md. Coverage and custom steps: specs/001-aether-portal/test-plan.md.

  The scenarios tagged @wip check Defs that a later phase of tasks.md creates. Whoever builds that
  phase removes the @wip tag from the matching scenario, and changes nothing else in it.

  Scenario: the mod and what it needs are loaded, in order
    Then mod "stormravenstudio.aethericwonders" is loaded
    And mod "Torann.ARimworldOfMagic" is loaded
    And mod "stormravenstudio.aethericwonders" loads after "brrainz.harmony"
    And mod "stormravenstudio.aethericwonders" loads after "Torann.ARimworldOfMagic"

  # Only the base mod's own known errors are allowed, each by its whole message:
  # - without the Ideology DLC, one each about its missing speech sounds TM_Speech_Ideoligious_Male
  #   and TM_Speech_Ideoligious_Female (owner decision 2026-12-25);
  # - with or without Ideology, at most two copies of the config error on its
  #   TM_AetherConduit_Neolithic_Hidden.
  # Every other error fails.
  Scenario: SC-007 - the game starts without errors, and without warnings from this mod
    Then no errors were logged while the game started, except the base mod's known ones
    And no warnings from mod "stormravenstudio.aethericwonders"
    And Aetheric Wonders has logged no warning or error, startup included

  Scenario: the base mod's research that the feature relies on exists
    Then def "TM_MagicCircle" exists
    And def "TM_ManaStorage" exists
    And def "TM_AetherEngineering" exists

  # The mod names these in XML and takes a rename without an error, so only this check would show one.
  @phase13
  Scenario: phase 13 - the base mod's aether walls and doors that break a cloak exist
    Then def "TM_AetherConductingWall" exists
    And def "TM_AetherBlockingWall" exists
    And def "TM_AetherFilteringWall" exists
    And def "TM_AetherConductingDoor" exists
    And def "TM_AetherBlockingDoor" exists
    And def "TM_AetherFilteringDoor" exists
    And def "TM_AetherConductingAutodoor" exists
    And def "TM_AetherBlockingAutodoor" exists
    And def "TM_AetherFilteringAutodoor" exists

  Scenario: FR-027 - none of this mod's patches touch the base mod or the mods it needs
    Then no Harmony patch of Aetheric Wonders is on a method of the base mod or the mods it needs

  # Phase 3 (US1)
  Scenario: phase 3 - the altar, the portal back and the far site exist as defs
    Then def "AW_PortalAltar" exists
    And def "AW_PortalBack" exists
    And def "AW_PortalDestination" of type "WorldObjectDef" exists

  # Phase 7 (US5)
  Scenario: phase 7 - the elemental encounter exists as a def
    Then def "AW_Elementals" exists

  # Phase 8 (US6)
  Scenario: phase 8 - the ghost thief and its encounter exist as defs
    Then def "AW_GhostThief" exists
    And def "AW_GhostThieves" exists
