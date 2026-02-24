using RimWorld;
using Verse;
using UnityEngine; // Added for Mathf

namespace Mia
{
    public class IncidentWorker_TerrazineEruption : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            return map.listerThings.ThingsOfDef(ThingDefOf.SteamGeyser).Count > 0;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            
            int duration = Mathf.RoundToInt(def.durationDays.RandomInRange * 60000);
            var condition = GameConditionMaker.MakeCondition(GameConditionDef.Named("Mia_TerrazineEruption"), duration);
            map.gameConditionManager.RegisterCondition(condition);

            SendStandardLetter(parms, null);
            return true;
        }
    }
}