using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
namespace Mia
{
    public class PersonaWorker_Villain : MiaPersonaWorker
    {
        public override void OnEvent(Pawn pawn, PersonaEvent ev, object[] args)
        {
            if (pawn.Map == null) return;
            var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (ev == PersonaEvent.Kill || ev == PersonaEvent.Execution || ev == PersonaEvent.BadAction)
            {
                if (!comp.TryConsumePersonaActionCooldown(pawn, false)) return;
                ThingSetMakerParams parms = default(ThingSetMakerParams);
                parms.totalMarketValueRange = new FloatRange(200f, 600f);
                var things = ThingSetMakerDefOf.Reward_ItemsStandard.root.Generate(parms);
                things.RemoveAll(t => !MiaRewardWorker.IsItemAllowed(t.def));
                if (things.Count > 0)
                {
                    IntVec3 dropCenter = DropSafetyUtility.GetSafeDropCenter(pawn.Map, pawn.Position);
                    DropPodUtility.DropThingsNear(dropCenter, pawn.Map, things);
                    Messages.Message("Mia_Villain_Reward".Translate(), pawn, MessageTypeDefOf.PositiveEvent);
                }
            }
            else if (ev == PersonaEvent.GoodAction)
            {
                if (!comp.TryConsumePersonaActionCooldown(pawn, true)) return;
                pawn.Map.weatherManager.eventHandler.AddEvent(new WeatherEvent_LightningStrike(pawn.Map, pawn.Position));
                Messages.Message("Mia_Villain_Punish".Translate(), pawn, MessageTypeDefOf.NegativeEvent);
            }
        }
    }
}
