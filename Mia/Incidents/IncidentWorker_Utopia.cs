using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class IncidentWorker_Utopia : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            return map.mapPawns.FreeColonistsSpawnedCount > 0;
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;

            if (colonists.Count == 0) return false;

            foreach (Pawn p in colonists)
            {
                p.needs.mood.thoughts.memories.TryGainMemory(ThoughtDef.Named("Mia_Utopia_Virtue"));
                
                // Add or refresh Hediff for work speed
                var hediff = p.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("Mia_Utopia_Buff"));
                if (hediff != null)
                {
                    p.health.RemoveHediff(hediff);
                }
                p.health.AddHediff(HediffDef.Named("Mia_Utopia_Buff"));
            }

            SendStandardLetter(parms, null);
            return true;
        }
    }
}