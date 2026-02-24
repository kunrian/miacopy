using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
namespace Mia
{
    [HarmonyPatch(typeof(MapInterface), "MapInterfaceOnGUI_BeforeMainTabs")]
    public static class MiaOverlay
    {
        private static readonly Vector2 BarSize = new Vector2(200f, 24f);
        private const float HighDifficultyThreatScaleCap = 5f;
        private static bool isDragging;
        private static Vector2 dragOffset;

        private static bool HasValidSavedPos(float x, float y)
        {
            return x >= 0f && y >= 0f;
        }

        private static Vector2 ResolveOverlayPos(GameComponent_MiaInterest comp)
        {
            if (comp == null)
            {
                return GetDefaultBarPos();
            }

            if (MiaSettings.overlayResetPending)
            {
                Vector2 defaultPos = GetDefaultBarPos();
                MiaSettings.overlayGlobalPosX = defaultPos.x;
                MiaSettings.overlayGlobalPosY = defaultPos.y;
                comp.overlayPosX = defaultPos.x;
                comp.overlayPosY = defaultPos.y;
                MiaSettings.overlayResetPending = false;
                LoadedModManager.GetMod<MiaMod>()?.WriteSettings();
                return defaultPos;
            }

            if (HasValidSavedPos(MiaSettings.overlayGlobalPosX, MiaSettings.overlayGlobalPosY))
            {
                return new Vector2(MiaSettings.overlayGlobalPosX, MiaSettings.overlayGlobalPosY);
            }

            if (HasValidSavedPos(comp.overlayPosX, comp.overlayPosY))
            {
                SaveGlobalOverlayPos(comp.overlayPosX, comp.overlayPosY);
                return new Vector2(comp.overlayPosX, comp.overlayPosY);
            }

            return GetDefaultBarPos();
        }

        private static void SaveGlobalOverlayPos(float x, float y)
        {
            if (!HasValidSavedPos(x, y))
            {
                return;
            }

            if (Mathf.Abs(MiaSettings.overlayGlobalPosX - x) < 0.01f &&
                Mathf.Abs(MiaSettings.overlayGlobalPosY - y) < 0.01f)
            {
                return;
            }

            MiaSettings.overlayGlobalPosX = x;
            MiaSettings.overlayGlobalPosY = y;
            LoadedModManager.GetMod<MiaMod>()?.WriteSettings();
        }

        private static Vector2 GetDefaultBarPos()
        {
            return new Vector2(UI.screenWidth - BarSize.x - 10f, 70f);
        }
        private static string GetStageLabel(InterestStage stage)
        {
             switch(stage)
             {
                 case InterestStage.DeepSleep: return "Mia_DeepSleep".Translate();
                 case InterestStage.Drowsy: return "Mia_Drowsy".Translate();
                 case InterestStage.Attentive: return "Mia_Attentive".Translate();
                 case InterestStage.Playful: return "Mia_Playful".Translate();
                 case InterestStage.Zoomies: return "Mia_Zoomies".Translate();
                 case InterestStage.Fury: return "Mia_Fury".Translate();
                 default: return stage.ToString();
             }
        }
        private static string GetStageEffectText(GameComponent_MiaInterest comp)
        {
            if (comp.isCrazyMode)
            {
                int remaining = comp.crazyAttacksRemaining;
                return "Mia_StageEffect_Crazy".Translate(MiaSettings.crazyEventIntervalHours.ToString("F0"), remaining);
            }
            InterestStage stage = comp.CurrentStage;
            if (comp.isFuryMode)
            {
                return "Mia_StageEffect_Fury".Translate(MiaSettings.furyEventIntervalHours.ToString("F0"));
            }
            switch (stage)
            {
                case InterestStage.DeepSleep:
                    return "Mia_StageEffect_DeepSleep".Translate(
                        MiaSettings.deepSleepGrumpinessThresholdDays.ToString("F0"),
                        MiaSettings.deepSleepGrumpinessInterestGain.ToString("F0"),
                        MiaSettings.deepSleepGrumpinessRaidMultiplier.ToString("F1")
                    );
                case InterestStage.Drowsy:
                    return "Mia_StageEffect_Drowsy".Translate();
                case InterestStage.Attentive:
                    return "Mia_StageEffect_Attentive".Translate();
                case InterestStage.Playful:
                    return "Mia_StageEffect_Playful".Translate();
                case InterestStage.Zoomies:
                    int ticksNow = Find.TickManager.TicksGame;
                    int zoomiesDurationTicks = Mathf.RoundToInt(MiaSettings.zoomiesDurationDays * 60000f);
                    string baseText = GetZoomiesBaseText();
                    if (comp.zoomiesStartTick > 0)
                    {
                        int elapsedTicks = ticksNow - comp.zoomiesStartTick;
                        int remainingTicks = Mathf.Max(0, zoomiesDurationTicks - elapsedTicks);
                        float remainingDays = remainingTicks / 60000f; 
                        return baseText + "Mia_StageEffect_ZoomiesRemaining".Translate(remainingDays.ToString("F1"), MiaSettings.zoomiesInterestPenalty.ToString("F0"));
                    }
                    return baseText + "Mia_StageEffect_ZoomiesDuration".Translate(MiaSettings.zoomiesDurationDays.ToString("F1"), MiaSettings.zoomiesInterestPenalty.ToString("F0"));
                default:
                    return string.Empty;
            }
        }
        private static string GetZoomiesBaseText()
        {
            var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            int minTotal = Mathf.Max(1, MiaSettings.zoomiesTotalRaidsMin);
            int maxTotal = Mathf.Max(minTotal, MiaSettings.zoomiesTotalRaidsMax);
            if (comp != null && comp.ZoomiesPlannedTotalRaids > 0)
            {
                return "Mia_StageEffect_Zoomies".Translate(comp.ZoomiesPlannedTotalRaids.ToString(), comp.ZoomiesPendingRaidsForDisplay.ToString());
            }
            return "Mia_StageEffect_Zoomies".Translate($"{minTotal}-{maxTotal}", "-");
        }
        private static float animatedFillPercent = 0f;
        private static string cachedTooltip = "";
        private static bool wasMouseOverOverlay;
        private static readonly int OverlayTooltipID = GenText.StableStringHash("MiaOverlayTooltip");
        [HarmonyPostfix]
        public static void DrawOverlay()
        {
            if (Current.Game == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null) return;
            if (Find.Storyteller.def.defName != "Mia") return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;

            if (!isDragging)
            {
                Vector2 resolvedPos = ResolveOverlayPos(comp);
                comp.overlayPosX = resolvedPos.x;
                comp.overlayPosY = resolvedPos.y;
            }

            Vector2 pos = new Vector2(Mathf.Round(comp.overlayPosX), Mathf.Round(comp.overlayPosY));
            float maxX = Mathf.Max(0f, UI.screenWidth - BarSize.x);
            float maxY = Mathf.Max(0f, UI.screenHeight - (BarSize.y + 20f));
            pos.x = Mathf.Clamp(pos.x, 0f, maxX);
            pos.y = Mathf.Clamp(pos.y, 0f, maxY);
            comp.overlayPosX = pos.x;
            comp.overlayPosY = pos.y;
            if (!isDragging && HasValidSavedPos(MiaSettings.overlayGlobalPosX, MiaSettings.overlayGlobalPosY))
            {
                SaveGlobalOverlayPos(pos.x, pos.y);
            }
            float interest = comp.interestLevel;
            InterestStage stage = comp.CurrentStage;
            string stageLabel;
            if (comp.isPreparationMode)
            {
                stageLabel = "Mia_PrepMode_Status".Translate();
            }
            else
            {
                stageLabel = comp.isCrazyMode ? "Mia_Crazy".Translate() : GetStageLabel(stage);
            }
            Rect rect = new Rect(pos, BarSize);
            Rect hitRect = new Rect(pos.x, pos.y, BarSize.x, BarSize.y + 20f);
            Event e = Event.current;
            if (e != null)
            {
                if (e.type == EventType.MouseDown && e.button == 1 && hitRect.Contains(e.mousePosition))
                {
                    OpenContextMenu(comp);
                    e.Use();
                }
                else if (e.type == EventType.MouseDown && e.button == 0 && hitRect.Contains(e.mousePosition))
                {
                    isDragging = true;
                    dragOffset = e.mousePosition - pos;
                    e.Use();
                }
                else if (isDragging && e.type == EventType.MouseDrag && e.button == 0)
                {
                    Vector2 newPos = e.mousePosition - dragOffset;
                    newPos.x = Mathf.Clamp(newPos.x, 0f, UI.screenWidth - BarSize.x);
                    newPos.y = Mathf.Clamp(newPos.y, 0f, UI.screenHeight - BarSize.y);
                    comp.overlayPosX = newPos.x;
                    comp.overlayPosY = newPos.y;
                    rect.position = newPos;
                    e.Use();
                }
                else if (isDragging && e.type == EventType.MouseUp && e.button == 0)
                {
                    isDragging = false;
                    SaveGlobalOverlayPos(comp.overlayPosX, comp.overlayPosY);
                    e.Use();
                }
            }
            float targetFillPercent;
            if (comp.isPreparationMode)
            {
                float total = MiaSettings.preparationModeDays * 60000f;
                float remaining = Mathf.Max(0, comp.preparationEndTick - Find.TickManager.TicksGame);
                targetFillPercent = 1f - (remaining / total);
            }
            else
            {
                targetFillPercent = interest / 100f;
            }
            animatedFillPercent = Mathf.Lerp(animatedFillPercent, targetFillPercent, 0.1f);
            Color barColor = comp.isPreparationMode ? Color.gray : GetColorForStage(stage);
            Widgets.DrawBoxSolid(rect, new Color(0.2f, 0.2f, 0.2f, 0.85f));
            Rect barRect = rect.ContractedBy(2f);
            barRect.width *= animatedFillPercent;
            Widgets.DrawBoxSolid(barRect, barColor);
            Widgets.DrawBox(rect, 1);
            Text.Anchor = TextAnchor.MiddleCenter;
            Text.Font = GameFont.Small;
            string label = "Mia_Overlay_Label".Translate(stageLabel);
            GUI.color = Color.white;
            Widgets.Label(rect, label);
            if (comp.isPreparationMode)
            {
                int ticksLeft = comp.preparationEndTick - Find.TickManager.TicksGame;
                float daysLeft = Mathf.Max(0f, ticksLeft / 60000f);
                string prepInfo = "Mia_PrepMode_Timer".Translate(daysLeft.ToString("F1"));
                Rect timerRect = new Rect(rect.x, rect.y + rect.height, rect.width, 20f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperCenter;
                Widgets.Label(timerRect, prepInfo);
                Text.Font = GameFont.Small;
            }
            else
            {
                MiaSetType currentSetType = MiaSetType.Standard;
                float setRemainingDays = 0f;
                string setTypeLabel = "Mia_SetType_Standard".Translate();
                if (Find.CurrentMap != null)
                {
                    var mapComp = Find.CurrentMap.GetComponent<MapComponent_MiaSetType>();
                    if (mapComp != null)
                    {
                        currentSetType = mapComp.currentSetType;
                        setTypeLabel = comp.GetSetTypeLabel(currentSetType);
                        setRemainingDays = Mathf.Max(0f, (mapComp.setStartTick + mapComp.setDurationTicks - Find.TickManager.TicksGame) / 60000f);
                    }
                }
                string setInfo = "Mia_Overlay_SetInfo".Translate(setTypeLabel, setRemainingDays.ToString("F1"));
                Rect setRect = new Rect(rect.x, rect.y + rect.height, rect.width, 20f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperCenter;
                Widgets.Label(setRect, setInfo);
                Text.Font = GameFont.Small;
            }
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            bool isOver = Mouse.IsOver(hitRect);
            if (isOver)
            {
                if (comp.isPreparationMode)
                {
                    cachedTooltip = GetPreparationTooltip(comp);
                }
                else if (!wasMouseOverOverlay || string.IsNullOrEmpty(cachedTooltip))
                {
                    MiaSetType currentSetType = MiaSetType.Standard;
                    float setRemainingDays = 0f;
                    string setTypeLabel = "Mia_SetType_Standard".Translate();
                    string setDesc = "Mia_SetType_StandardDesc".Translate();
                    if (Find.CurrentMap != null)
                    {
                        var mapComp = Find.CurrentMap.GetComponent<MapComponent_MiaSetType>();
                        if (mapComp != null)
                        {
                            currentSetType = mapComp.currentSetType;
                            setTypeLabel = comp.GetSetTypeLabel(currentSetType);
                            setRemainingDays = Mathf.Max(0f, (mapComp.setStartTick + mapComp.setDurationTicks - Find.TickManager.TicksGame) / 60000f);
                            setDesc = comp.GetSetTypeDescription(currentSetType);
                        }
                    }
                    cachedTooltip = GetTooltip(stageLabel, comp, setTypeLabel, setRemainingDays, setDesc);
                }
                wasMouseOverOverlay = true;
            }
            else
            {
                wasMouseOverOverlay = false;
            }
            TooltipHandler.TipRegion(hitRect, new TipSignal(cachedTooltip, OverlayTooltipID));
        }
        private static string GetPreparationTooltip(GameComponent_MiaInterest comp)
        {
            int ticksLeft = Mathf.Max(0, comp.preparationEndTick - Find.TickManager.TicksGame);
            float daysLeft = Mathf.Max(0f, ticksLeft / 60000f);
            string tip = "Mia_Overlay_Tooltip_Prep".Translate(daysLeft.ToString("F1"));
            tip += "Mia_Overlay_Tooltip_PrepHidden".Translate();
            tip += "Mia_Overlay_Tooltip_PrepActions".Translate();
            return tip;
        }
        private static void OpenContextMenu(GameComponent_MiaInterest comp)
        {
            var options = new List<FloatMenuOption>();
            if (comp.isPreparationMode)
            {
                options.Add(new FloatMenuOption("Mia_Menu_EndPrep".Translate(), () => comp.EndPreparationMode()));
            }
            else
            {
                string optionLabel = "Mia_Menu_OfferTribute".Translate(MiaSettings.offeringSilverCost, Mathf.Abs(MiaSettings.offeringInterestDelta).ToString("F0"), comp.interestLevel.ToString("F1"));
                options.Add(new FloatMenuOption(optionLabel, () => TrySootheWithOffering(comp)));
                options.Add(new FloatMenuOption("Mia_Menu_Sacrifice".Translate(comp.interestLevel.ToString("F1")), () => OpenSacrificeMenu(comp)));
                if (Find.CurrentMap != null && Find.CurrentMap.IsPlayerHome)
                {
                    options.Add(new FloatMenuOption("Mia_Menu_SwitchSet".Translate(MiaSettings.setTypeSwitchCost), () => OpenSetTypeSwitchMenu(comp, Find.CurrentMap)));
                }
            }
            options.Add(new FloatMenuOption("Mia_Menu_StorytellerGuide".Translate(), () =>
            {
                Find.WindowStack.Add(new Dialog_MiaStorytellerGuide());
            }));
            Find.WindowStack.Add(new FloatMenu(options));
        }
        private static void OpenDevStatusMenu(GameComponent_MiaInterest comp)
        {
             var options = new List<FloatMenuOption>();
             foreach (MiaStatusType status in System.Enum.GetValues(typeof(MiaStatusType)))
             {
                 options.Add(new FloatMenuOption(status.ToString(), delegate
                 {
                     comp.currentStatus = status;
                     if (status != MiaStatusType.None)
                         comp.statusEndTick = Find.TickManager.TicksGame + 60000;
                 }));
             }
             Find.WindowStack.Add(new FloatMenu(options));
        }
        private static void OpenSetTypeSwitchMenu(GameComponent_MiaInterest comp, Map map)
        {
            var mapComp = map.GetComponent<MapComponent_MiaSetType>();
            if (mapComp == null) return;
            var options = new List<FloatMenuOption>();
            foreach (MiaSetType type in System.Enum.GetValues(typeof(MiaSetType)))
            {
                if (type == mapComp.currentSetType) continue;
                string label = comp.GetSetTypeLabel(type);
                string desc = comp.GetSetTypeDescription(type);
                options.Add(new FloatMenuOption($"{label}\n{desc}", () => mapComp.ManualSwitchSetType(type), MenuOptionPriority.Default, null, null, 0f, null, null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
        private static void OpenSacrificeMenu(GameComponent_MiaInterest comp)
        {
            if (comp == null) return;
            if (Current.Game == null) return;
            if (comp.isFuryMode || comp.isCrazyMode)
            {
                Messages.Message("Mia_Msg_FuryNoSacrifice".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Map map = Find.AnyPlayerHomeMap;
            if (map == null || map.mapPawns == null)
            {
                Messages.Message("Mia_Msg_NoHomeMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            const float prisonerGain = 25f;
            const float slaveGain = 35f;
            var pawns = map.mapPawns.AllPawnsSpawned;
            var options = new List<FloatMenuOption>();
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p == null) continue;
                if (p.Dead) continue;
                if (p.IsPrisonerOfColony)
                {
                    options.Add(new FloatMenuOption("Mia_Menu_Sacrifice_Prisoner".Translate(p.LabelShort, prisonerGain.ToString("F0")), () => TrySacrificePawn(comp, p, prisonerGain)));
                }
                else if (p.IsSlaveOfColony)
                {
                    options.Add(new FloatMenuOption("Mia_Menu_Sacrifice_Slave".Translate(p.LabelShort, slaveGain.ToString("F0")), () => TrySacrificePawn(comp, p, slaveGain)));
                }
            }
            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("Mia_Menu_NoSacrificeTargets".Translate(), null));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }
        private static void TrySacrificePawn(GameComponent_MiaInterest comp, Pawn pawn, float interestGain)
        {
            if (comp == null || pawn == null) return;
            if (pawn.Dead) return;
            if (comp.isFuryMode || comp.isCrazyMode) return;
            if (!pawn.Spawned)
            {
                Messages.Message("Mia_Msg_TargetNotOnMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            pawn.Kill(null);
            comp.AddInterest(interestGain, "Mia_History_Sacrifice".Translate());
            Messages.Message("Mia_Msg_SacrificeSuccess".Translate(interestGain.ToString("F0")), MessageTypeDefOf.PositiveEvent, false);
        }
        private static void TrySootheWithOffering(GameComponent_MiaInterest comp)
        {
            if (comp == null) return;
            if (Current.Game == null) return;
            if (comp.isFuryMode || comp.isCrazyMode)
            {
                Messages.Message("Mia_Msg_FuryNoTribute".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Map map = Find.AnyPlayerHomeMap;
            if (map == null)
            {
                Messages.Message("Mia_Msg_NoHomeMap".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            int silverCost = MiaSettings.offeringSilverCost;
            float interestDelta = MiaSettings.offeringInterestDelta;
            if (!TryConsumeThing(map, ThingDefOf.Silver, silverCost))
            {
                Messages.Message("Mia_Msg_NotEnoughSilver".Translate(silverCost), MessageTypeDefOf.RejectInput, false);
                return;
            }
            comp.AddInterest(interestDelta, "Mia_History_OfferTribute".Translate());
            Messages.Message("Mia_Msg_TributeSuccess".Translate(), MessageTypeDefOf.PositiveEvent, false);
        }
        private static bool TryConsumeThing(Map map, ThingDef def, int count)
        {
            if (map == null || def == null || count <= 0) return false;
            if (map.listerThings == null) return false;
            int remaining = count;
            var things = map.listerThings.ThingsOfDef(def);
            for (int i = things.Count - 1; i >= 0 && remaining > 0; i--)
            {
                Thing thing = things[i];
                if (thing == null) continue;
                int take = Mathf.Min(remaining, thing.stackCount);
                Thing split = take == thing.stackCount ? thing : thing.SplitOff(take);
                split.Destroy(DestroyMode.Vanish);
                remaining -= take;
            }
            return remaining <= 0;
        }
        private static Color GetColorForStage(InterestStage stage)
        {
            switch (stage)
            {
                case InterestStage.DeepSleep: return new Color(0.6f, 0.6f, 0.6f); 
                case InterestStage.Drowsy: return new Color(0.3f, 0.8f, 1f); 
                case InterestStage.Attentive: return new Color(0.3f, 0.9f, 0.3f); 
                case InterestStage.Playful: return new Color(1f, 0.6f, 0.2f); 
                case InterestStage.Zoomies: return new Color(1f, 0.3f, 0.3f); 
                case InterestStage.Fury: return new Color(0.9f, 0.3f, 0.9f); 
                default: return Color.white;
            }
        }
        private static string GetTooltip(string stageLabel, GameComponent_MiaInterest comp, string setLabel, float setRemainingDays, string setDesc)
        {
            string baseTip = "Mia_Overlay_Tooltip_Base".Translate(stageLabel, comp.interestLevel.ToString("F1"), comp.GetInterestTrend());
            baseTip += "Mia_Overlay_Tooltip_Set".Translate(setLabel, setRemainingDays.ToString("F1"), setDesc);
            float eventMultiplier = 1f;
            InterestStage stage = comp.CurrentStage;
            switch (stage)
            {
                case InterestStage.DeepSleep:
                    eventMultiplier = 0.3f * MiaSettings.baseEventMultiplier;
                    break;
                case InterestStage.Drowsy:
                    eventMultiplier = 0.7f * MiaSettings.baseEventMultiplier;
                    break;
                case InterestStage.Attentive:
                    eventMultiplier = 1.2f * MiaSettings.baseEventMultiplier;
                    break;
                case InterestStage.Playful:
                    eventMultiplier = 1.8f * MiaSettings.baseEventMultiplier;
                    break;
                case InterestStage.Zoomies:
                    eventMultiplier = 2.5f * MiaSettings.baseEventMultiplier;
                    break;
            }
            if (comp.currentStatus == MiaStatusType.Generous)
            {
                eventMultiplier *= 2.0f;
            }
            else if (comp.currentStatus == MiaStatusType.Sleepy)
            {
                eventMultiplier *= 0.5f;
            }
            float threatScale = Mathf.Min(Find.Storyteller.difficulty.threatScale, HighDifficultyThreatScaleCap);
            if (threatScale > 1.05f)
            {
                float reductionFactor = (threatScale - 1.0f) * 0.85f;
                if (reductionFactor >= 1.0f)
                {
                    baseTip += "Mia_Overlay_Tooltip_ThreatScale_Growth".Translate(threatScale.ToString("P0"));
                }
                else
                {
                    baseTip += "Mia_Overlay_Tooltip_ThreatScale_Decay".Translate(threatScale.ToString("P0"), reductionFactor.ToString("P0"));
                }
            }
            string probabilityDesc = "";
            if (eventMultiplier < 0.5f)
            {
                probabilityDesc = "Mia_Overlay_Tooltip_Prob_VeryLow".Translate();
            }
            else if (eventMultiplier < 0.9f)
            {
                probabilityDesc = "Mia_Overlay_Tooltip_Prob_Low".Translate();
            }
            else if (eventMultiplier < 1.1f)
            {
                probabilityDesc = "Mia_Overlay_Tooltip_Prob_Normal".Translate();
            }
            else if (eventMultiplier < 1.5f)
            {
                probabilityDesc = "Mia_Overlay_Tooltip_Prob_High".Translate();
            }
            else if (eventMultiplier < 2.0f)
            {
                probabilityDesc = "Mia_Overlay_Tooltip_Prob_VeryHigh".Translate();
            }
            else
            {
                probabilityDesc = "Mia_Overlay_Tooltip_Prob_Extreme".Translate();
            }
            baseTip += "Mia_Overlay_Tooltip_EventProb".Translate(probabilityDesc, eventMultiplier.ToString("F1"));
            int ticksNow = Find.TickManager.TicksGame;
            float timeSinceLastMajorEvent = (ticksNow - comp.LastMajorEventTick) / 60000f; 
            float timeUntilPeacePenalty = Mathf.Max(0f, MiaSettings.longTermPeaceThresholdDays - timeSinceLastMajorEvent);
            float timeSinceLastNewColonist = (ticksNow - comp.LastNewColonistTick) / 60000f; 
            float timeUntilNoNewColonistPenalty = Mathf.Max(0f, MiaSettings.longTermNoNewColonistsThresholdDays - timeSinceLastNewColonist);
            baseTip += "Mia_Overlay_Tooltip_LongTerm".Translate();
            if (timeUntilPeacePenalty > 0f)
            {
                baseTip += "Mia_Overlay_Tooltip_Peace_Future".Translate(timeUntilPeacePenalty.ToString("F1"), MiaSettings.longTermPeaceThresholdDays, MiaSettings.longTermPeaceDecay.ToString("F1"));
            }
            else
            {
                baseTip += "Mia_Overlay_Tooltip_Peace_Active".Translate(MiaSettings.longTermPeaceDecay.ToString("F1"));
            }
            if (timeUntilNoNewColonistPenalty > 0f)
            {
                baseTip += "Mia_Overlay_Tooltip_NoNew_Future".Translate(timeUntilNoNewColonistPenalty.ToString("F1"), MiaSettings.longTermNoNewColonistsThresholdDays, MiaSettings.noNewColonistsPenalty.ToString("F0"));
            }
            else if (!comp.NoNewColonistsPenaltyApplied)
            {
                baseTip += "Mia_Overlay_Tooltip_NoNew_Active".Translate(MiaSettings.noNewColonistsPenalty.ToString("F0"));
            }
            string effect = GetStageEffectText(comp);
            if (!effect.NullOrEmpty())
            {
                baseTip += "Mia_Overlay_Tooltip_Status".Translate(effect);
            }
            if (comp.currentStatus != MiaStatusType.None)
            {
                int currentTicks = Find.TickManager.TicksGame;
                int remainingTicks = Mathf.Max(0, comp.statusEndTick - currentTicks);
                float remainingHours = remainingTicks / 2500f;
                string statusName = $"Mia_Status_{comp.currentStatus}".Translate();
                string statusDesc = $"Mia_Status_{comp.currentStatus}Desc".Translate();
                baseTip += $"\n\n{"Mia_Overlay_Tooltip_StatusPool".Translate(statusName, remainingHours.ToString("F1"))}\n{statusDesc}";
            }
            var recentEvents = comp.GetRecentEvents();
            if (recentEvents.Count > 0)
            {
                baseTip += "Mia_Overlay_Tooltip_RecentEvents".Translate();
                foreach (var e in recentEvents)
                {
                    string sign = e.amount > 0 ? "+" : "";
                    baseTip += $"\n- {e.source}: {sign}{e.amount:F1}";
                }
            }
            baseTip += "Mia_Overlay_Tooltip_RightClick".Translate(MiaSettings.offeringSilverCost, Mathf.Abs(MiaSettings.offeringInterestDelta).ToString("F0"));
            baseTip += "Mia_Overlay_Tooltip_RightClick_Switch".Translate(MiaSettings.setTypeSwitchCost);
            baseTip += "Mia_Overlay_Tooltip_RightClick_Guide".Translate();
            if (comp.favoredPawn != null)
            {
                string favoredState = comp.favoredPawn.Dead ? "Mia_Overlay_Favored_Dead".Translate() : "Mia_Overlay_Favored_Alive".Translate();
                baseTip += "Mia_Overlay_Tooltip_Favored".Translate(comp.favoredPawn.LabelShort, favoredState);
                if (comp.favoredPawn.Dead)
                {
                    baseTip += "Mia_Overlay_Tooltip_Favored_Resurrect".Translate();
                }
            }
            if (comp.isFuryMode)
            {
                baseTip += "Mia_Overlay_Tooltip_Fury_Calm".Translate();
            }
            return baseTip;
        }
    }
}
