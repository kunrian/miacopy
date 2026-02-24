using Verse;
using RimWorld;

namespace Mia
{
    public class HediffCompProperties_RandomMentalBreak : HediffCompProperties
    {
        public float mtbDays = 1f;

        public HediffCompProperties_RandomMentalBreak()
        {
            compClass = typeof(HediffComp_RandomMentalBreak);
        }
    }

    public class HediffComp_RandomMentalBreak : HediffComp
    {
        public HediffCompProperties_RandomMentalBreak Props => (HediffCompProperties_RandomMentalBreak)props;

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (!Pawn.InMentalState && Pawn.Spawned && Rand.MTBEventOccurs(Props.mtbDays, 60000f, 1f))
            {
                if (Pawn.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_Psychotic, "Mia_Terrazine_MentalBreak".Translate(), true, false, false, null, false, false, false))
                {
                    // Success
                }
            }
        }
    }
}