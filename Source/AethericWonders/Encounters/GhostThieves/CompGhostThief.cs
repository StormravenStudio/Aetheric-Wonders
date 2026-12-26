using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>The ghost's numbers and its theft lists, in its race Def.</summary>
    public class CompProperties_GhostThief : CompProperties
    {
        /// <summary>Damage an uncloaked ghost takes before it gives up.</summary>
        public float resilience = 400f;

        /// <summary>Its speed is multiplied by this while it carries loot.</summary>
        public float loadedSpeedFactor = 0.45f;

        /// <summary>One ghost takes no more of a stack than is worth this.</summary>
        public float maxLootValue = 500f;

        /// <summary>How long a ghost with empty hands stays when there is nothing to
        /// steal.</summary>
        public int emptyHandedTicks = 2500;

        /// <summary>A mage breaks the cloak from up to this far away.</summary>
        public float breakCloakRange = 24f;

        /// <summary>What it costs the mage, of their mana.</summary>
        public float breakCloakMana = 0.15f;

        public int breakCloakWarmupTicks = 60;

        public TheftList steals;
        public TheftExclusions neverSteals;

        public CompProperties_GhostThief()
        {
            compClass = typeof(CompGhostThief);
        }
    }

    /// <summary>A ghost's cloak, what it can still take, and where it is going
    /// (specs/001-aether-portal/data-model.md, Ghost thief).</summary>
    public class CompGhostThief : ThingComp
    {
        /// <summary>Starts true. Goes false once, for good.</summary>
        public bool cloaked = true;

        /// <summary>Falls only while uncloaked.</summary>
        public float resilience;

        /// <summary>The stack it is heading for.</summary>
        public Thing target;

        /// <summary>Where it leaves.</summary>
        public Building_PortalAltar altar;

        /// <summary>Since when there has been nothing to steal, or -1.</summary>
        public int nothingSince = -1;

        public CompProperties_GhostThief Props => (CompProperties_GhostThief)props;

        private Pawn_GhostThief Ghost => (Pawn_GhostThief)parent;

        public override void Initialize(CompProperties properties)
        {
            base.Initialize(properties);
            resilience = Props.resilience;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            SetDuty();
        }

        /// <summary>The duty says whether colonists and turrets take the ghost for a
        /// threat.</summary>
        public void SetDuty()
        {
            if (Ghost.mindState != null)
            {
                Ghost.mindState.duty = new PawnDuty(cloaked
                    ? AethericWondersDefOf.AW_GhostCloaked
                    : AethericWondersDefOf.AW_GhostUncloaked);
            }
        }

        /// <summary>Takes all damage: none of it while cloaked, and afterwards into the pool
        /// instead of injuries. It comes before armour, so it is the same with Combat
        /// Extended.</summary>
        public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
        {
            absorbed = true;
            // A silence pulse breaks the cloak, and does no more than that.
            if (cloaked && CloakBreaking.IsSilence(dinfo.Def))
            {
                Ghost.BreakCloak();
                return;
            }
            if (cloaked || !dinfo.Def.harmsHealth || parent.Destroyed)
            {
                return;
            }
            resilience -= dinfo.Amount;
            if (resilience <= 0f)
            {
                resilience = 0f;
                Ghost.FadeAway();
            }
        }

        public override void CompTick()
        {
            CloakBreaking.CheckSuppressors(Ghost);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (cloaked && parent.Spawned)
            {
                yield return BreakCloakOrder.Button(Ghost);
            }
        }

        public override float GetStatFactor(StatDef stat)
        {
            return stat == StatDefOf.MoveSpeed && Ghost.Loot != null ? Props.loadedSpeedFactor : 1f;
        }

        public override string CompInspectStringExtra()
        {
            return cloaked
                ? "AW_GhostCloaked".Translate().ToString()
                : "AW_GhostUncloaked".Translate(resilience.ToString("F0"), Props.resilience.ToString("F0")).ToString();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref cloaked, "cloaked", true);
            Scribe_Values.Look(ref resilience, "resilience", Props.resilience);
            Scribe_Values.Look(ref nothingSince, "nothingSince", -1);
            Scribe_References.Look(ref target, "target");
            Scribe_References.Look(ref altar, "altar");
        }
    }
}
