using RimWorld;
using Verse;

namespace Mia
{
    public class GameCondition_TruthOrDare : GameCondition
    {
        private const int PartyRetryInterval = 1000;
        private bool partyTriggered;
        private int nextPartyTryTick = -1;

        public override void Init()
        {
            base.Init();
            TryStartParty();
            nextPartyTryTick = Find.TickManager.TicksGame + PartyRetryInterval;
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            if (partyTriggered) return;

            int ticks = Find.TickManager.TicksGame;
            if (ticks < nextPartyTryTick) return;

            TryStartParty();
            nextPartyTryTick = ticks + PartyRetryInterval;
        }

        private void TryStartParty()
        {
            Map map = SingleMap;
            if (map == null) return;

            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("Party");
            if (def?.Worker == null) return;

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, map);
            parms.forced = true;

            if (def.Worker.TryExecute(parms))
            {
                partyTriggered = true;
            }
        }
    }
}
