using System;
using Verse;
using RimWorld;
namespace Mia
{
    public enum PersonaEvent
    {
        Kill,
        Execution,
        DamageTaken,
        WorkDone,
        Death,
        GoodAction,
        BadAction,
        SkillUsed
    }
    public class MiaPersonaWorker
    {
        public MiaPersonaDef def;
        public virtual void OnAssigned(Pawn pawn) 
        {
            if (def.associatedHediff != null)
            {
                pawn.health.AddHediff(def.associatedHediff);
            }
        }
        public virtual void OnUnassigned(Pawn pawn)
        {
            if (def.associatedHediff != null)
            {
                var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def.associatedHediff);
                if (hediff != null)
                {
                    pawn.health.RemoveHediff(hediff);
                }
            }
        }
        public virtual void OnEvent(Pawn pawn, PersonaEvent ev, object[] args) { }
        public virtual void Tick(Pawn pawn) 
        {
            if (def.associatedHediff != null && pawn.IsHashIntervalTick(600))
            {
                if (pawn.health != null && pawn.health.hediffSet != null && !pawn.health.hediffSet.HasHediff(def.associatedHediff))
                {
                    pawn.health.AddHediff(def.associatedHediff);
                }
            }
        }
    }
}
