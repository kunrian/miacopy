using System;
using Verse;
using RimWorld;
namespace Mia
{
    public class HediffCompProperties_MiaPersonaTick : HediffCompProperties
    {
        public HediffCompProperties_MiaPersonaTick()
        {
            compClass = typeof(HediffComp_MiaPersonaTick);
        }
    }
    public class HediffComp_MiaPersonaTick : HediffComp
    {
        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (Pawn.Spawned && Pawn.IsHashIntervalTick(60))
            {
                if (Current.Game == null) return;
                if (Find.Storyteller?.def?.defName != "Mia") return;
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp == null) return;
                var persona = comp.GetPersona(Pawn);
                if (persona != null)
                {
                    persona.Worker.Tick(Pawn);
                }
                else
                {
                    Pawn.health.RemoveHediff(parent);
                }
            }
        }
    }
}
