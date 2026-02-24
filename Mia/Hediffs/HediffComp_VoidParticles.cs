using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class HediffCompProperties_VoidParticles : HediffCompProperties
    {
        public int tickInterval = 180;
        public float chancePerCheck = 0.45f;
        public float minScale = 0.28f;
        public float maxScale = 0.5f;

        public HediffCompProperties_VoidParticles()
        {
            compClass = typeof(HediffComp_VoidParticles);
        }
    }

    public class HediffComp_VoidParticles : HediffComp
    {
        private static readonly Color ParticleColor = new Color(0.62f, 0.33f, 0.88f);

        public HediffCompProperties_VoidParticles Props => (HediffCompProperties_VoidParticles)props;

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (Pawn == null || !Pawn.Spawned || Pawn.Map == null)
            {
                return;
            }

            int interval = Mathf.Max(1, Props.tickInterval);
            if (!Pawn.IsHashIntervalTick(interval) || !Rand.Chance(Props.chancePerCheck))
            {
                return;
            }

            float scale = Rand.Range(Props.minScale, Props.maxScale);
            Vector3 pos = Pawn.DrawPos + new Vector3(Rand.Range(-0.25f, 0.25f), 0f, Rand.Range(-0.25f, 0.25f));
            FleckCreationData data = FleckMaker.GetDataStatic(pos, Pawn.Map, FleckDefOf.DustPuffThick, scale);
            data.instanceColor = ParticleColor;
            data.rotationRate = Rand.Range(-40f, 40f);
            data.velocityAngle = Rand.Range(0, 360);
            data.velocitySpeed = Rand.Range(0.08f, 0.2f);
            Pawn.Map.flecks.CreateFleck(data);
        }
    }
}
