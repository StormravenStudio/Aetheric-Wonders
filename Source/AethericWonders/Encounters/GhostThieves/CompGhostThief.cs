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

        /// <summary>The range, in silver, of what one ghost takes, unless the options say
        /// otherwise.</summary>
        public IntRange lootValue = new IntRange(300, 700);

        /// <summary>How long a ghost with empty hands stays when there is nothing to
        /// steal.</summary>
        public int emptyHandedTicks = 2500;

        /// <summary>What breaking the cloak costs the mage, of their mana.</summary>
        public float breakCloakMana = 0.15f;

        /// <summary>Buildings, by Def name, that break the cloak of a ghost gliding through them.
        /// Names, so that one the base mod renames is no XML error.</summary>
        public List<string> cloakBreakers;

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

        /// <summary>What this ghost takes, in silver; 0 until picked.</summary>
        public int lootValue;

        /// <summary>The cloak has broken and the ghost has not ticked since.</summary>
        public bool justUncloaked;

        /// <summary>Where the ghost really is, while it is saved as somewhere else
        /// (<see cref="Pawn_GhostThief.ExposeData"/>).</summary>
        public IntVec3 realCell = IntVec3.Invalid;

        /// <summary>The Break cloak button's last search (<see cref="BreakCloakOrder.Button"/>).
        /// Not saved: a loaded ghost looks afresh.</summary>
        internal Pawn searchedMage;
        internal string searchedWhyNot;
        internal Map searchedMap;
        internal int searchedFrame;

        public CompProperties_GhostThief Props => (CompProperties_GhostThief)props;

        /// <summary>The button looks for a mage again the next time it is asked for.</summary>
        public void ForgetSearch() => searchedMap = null;

        /// <summary>The ghost's numbers, for where there is no ghost at hand.</summary>
        public static CompProperties_GhostThief Numbers =>
            AethericWondersDefOf.AW_GhostThief.race.GetCompProperties<CompProperties_GhostThief>();

        /// <summary>Picked once, on arrival; a ghost from an older save picks when first
        /// asked.</summary>
        public int LootValue
        {
            get
            {
                if (lootValue <= 0)
                {
                    IntRange range = AethericWondersMod.Settings.GhostLoot(Props.lootValue);
                    lootValue = Rand.RangeInclusive(range.min, range.max);
                }
                return lootValue;
            }
        }

        private Pawn_GhostThief Ghost => (Pawn_GhostThief)parent;

        public override void Initialize(CompProperties properties)
        {
            base.Initialize(properties);
            resilience = Props.resilience;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                _ = LootValue;
            }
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
            Scribe_Values.Look(ref lootValue, "lootValue", 0);
            Scribe_Values.Look(ref justUncloaked, "justUncloaked", false);
            Scribe_Values.Look(ref realCell, "realCell", IntVec3.Invalid);
            Scribe_References.Look(ref target, "target");
            Scribe_References.Look(ref altar, "altar");
        }
    }
}
