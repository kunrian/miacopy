using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Mia
{
    public class JobDriver_StoryFoodPirateEat : JobDriver
    {
        private Thing TargetFood => job?.targetA.Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil eat = new Toil();
            eat.defaultCompleteMode = ToilCompleteMode.Delay;
            eat.defaultDuration = MapComponent_MiaSetType.StoryFoodPirateEatJobTicks;
            eat.tickAction = delegate
            {
                pawn.pather?.StopDead();
                Thing food = TargetFood;
                if (food != null && food.Spawned)
                {
                    pawn.rotationTracker?.FaceCell(food.Position);
                }
            };
            eat.WithProgressBarToilDelay(TargetIndex.B);
            eat.AddFinishAction(delegate
            {
                if (ticksLeftThisToil > 0)
                {
                    return;
                }

                MapComponent_MiaSetType comp = pawn.MapHeld?.GetComponent<MapComponent_MiaSetType>();
                comp?.NotifyStoryFoodPirateEatCompleted(pawn, TargetFood);
            });
            yield return eat;
        }
    }
}
