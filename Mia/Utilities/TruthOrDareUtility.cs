using RimWorld;
using Verse;

namespace Mia
{
    public static class TruthOrDareUtility
    {
        private const int ExtraStacks = 1;
        private static GameConditionDef truthOrDareDef;

        public static void ApplyOpinionBoost(Pawn initiator, Pawn recipient, bool kindWords)
        {
            if (!IsEligiblePawn(initiator) || !IsEligiblePawn(recipient)) return;
            if (!IsTruthOrDareActive(initiator.Map) && !IsTruthOrDareActive(recipient.Map)) return;
            if (recipient.needs?.mood?.thoughts?.memories == null) return;

            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail(kindWords ? "KindWords" : "Insulted");
            if (thought == null) return;

            for (int i = 0; i < ExtraStacks; i++)
            {
                recipient.needs.mood.thoughts.memories.TryGainMemory(thought, initiator);
            }
        }

        private static bool IsEligiblePawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return false;
            return pawn.RaceProps != null && pawn.RaceProps.Humanlike;
        }

        private static bool IsTruthOrDareActive(Map map)
        {
            if (map?.gameConditionManager == null) return false;
            if (truthOrDareDef == null)
            {
                truthOrDareDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_TruthOrDare");
            }
            if (truthOrDareDef == null) return false;
            return map.gameConditionManager.ConditionIsActive(truthOrDareDef);
        }
    }
}
