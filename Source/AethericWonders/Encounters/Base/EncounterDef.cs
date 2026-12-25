using System;
using System.Collections.Generic;
using Verse;

namespace AethericWonders
{
    /// <summary>At which end of the portal an encounter can happen.</summary>
    public enum EncounterEnds
    {
        Home,
        Away,
        Both
    }

    /// <summary>Settings for one kind of worker. Each worker has its own class, named in XML with
    /// the Class attribute.</summary>
    public class EncounterWorkerProperties
    {
        public virtual IEnumerable<string> ConfigErrors()
        {
            yield break;
        }
    }

    /// <summary>One kind of thing that can happen while a portal is open
    /// (specs/001-aether-portal/contracts/encounter-def.md). The label and description are shown in
    /// the mod options.</summary>
    public class EncounterDef : Def
    {
        public Type workerClass;

        /// <summary>Days the portal has been open, to average days between events at that age.</summary>
        public SimpleCurve averageDaysByAge;

        /// <summary>The chance is multiplied by these, for the altar's steps 0 to 3.</summary>
        public List<float> upgradeFactors;

        public EncounterEnds ends = EncounterEnds.Home;

        [MustTranslate]
        public string letterLabel;

        [MustTranslate]
        public string letterText;

        public LetterDef letterDef;

        public EncounterWorkerProperties workerProperties;

        [Unsaved(false)]
        private EncounterWorker worker;

        public EncounterWorker Worker
        {
            get
            {
                if (worker == null)
                {
                    worker = (EncounterWorker)Activator.CreateInstance(workerClass);
                    worker.def = this;
                }
                return worker;
            }
        }

        public float UpgradeFactor(int step)
        {
            if (upgradeFactors.NullOrEmpty())
            {
                return 1f;
            }
            return upgradeFactors[Math.Max(0, Math.Min(step, upgradeFactors.Count - 1))];
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (workerClass == null || !typeof(EncounterWorker).IsAssignableFrom(workerClass))
            {
                yield return "workerClass must be an EncounterWorker";
            }
            if (label.NullOrEmpty() || description.NullOrEmpty())
            {
                yield return "label and description are needed for the mod options";
            }
            if (averageDaysByAge == null || averageDaysByAge.PointsCount == 0)
            {
                yield return "averageDaysByAge is empty";
            }
            if (upgradeFactors != null && upgradeFactors.Count != 4)
            {
                yield return "upgradeFactors needs four numbers, for steps 0 to 3";
            }
            if (letterLabel.NullOrEmpty() || letterText.NullOrEmpty() || letterDef == null)
            {
                yield return "letterLabel, letterText and letterDef are needed";
            }
            if (workerProperties != null)
            {
                foreach (string error in workerProperties.ConfigErrors())
                {
                    yield return error;
                }
            }
        }
    }
}
