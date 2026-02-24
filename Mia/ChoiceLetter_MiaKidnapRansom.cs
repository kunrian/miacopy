using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class ChoiceLetter_MiaKidnapRansom : ChoiceLetter
    {
        public Map map;
        public Pawn kidnapped;
        public int fee;

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (ArchivedOnly)
                {
                    yield return Option_Close;
                    yield break;
                }

                if (kidnapped != null && kidnapped.Spawned && kidnapped.MapHeld != null && Option_JumpToLocation != null)
                {
                    yield return Option_JumpToLocation;
                }

                DiaOption pay = new DiaOption("Mia_Kidnap_Transaction_Option_Pay".Translate(fee.ToString()));
                pay.action = delegate
                {
                    GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
                    if (comp != null && comp.ResolveKidnapTransaction(kidnapped, true, fee))
                    {
                        Find.LetterStack.RemoveLetter(this);
                    }
                };
                pay.resolveTree = true;
                if (map == null || !TradeUtility.ColonyHasEnoughSilver(map, fee))
                {
                    pay.Disable("NeedSilverLaunchable".Translate(fee.ToString()));
                }
                yield return pay;

                DiaOption refuse = new DiaOption("Mia_Kidnap_Transaction_Option_Refuse".Translate());
                refuse.action = delegate
                {
                    GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
                    if (comp != null && comp.ResolveKidnapTransaction(kidnapped, false, fee))
                    {
                        Find.LetterStack.RemoveLetter(this);
                    }
                };
                refuse.resolveTree = true;
                yield return refuse;

                yield return Option_Postpone;
            }
        }

        public override bool CanShowInLetterStack
        {
            get
            {
                if (!base.CanShowInLetterStack)
                {
                    return false;
                }

                if (map == null || kidnapped == null || !Find.Maps.Contains(map))
                {
                    return false;
                }

                GameComponent_MiaInterest comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
                return comp != null && comp.HasKidnapInfo(kidnapped);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref kidnapped, "kidnapped");
            Scribe_Values.Look(ref fee, "fee", 0);
            MiaLetterIdUtility.EnsureValidIdForLoad(this);
        }
    }
}
