using System;
using Verse;
using RimWorld;
namespace Mia
{
    public class PersonaWorker_RedShirt : MiaPersonaWorker
    {
        public override void OnEvent(Pawn pawn, PersonaEvent ev, object[] args)
        {
            if (ev == PersonaEvent.Death)
            {
                Map map = pawn.MapHeld;
                if (map != null)
                {
                    foreach (Pawn p in map.mapPawns.FreeColonistsSpawned)
                    {
                        if (p != pawn && !p.Dead)
                        {
                            p.health.AddHediff(HediffDef.Named("Mia_RedShirtSacrifice"));
                        }
                    }
                    Find.LetterStack.ReceiveLetter("Mia_RedShirt_SacrificeLabel".Translate(), "Mia_RedShirt_SacrificeDesc".Translate(), LetterDefOf.PositiveEvent, new LookTargets(map.mapPawns.FreeColonistsSpawned));
                }
            }
        }
    }
}
