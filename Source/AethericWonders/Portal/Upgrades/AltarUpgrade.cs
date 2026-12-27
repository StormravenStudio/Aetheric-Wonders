using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>One kind of material that an upgrade takes.</summary>
    public enum UpgradeMaterial
    {
        StoneBlocks,
        Magicyte,
        ManaCrystals
    }

    /// <summary>
    /// The upgrades of one altar (specs/001-aether-portal/data-model.md, Portal altar): the step
    /// reached, whether the next one is ordered, the materials brought for it and the work done.
    /// The materials come back if the order is cancelled or the altar is lost.
    /// </summary>
    public class AltarUpgrade : IExposable, IThingHolder
    {
        public static readonly UpgradeMaterial[] Materials =
        {
            UpgradeMaterial.StoneBlocks, UpgradeMaterial.Magicyte, UpgradeMaterial.ManaCrystals
        };

        private Building_PortalAltar altar;

        private int step;
        private bool ordered;
        private float workDone;
        private ThingOwner<Thing> held;

        public AltarUpgrade(Building_PortalAltar altar)
        {
            this.altar = altar;
            held = new ThingOwner<Thing>(this);
        }

        private PortalAltarExtension Numbers => altar.Numbers;

        public int MaxStep => Numbers.upgrades.Count;

        /// <summary>0 for an altar without upgrades.</summary>
        public int Step
        {
            get => step;
            set
            {
                Cancel(altar.MapHeld);
                step = Mathf.Clamp(value, 0, MaxStep);
            }
        }

        /// <summary>The next step is being built.</summary>
        public bool Ordered => ordered;

        public bool CanOrder => !ordered && step < MaxStep;

        /// <summary>What the next step costs, or null after the last one.</summary>
        public AltarUpgradeCost NextCost => step < MaxStep ? Numbers.upgrades[step] : null;

        public ThingOwner<Thing> Held => held;

        public bool HasAllMaterials => ordered && Materials.All(m => StillNeeded(m) == 0);

        /// <summary>The share of the work done, 0 to 1.</summary>
        public float WorkShare => NextCost == null || NextCost.work <= 0 ? 0f : Mathf.Clamp01(workDone / NextCost.work);

        /// <summary>What kind of upgrade material this is, if any. Unrefined magicyte is never
        /// counted as stone.</summary>
        public UpgradeMaterial? KindOf(ThingDef def)
        {
            if (def == Numbers.magicyte)
            {
                return UpgradeMaterial.Magicyte;
            }
            if (Numbers.manaCrystalKinds != null && Numbers.manaCrystalKinds.Contains(def))
            {
                return UpgradeMaterial.ManaCrystals;
            }
            if (def.IsWithinCategory(ThingCategoryDefOf.StoneBlocks))
            {
                return UpgradeMaterial.StoneBlocks;
            }
            return null;
        }

        /// <summary>How much of this kind the next step takes in all.</summary>
        public int Required(UpgradeMaterial kind)
        {
            AltarUpgradeCost cost = NextCost;
            if (cost == null)
            {
                return 0;
            }
            switch (kind)
            {
                case UpgradeMaterial.StoneBlocks:
                    return cost.stoneBlocks;
                case UpgradeMaterial.Magicyte:
                    return cost.rawMagicyte;
                default:
                    return cost.manaCrystals;
            }
        }

        public int HeldOf(UpgradeMaterial kind)
        {
            int count = 0;
            for (int i = 0; i < held.Count; i++)
            {
                if (KindOf(held[i].def) == kind)
                {
                    count += held[i].stackCount;
                }
            }
            return count;
        }

        public int StillNeeded(UpgradeMaterial kind) => Mathf.Max(0, Required(kind) - HeldOf(kind));

        public void Order()
        {
            if (CanOrder)
            {
                ordered = true;
                workDone = 0f;
            }
        }

        /// <summary>Takes back the order and puts down what was brought for it beside the altar, on
        /// <paramref name="map"/>.</summary>
        public void Cancel(Map map)
        {
            ordered = false;
            workDone = 0f;
            if (map != null && held.Count > 0)
            {
                held.TryDropAll(altar.Position, map, ThingPlaceMode.Near);
            }
        }

        /// <summary>Moves what is needed of the pawn's load into the altar. The rest stays with the
        /// pawn.</summary>
        public void TakeFrom(Pawn pawn)
        {
            Thing carried = pawn.carryTracker.CarriedThing;
            if (!ordered || carried == null || !(KindOf(carried.def) is UpgradeMaterial kind))
            {
                return;
            }
            int count = Mathf.Min(carried.stackCount, StillNeeded(kind));
            if (count > 0)
            {
                pawn.carryTracker.innerContainer.TryTransferToContainer(carried, held, count);
            }
        }

        /// <summary>Work on the step. With enough of it the materials are used up and the altar
        /// gains the step.</summary>
        public void DoWork(float amount)
        {
            if (!HasAllMaterials)
            {
                return;
            }
            workDone += amount;
            if (workDone < NextCost.work)
            {
                return;
            }
            held.ClearAndDestroyContents();
            ordered = false;
            workDone = 0f;
            step++;
            Messages.Message("AW_AltarUpgraded".Translate(step, MaxStep), altar, MessageTypeDefOf.PositiveEvent);
        }

        public IThingHolder ParentHolder => altar;

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        }

        public ThingOwner GetDirectlyHeldThings() => held;

        public void ExposeData()
        {
            Scribe_Values.Look(ref step, "step");
            Scribe_Values.Look(ref ordered, "ordered");
            Scribe_Values.Look(ref workDone, "work");
            Scribe_Deep.Look(ref held, "materials", this);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                held ??= new ThingOwner<Thing>(this);
            }
        }
    }
}
