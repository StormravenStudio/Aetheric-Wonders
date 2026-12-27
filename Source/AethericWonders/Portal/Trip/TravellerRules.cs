using RimWorld;
using Verse;
using Verse.AI;

namespace AethericWonders
{
    /// <summary>Who can travel (specs/001-aether-portal/data-model.md). The one place that
    /// decides, for the send window, the right-click option and the group job.</summary>
    public static class TravellerRules
    {
        /// <summary>Colonists and slaves, downed or not, and colony animals a group can lead.
        /// A refusal always carries its reason. Whether the pawn can reach the portal is not
        /// asked here.</summary>
        public static AcceptanceReport CanTravel(Pawn pawn)
        {
            if (pawn.Dead)
            {
                return Refuse("AW_CannotSend_Dead");
            }
            if (pawn.Faction != Faction.OfPlayer || pawn.IsPrisoner)
            {
                return Refuse(pawn.IsAnimal ? "AW_CannotSend_NotColonyAnimal" : "AW_CannotSend_NotOwnPeople");
            }
            if (pawn.IsQuestLodger() || pawn.IsQuestHelper())
            {
                return Refuse("AW_CannotSend_NotOwnPeople");
            }
            if (pawn.RaceProps.Humanlike)
            {
                if (pawn.IsSubhuman)
                {
                    return Refuse("AW_CannotSend_NotOwnPeople");
                }
            }
            else if (!pawn.IsAnimal)
            {
                // Mechanoids, the base mod's golems and vehicles.
                return Refuse("AW_CannotSend_Machine");
            }
            else if (!pawn.RaceProps.allowedOnCaravan)
            {
                return Refuse("AW_CannotSend_CannotBeLed");
            }
            // To the game a crying or giggling baby is in a state of mind too, but nothing is out
            // of control. Asked by class, so that no Def of Biotech is named.
            if (pawn.InMentalState && !(pawn.MentalState is MentalState_BabyFit))
            {
                return Refuse("AW_CannotSend_MentalState");
            }
            return true;
        }

        private static AcceptanceReport Refuse(string key)
        {
            return key.Translate().Resolve();
        }
    }
}
