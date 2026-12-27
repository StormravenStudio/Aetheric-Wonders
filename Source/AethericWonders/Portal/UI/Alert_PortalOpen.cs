using RimWorld;
using Verse;

namespace AethericWonders
{
    /// <summary>Stands in the alert list while a portal is open: the time left, and one click to
    /// the portal back. The game makes it by itself.</summary>
    public class Alert_PortalOpen : Alert
    {
        public Alert_PortalOpen()
        {
            defaultPriority = AlertPriority.Medium;
        }

        public override string GetJumpToTargetsText => "AW_PortalAlertJump".Translate();

        public override AlertReport GetReport()
        {
            Building_PortalBack portalBack = GameComponent_Portal.Instance?.Trip?.portalBack;
            if (portalBack == null || !portalBack.Spawned)
            {
                return false;
            }
            return AlertReport.CulpritIs(portalBack);
        }

        public override string GetLabel()
        {
            return "AW_PortalAlertLabel".Translate(TimeLeft());
        }

        public override TaggedString GetExplanation()
        {
            return "AW_PortalAlertText".Translate(TimeLeft());
        }

        // The game's own click reads the mouse event to step through several targets. There is
        // only one here.
        protected override void OnClick()
        {
            Building_PortalBack portalBack = GameComponent_Portal.Instance?.Trip?.portalBack;
            if (portalBack != null)
            {
                CameraJumper.TryJumpAndSelect(portalBack);
            }
        }

        private static string TimeLeft()
        {
            return (GameComponent_Portal.Instance?.Trip?.TicksLeft ?? 0).ToStringTicksToPeriod();
        }
    }
}
