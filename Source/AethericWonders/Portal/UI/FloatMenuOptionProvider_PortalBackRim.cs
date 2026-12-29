using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace AethericWonders
{
    /// <summary>The puddle is drawn wider than the cells it stands on. A right-click on its rim
    /// finds no portal there, and a drafted pawn then only gets the order to walk, with no menu.
    /// This offers there what the game offers on the cells themselves.</summary>
    public class FloatMenuOptionProvider_PortalBackRim : FloatMenuOptionProvider
    {
        private static readonly FloatMenuOptionProvider_EnterMapPortal Enter =
            new FloatMenuOptionProvider_EnterMapPortal();

        protected override bool Drafted => true;

        protected override bool Undrafted => true;

        protected override bool Multiselect => true;

        protected override bool MechanoidCanDo => true;

        public override IEnumerable<FloatMenuOption> GetOptions(FloatMenuContext context)
        {
            Building_PortalBack portalBack = GameComponent_Portal.Instance?.Trip?.portalBack;
            if (portalBack == null || !portalBack.Spawned || portalBack.Map != context.map
                // On its own cells the game offers it already.
                || context.ClickedThings.Contains(portalBack)
                || !IsDrawnAt(portalBack, context.clickPosition))
            {
                yield break;
            }
            foreach (FloatMenuOption option in Enter.GetOptionsFor((Thing)portalBack, context))
            {
                option.iconThing ??= portalBack;
                yield return option;
            }
        }

        private static bool IsDrawnAt(Thing thing, Vector3 place)
        {
            Vector2 half = thing.def.graphicData.drawSize / 2f;
            Vector3 centre = thing.DrawPos;
            return Math.Abs(place.x - centre.x) <= half.x && Math.Abs(place.z - centre.z) <= half.y;
        }
    }
}
