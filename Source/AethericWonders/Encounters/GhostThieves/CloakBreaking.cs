using Verse;

namespace AethericWonders
{
    /// <summary>What breaks a cloak without anyone's order: the base mod's aether silence
    /// grenades and its field suppressors (specs/001-aether-portal/research.md, R7). Both need the
    /// base mod's aether to be switched on. The mage's order is in
    /// <see cref="JobDriver_BreakCloak"/>.</summary>
    public static class CloakBreaking
    {
        /// <summary>The damage of both grenades, by name, so that a rename is no XML error.</summary>
        private const string SilenceDamage = "TM_AetherSilenceBlast";

        private const int SuppressorInterval = 30;

        public static bool IsSilence(DamageDef damage) =>
            damage != null && damage.defName == SilenceDamage && BaseMod.Bridge.AetherEnabled;

        /// <summary>An explosion has gone off somewhere near the ghost.</summary>
        public static void FromExplosion(Pawn_GhostThief ghost, Explosion explosion)
        {
            if (ghost.Cloaked && ghost.Spawned && explosion != null && IsSilence(explosion.damType)
                && ghost.Position.DistanceTo(explosion.Position) <= explosion.radius)
            {
                ghost.BreakCloak();
            }
        }

        /// <summary>Looks now and then whether the ghost stands in a working suppressor.</summary>
        public static void CheckSuppressors(Pawn_GhostThief ghost)
        {
            if (ghost.Cloaked && ghost.Spawned && ghost.IsHashIntervalTick(SuppressorInterval)
                && BaseMod.Bridge.AetherEnabled && BaseMod.Bridge.InActiveSuppressor(ghost.Map, ghost.Position))
            {
                ghost.BreakCloak();
            }
        }
    }
}
