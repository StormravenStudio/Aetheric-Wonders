using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>"Break cloak" in the right-click menu of a cloaked ghost, for the selected mage.
    /// The game finds these classes itself, so no patch is needed.</summary>
    public class FloatMenuOptionProvider_BreakCloak : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;

        protected override bool Undrafted => true;

        protected override bool Multiselect => false;

        protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
        {
            Pawn mage = context.FirstSelectedPawn;
            if (!(clickedPawn is Pawn_GhostThief ghost) || !ghost.Cloaked || mage == null
                || !mage.IsColonistPlayerControlled || !BaseMod.Bridge.HasMana(mage))
            {
                return null;
            }
            string label = "AW_BreakCloak".Translate();
            string whyNot = BreakCloakOrder.WhyNot(mage, ghost);
            // A mage who is breaking another cloak may be sent to this one instead.
            return whyNot != null
                ? new FloatMenuOption(label + ": " + whyNot, null)
                : new FloatMenuOption(label, () => BreakCloakOrder.Order(mage, ghost));
        }
    }
}
