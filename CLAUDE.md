# Aetheric Wonders

Studio rules come from `E:\RimWorldDev\CLAUDE.md` (loaded automatically). This file only adds facts about this mod.

- **Product docs:** `docs/PRD.md` (living), `docs/proposals/` (approved feature proposals), `docs/updates/` (progress reports).
- **Specs:** `specs/NNN-<feature>/`, one per feature. The mod is built in steps (PRD section 5.9); step 1 is the MVP.
- **Version:** RimWorld 1.7 only. No `LoadFolders.xml`, no 1.6 folder; the assembly goes in `Assemblies/` (net10.0, Harmony 3.0).
- **Hard dependencies:** Harmony, and A RimWorld of Magic: Aetheric (`Torann.ARimworldOfMagic`, "the base mod") with JecsLite (`zal.jecsliterwom`) and RWoM Core (`huginn.rwom.core`).
- **Soft dependency:** Combat Extended. Every feature must work with and without it. No DLC required; Royalty adds the psycaster way to open the portal.
- **Never alter the base mod or the mods it needs** (PRD section 7): no changed, copied or re-published files, and no Harmony patches on their code. Extend them from our side only. Reading them, including decompiling, is fine.
- **One mod for all our add-ons to the base mod:** more features than the portal will live here, so keep the structure open. Encounters should be defined in XML as far as the architecture allows (PRD section 5.9).
