using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Mia
{
    public class FloatMenuOptionProvider_MiaAnimeCatTrade : FloatMenuOptionProvider
    {
        protected override bool Drafted => true;
        protected override bool Undrafted => true;
        protected override bool Multiselect => false;

        public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
        {
            bool isDoraCat = AnimeSetUtility.IsDoraTradeCat(clickedPawn);
            bool isLegendRabbit = AnimeSetUtility.IsLegendaryTrendRabbit(clickedPawn);
            if (!isDoraCat && !isLegendRabbit)
            {
                yield break;
            }

            Pawn actor = context?.FirstSelectedPawn;
            if (actor == null)
            {
                yield break;
            }

            if (context?.map == null)
            {
                yield break;
            }

            bool canReach = actor.CanReach(clickedPawn, PathEndMode.Touch, Danger.Deadly);
            MapComponent_MiaSetType mapComp = context.map.GetComponent<MapComponent_MiaSetType>();

            if (isDoraCat)
            {
                if (!canReach)
                {
                    yield return new FloatMenuOption("Mia_Anime_Trade_Option_OpenTrade".Translate() + ": " + "NoPath".Translate().CapitalizeFirst(), null);
                }
                else
                {
                    string failReason = null;
                    bool canQueueTalk = mapComp != null && mapComp.CanQueueAnimeDoraTradeTalk(clickedPawn, actor, out failReason);
                    if (!canQueueTalk)
                    {
                        yield return new FloatMenuOption("Mia_Anime_Trade_Option_OpenTrade".Translate() + ": " + (failReason ?? "Mia_Anime_Trade_Unavailable".Translate()), null);
                    }
                    else
                    {
                        FloatMenuOption doraTrade = new FloatMenuOption("Mia_Anime_Trade_Option_OpenTrade".Translate(), delegate
                        {
                            mapComp.TryQueueAnimeDoraTradeTalk(clickedPawn, actor, showMessage: true);
                        }, MenuOptionPriority.InitiateSocial, null, clickedPawn);
                        yield return FloatMenuUtility.DecoratePrioritizedTask(doraTrade, actor, clickedPawn);
                    }
                }
            }

            if (isLegendRabbit)
            {
                if (!canReach)
                {
                    yield return new FloatMenuOption("Mia_Event_Anime_GreenLightDance_Option_Talk".Translate() + ": " + "NoPath".Translate().CapitalizeFirst(), null);
                }
                else
                {
                    MapComponent_MiaSetType setComp = context.map.GetComponent<MapComponent_MiaSetType>();
                    string failReason = null;
                    bool canStartDance = setComp != null && setComp.CanQueueAnimeGreenLightDanceTalk(clickedPawn, actor, out failReason);
                    if (!canStartDance)
                    {
                        yield return new FloatMenuOption("Mia_Event_Anime_GreenLightDance_Option_Talk".Translate() + ": " + (failReason ?? "Mia_Event_Anime_GreenLightDance_Unavailable".Translate()), null);
                    }
                    else
                    {
                        FloatMenuOption danceOption = new FloatMenuOption("Mia_Event_Anime_GreenLightDance_Option_Talk".Translate(), delegate
                        {
                            setComp.TryQueueAnimeGreenLightDanceTalk(clickedPawn, actor, showMessage: true);
                        }, MenuOptionPriority.InitiateSocial, null, clickedPawn);
                        yield return FloatMenuUtility.DecoratePrioritizedTask(danceOption, actor, clickedPawn);
                    }
                }
            }

            string dismissFailReason = null;
            if (mapComp == null || !mapComp.CanDismissAnimeNpc(clickedPawn, out dismissFailReason))
            {
                yield return new FloatMenuOption("Mia_Anime_Npc_Option_SendAway".Translate() + ": " + (dismissFailReason ?? "Mia_Event_Anime_GreenLightDance_Unavailable".Translate()), null);
            }
            else
            {
                FloatMenuOption dismissOption = new FloatMenuOption("Mia_Anime_Npc_Option_SendAway".Translate(), delegate
                {
                    mapComp.TryDismissAnimeNpc(clickedPawn, true);
                }, MenuOptionPriority.Default, null, clickedPawn);
                yield return FloatMenuUtility.DecoratePrioritizedTask(dismissOption, actor, clickedPawn);
            }
        }
    }
}
