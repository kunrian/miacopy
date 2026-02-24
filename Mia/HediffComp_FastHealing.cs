using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
namespace Mia
{
    public class HediffComp_FastHealing : HediffComp
    {
        public HediffCompProperties_FastHealing Props => (HediffCompProperties_FastHealing)props;
        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (Pawn.IsHashIntervalTick(Props.healIntervalTicks))
            {
                HealInjuries();
            }
        }
        private void HealInjuries()
        {
            List<Hediff_Injury> injuries = new List<Hediff_Injury>();
            Pawn.health.hediffSet.GetHediffs<Hediff_Injury>(ref injuries);
            if (injuries.Count > 0)
            {
                foreach (var injury in injuries)
                {
                    if (injury.CanHealNaturally())
                    {
                        injury.Heal(Props.healAmount);
                    }
                }
            }
        }
    }
    public class HediffCompProperties_FastHealing : HediffCompProperties
    {
        public int healIntervalTicks = 100;
        public float healAmount = 1.0f;
        public HediffCompProperties_FastHealing()
        {
            this.compClass = typeof(HediffComp_FastHealing);
        }
    }
}
