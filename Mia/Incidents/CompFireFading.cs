using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI; // Added for JobDef

namespace Mia
{
    public class CompProperties_FireFading : CompProperties
    {
        public float maxDays = 15f; // Used for success condition

        public CompProperties_FireFading()
        {
            compClass = typeof(CompFireFading);
        }
    }

    public class CompFireFading : ThingComp
    {
        public CompProperties_FireFading Props => (CompProperties_FireFading)props;
        public float totalDuration = 0f;
        public bool darknessTriggered = false;
        public bool successTriggered = false;

        public override void CompTick()
        {
            base.CompTick();
            
            // Check Refuelable
            var refuelable = parent.GetComp<CompRefuelable>();
            if (refuelable == null) return;

            // Success Check (12 days)
            if (refuelable.HasFuel)
            {
                totalDuration += 1f / 60000f;
                if (totalDuration >= 12f && !successTriggered && !darknessTriggered)
                {
                    TriggerSuccess();
                    return;
                }
            }
            else
            {
                // Fuel exhausted -> Darkness
                if (!darknessTriggered && !successTriggered)
                {
                    TriggerDarkness();
                }
            }
        }

        private void TriggerSuccess()
        {
            successTriggered = true;
            Find.LetterStack.ReceiveLetter("Mia_FireFading_Success_Label".Translate(), "Mia_FireFading_Success_Desc".Translate(), LetterDefOf.PositiveEvent, new LookTargets(parent));
            parent.Destroy();
        }

        private void TriggerDarkness()
        {
            if (darknessTriggered) return;
            darknessTriggered = true;
            
            if (parent.Map.gameConditionManager.ConditionIsActive(GameConditionDef.Named("Mia_FireFading_Darkness")))
            {
                 // Prevent duplicate conditions
                 return;
            }

            // Trigger 5 days of darkness
            var condition = GameConditionMaker.MakeCondition(GameConditionDef.Named("Mia_FireFading_Darkness"), 5 * 60000);
            parent.Map.gameConditionManager.RegisterCondition(condition);
            Find.LetterStack.ReceiveLetter("Mia_FireFading_Darkness_Label".Translate(), "Mia_FireFading_Darkness_Desc".Translate(), LetterDefOf.NegativeEvent, new LookTargets(parent));
            parent.Destroy();
        }

        public override string CompInspectStringExtra()
        {
            // Optional: show total duration progress?
            // "Mia_FireFading_TimeLeft" is handled by CompRefuelable (shows fuel time)
            return null;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref totalDuration, "totalDuration", 0f);
            Scribe_Values.Look(ref darknessTriggered, "darknessTriggered", false);
            Scribe_Values.Look(ref successTriggered, "successTriggered", false);
        }
    }
}
