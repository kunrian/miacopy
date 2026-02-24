using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
namespace Mia
{
    public class PersonaWorker_Comedian : MiaPersonaWorker
    {
        private const int AuraInterval = 600; 
        public override void Tick(Pawn pawn)
        {
            base.Tick(pawn);
            if (pawn.Spawned && pawn.IsHashIntervalTick(AuraInterval))
            {
                if (pawn.Map == null || pawn.Downed || pawn.Dead) return;
                List<Pawn> pawns = pawn.Map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p != pawn && p.Position.InHorDistOf(pawn.Position, 10f))
                    {
                        p.needs.mood?.thoughts?.memories?.TryGainMemory(ThoughtDef.Named("Mia_ComedianJoke"));
                    }
                }
            }
        }
    }
}
