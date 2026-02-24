using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
namespace Mia
{
    public enum ZoomiesRaidStrategy
    {
        Simultaneous, 
        Consecutive   
    }
    public enum MiaDifficultyPreset
    {
        Casual,
        Standard,
        Hardcore
    }
    public class MiaMod : Mod
    {
        public static MiaSettings settings;
        private static Vector2 settingsScrollPosition;
        private static float viewRectHeight = 5200f;
        public MiaMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<MiaSettings>();
        }
        public override void DoSettingsWindowContents(Rect inRect)
        {
            GUI.BeginGroup(inRect);
            Rect localRect = new Rect(0f, 0f, inRect.width, inRect.height);
            const float headerHeight = 64f;
            Rect headerRect = new Rect(0f, 0f, localRect.width, headerHeight);
            Rect outRect = new Rect(0f, headerHeight, localRect.width, localRect.height - headerHeight);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 16f, 5200f);
            const float headerButtonWidth = 170f;
            const float headerButtonHeight = 32f;
            const float headerButtonSpacing = 8f;
            float headerButtonsRight = headerRect.width - headerButtonWidth;
            Rect resetSettingsButtonRect = new Rect(headerButtonsRight, 0f, headerButtonWidth, headerButtonHeight);
            headerButtonsRight -= headerButtonWidth + headerButtonSpacing;
            Rect configureIncidentsButtonRect = new Rect(headerButtonsRight, 0f, headerButtonWidth, headerButtonHeight);
            headerButtonsRight -= headerButtonWidth + headerButtonSpacing;
            Rect resetOverlayPositionButtonRect = new Rect(headerButtonsRight, 0f, headerButtonWidth, headerButtonHeight);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, headerButtonsRight - 8f, 32f), "Mia_Settings_Title".Translate());
            Text.Font = GameFont.Small;
            if (Widgets.ButtonText(resetSettingsButtonRect, "Mia_Settings_Reset".Translate()))
            {
                MiaSettings.ResetToDefaults();
                WriteSettings();
            }
            Widgets.Label(new Rect(0f, 34f, headerRect.width, 28f), "Mia_Settings_Desc".Translate());
            if (Widgets.ButtonText(configureIncidentsButtonRect, "Mia_Settings_ConfigureIncidents".Translate()))
            {
                Find.WindowStack.Add(new Dialog_IncidentConfig());
            }
            if (Widgets.ButtonText(resetOverlayPositionButtonRect, "Mia_Settings_ResetOverlayBarPosition".Translate()))
            {
                MiaSettings.overlayGlobalPosX = -1f;
                MiaSettings.overlayGlobalPosY = -1f;
                MiaSettings.overlayResetPending = true;
                var comp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                    comp.overlayPosX = -1f;
                    comp.overlayPosY = -1f;
                }
                WriteSettings();
            }
            Widgets.BeginScrollView(outRect, ref settingsScrollPosition, viewRect);
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);
            listing.ColumnWidth = viewRect.width;
            DrawDifficultyPresetButtons(listing);
            listing.GapLine();
            DrawCategoryHeader(listing, "Mia_Settings_Group_Display".Translate());
            DrawSectionHeader(listing, "Mia_Settings_Section_Portrait".Translate());
            List<string> paths = MiaStartup.GetMiaStorytellerPortraitPaths();
            int count = paths?.Count ?? 0;
            if (count > 0)
            {
                int index = MiaSettings.storytellerPortraitIndex;
                if (index < 0 || index >= count) index = 0;
                string path = paths[index];
                Texture2D tex = ContentFinder<Texture2D>.Get(path, false);
                Rect portraitRect = listing.GetRect(128f);
                portraitRect.width = 128f;
                if (tex != null)
                {
                    Widgets.DrawTextureFitted(portraitRect, tex, 1f);
                }
                else
                {
                    Widgets.DrawBox(portraitRect);
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(portraitRect, "No Texture");
                    Text.Anchor = TextAnchor.UpperLeft;
                }
                Rect toggleRect = new Rect(portraitRect.xMax + 10f, portraitRect.y, 200f, 32f);
                string toggleLabel = "Mia_StorytellerPortraitToggle".Translate(index + 1, count);
                if (Widgets.ButtonText(toggleRect, toggleLabel))
                {
                    MiaSettings.storytellerPortraitIndex = (index + 1) % count;
                    MiaStartup.ApplyMiaStorytellerPortrait();
                    WriteSettings();
                }
                Rect pathRect = new Rect(portraitRect.xMax + 10f, toggleRect.yMax + 5f, 400f, 24f);
                GUI.color = Color.gray;
                Widgets.Label(pathRect, "Path: " + path);
                GUI.color = Color.white;
            }
            listing.Gap();
            DrawCategoryHeader(listing, "Mia_Settings_Group_Core".Translate());
            DrawSectionHeader(listing, "Mia_Settings_Section_Interest".Translate());
            listing.Label("Mia_Settings_DailyInterestDecay".Translate() + ": " + MiaSettings.dailyInterestDecay.ToString("F1"));
            MiaSettings.dailyInterestDecay = listing.Slider(MiaSettings.dailyInterestDecay, 0f, 10f);
            listing.Label("Mia_Settings_HighMoodGain".Translate() + ": " + MiaSettings.highMoodInterestGain.ToString("F1"));
            MiaSettings.highMoodInterestGain = listing.Slider(MiaSettings.highMoodInterestGain, 0f, 5f);
            listing.Label("Mia_Settings_ColonistDownedGain".Translate() + ": " + MiaSettings.colonistDownedInterestGain.ToString("F0"));
            MiaSettings.colonistDownedInterestGain = listing.Slider(MiaSettings.colonistDownedInterestGain, 0f, 20f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Thresholds".Translate());
            listing.Label("Mia_Settings_DeepSleepToDrowsy".Translate() + ": " + MiaSettings.deepSleepThreshold.ToString("F0"));
            MiaSettings.deepSleepThreshold = listing.Slider(MiaSettings.deepSleepThreshold, 0f, 30f);
            listing.Label("Mia_Settings_DrowsyToAttentive".Translate() + ": " + MiaSettings.drowsyThreshold.ToString("F0"));
            MiaSettings.drowsyThreshold = listing.Slider(MiaSettings.drowsyThreshold, 20f, 50f);
            listing.Label("Mia_Settings_AttentiveToPlayful".Translate() + ": " + MiaSettings.attentiveThreshold.ToString("F0"));
            MiaSettings.attentiveThreshold = listing.Slider(MiaSettings.attentiveThreshold, 50f, 85f);
            listing.Label("Mia_Settings_PlayfulToZoomies".Translate() + ": " + MiaSettings.playfulThreshold.ToString("F0"));
            MiaSettings.playfulThreshold = listing.Slider(MiaSettings.playfulThreshold, 80f, 100f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Frequency".Translate());
            listing.Label("Mia_Settings_BaseEventMultiplier".Translate() + ": " + MiaSettings.baseEventMultiplier.ToString("F1"));
            MiaSettings.baseEventMultiplier = listing.Slider(MiaSettings.baseEventMultiplier, 0.5f, 3f);
            listing.Label("Mia_Settings_TraderVisitorMultiplier".Translate() + ": " + MiaSettings.traderVisitorMultiplier.ToString("F1"));
            MiaSettings.traderVisitorMultiplier = listing.Slider(MiaSettings.traderVisitorMultiplier, 0.5f, 3f);
            listing.Label("Mia_Settings_PositiveEventChance".Translate() + ": " + MiaSettings.positiveEventChanceMultiplier.ToString("F1"));
            MiaSettings.positiveEventChanceMultiplier = listing.Slider(MiaSettings.positiveEventChanceMultiplier, 0.5f, 3f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Quests".Translate());
            listing.Label("Mia_Settings_BaseQuestChance".Translate() + ": " + MiaSettings.baseQuestChance.ToString("P0"));
            MiaSettings.baseQuestChance = listing.Slider(MiaSettings.baseQuestChance, 0.05f, 0.5f);
            listing.Label("Mia_Settings_HighInterestQuestBonus".Translate() + ": " + MiaSettings.highInterestQuestBonus.ToString("P0"));
            MiaSettings.highInterestQuestBonus = listing.Slider(MiaSettings.highInterestQuestBonus, 0.1f, 1f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Penalties".Translate());
            listing.Label("Mia_Settings_LongTermPeaceDecay".Translate() + ": " + MiaSettings.longTermPeaceDecay.ToString("F1") + " / " + "Day".Translate()); 
            listing.Label("Mia_Settings_LongTermPeaceDecay".Translate() + ": " + MiaSettings.longTermPeaceDecay.ToString("F1"));
            MiaSettings.longTermPeaceDecay = listing.Slider(MiaSettings.longTermPeaceDecay, 0f, 5f);
            listing.Label("Mia_Settings_NoNewColonistsPenalty".Translate() + ": " + MiaSettings.noNewColonistsPenalty.ToString("F0"));
            MiaSettings.noNewColonistsPenalty = listing.Slider(MiaSettings.noNewColonistsPenalty, -20f, 0f);
            listing.Label("Mia_Settings_LongTermPeaceThreshold".Translate() + ": " + MiaSettings.longTermPeaceThresholdDays.ToString());
            MiaSettings.longTermPeaceThresholdDays = (int)listing.Slider(MiaSettings.longTermPeaceThresholdDays, 1f, 14f);
            listing.Label("Mia_Settings_NoNewColonistsThreshold".Translate() + ": " + MiaSettings.longTermNoNewColonistsThresholdDays.ToString());
            MiaSettings.longTermNoNewColonistsThresholdDays = (int)listing.Slider(MiaSettings.longTermNoNewColonistsThresholdDays, 7f, 28f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Timing".Translate());
            listing.Label("Mia_Settings_DeepSleepGrumpinessThreshold".Translate() + ": " + MiaSettings.deepSleepGrumpinessThresholdDays.ToString());
            MiaSettings.deepSleepGrumpinessThresholdDays = (int)listing.Slider(MiaSettings.deepSleepGrumpinessThresholdDays, 5f, 30f);
            listing.Label("Mia_Settings_DeepSleepGrumpinessGain".Translate() + ": " + MiaSettings.deepSleepGrumpinessInterestGain.ToString("F0"));
            MiaSettings.deepSleepGrumpinessInterestGain = listing.Slider(MiaSettings.deepSleepGrumpinessInterestGain, 10f, 50f);
            listing.Label("Mia_Settings_DeepSleepGrumpinessRaidMult".Translate() + ": " + MiaSettings.deepSleepGrumpinessRaidMultiplier.ToString("F1"));
            MiaSettings.deepSleepGrumpinessRaidMultiplier = listing.Slider(MiaSettings.deepSleepGrumpinessRaidMultiplier, 1f, 10f);
            listing.Label("Mia_Settings_FuryInterval".Translate() + ": " + MiaSettings.furyEventIntervalHours.ToString("F1"));
            MiaSettings.furyEventIntervalHours = listing.Slider(MiaSettings.furyEventIntervalHours, 1f, 12f);
            listing.Label("Mia_Settings_CrazyInterval".Translate() + ": " + MiaSettings.crazyEventIntervalHours.ToString("F1"));
            MiaSettings.crazyEventIntervalHours = listing.Slider(MiaSettings.crazyEventIntervalHours, 0.5f, 6f);
            listing.Label("Mia_Settings_ZoomiesTotalRaidsMin".Translate() + ": " + MiaSettings.zoomiesTotalRaidsMin.ToString());
            MiaSettings.zoomiesTotalRaidsMin = (int)listing.Slider(MiaSettings.zoomiesTotalRaidsMin, 1f, 30f);
            listing.Label("Mia_Settings_ZoomiesTotalRaidsMax".Translate() + ": " + MiaSettings.zoomiesTotalRaidsMax.ToString());
            MiaSettings.zoomiesTotalRaidsMax = (int)listing.Slider(MiaSettings.zoomiesTotalRaidsMax, 1f, 30f);
            if (MiaSettings.zoomiesTotalRaidsMax < MiaSettings.zoomiesTotalRaidsMin)
            {
                MiaSettings.zoomiesTotalRaidsMax = MiaSettings.zoomiesTotalRaidsMin;
            }
            listing.Label("Mia_Settings_ZoomiesWavesPerAttackMin".Translate() + ": " + MiaSettings.zoomiesWavesPerAttackMin.ToString());
            MiaSettings.zoomiesWavesPerAttackMin = (int)listing.Slider(MiaSettings.zoomiesWavesPerAttackMin, 1f, 6f);
            listing.Label("Mia_Settings_ZoomiesWavesPerAttackMax".Translate() + ": " + MiaSettings.zoomiesWavesPerAttackMax.ToString());
            MiaSettings.zoomiesWavesPerAttackMax = (int)listing.Slider(MiaSettings.zoomiesWavesPerAttackMax, 1f, 6f);
            if (MiaSettings.zoomiesWavesPerAttackMax < MiaSettings.zoomiesWavesPerAttackMin)
            {
                MiaSettings.zoomiesWavesPerAttackMax = MiaSettings.zoomiesWavesPerAttackMin;
            }
            listing.Label("Mia_Settings_ZoomiesConsecutiveGapMin".Translate() + ": " + MiaSettings.zoomiesConsecutiveGapMinHours.ToString("F1"));
            MiaSettings.zoomiesConsecutiveGapMinHours = listing.Slider(MiaSettings.zoomiesConsecutiveGapMinHours, 0.1f, 24f);
            listing.Label("Mia_Settings_ZoomiesConsecutiveGapMax".Translate() + ": " + MiaSettings.zoomiesConsecutiveGapMaxHours.ToString("F1"));
            MiaSettings.zoomiesConsecutiveGapMaxHours = listing.Slider(MiaSettings.zoomiesConsecutiveGapMaxHours, 0.1f, 24f);
            if (MiaSettings.zoomiesConsecutiveGapMaxHours < MiaSettings.zoomiesConsecutiveGapMinHours)
            {
                MiaSettings.zoomiesConsecutiveGapMaxHours = MiaSettings.zoomiesConsecutiveGapMinHours;
            }
            listing.Label("Mia_Settings_ZoomiesDuration".Translate() + ": " + MiaSettings.zoomiesDurationDays.ToString("F1"));
            MiaSettings.zoomiesDurationDays = listing.Slider(MiaSettings.zoomiesDurationDays, 1f, 7f);
            listing.Label("Mia_Settings_ZoomiesPenalty".Translate() + ": " + MiaSettings.zoomiesInterestPenalty.ToString("F0"));
            MiaSettings.zoomiesInterestPenalty = listing.Slider(MiaSettings.zoomiesInterestPenalty, -60f, -20f);
            listing.Gap();
            listing.CheckboxLabeled("Mia_Settings_EnablePostZoomiesRest".Translate(), ref MiaSettings.enablePostZoomiesRestStatus);
            listing.Label("Mia_Settings_PostZoomiesRestMinDays".Translate() + ": " + MiaSettings.postZoomiesRestMinDays.ToString("F1"));
            MiaSettings.postZoomiesRestMinDays = listing.Slider(MiaSettings.postZoomiesRestMinDays, 0.1f, 10f);
            listing.Label("Mia_Settings_PostZoomiesRestMaxDays".Translate() + ": " + MiaSettings.postZoomiesRestMaxDays.ToString("F1"));
            MiaSettings.postZoomiesRestMaxDays = listing.Slider(MiaSettings.postZoomiesRestMaxDays, 0.1f, 10f);
            listing.Gap();
            listing.Label("Mia_Settings_ZoomiesRaidStrategy".Translate());
            if (listing.RadioButton("Mia_Settings_ZoomiesRaidStrategy_Simultaneous".Translate(), MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Simultaneous))
            {
                MiaSettings.zoomiesRaidStrategy = ZoomiesRaidStrategy.Simultaneous;
            }
            if (listing.RadioButton("Mia_Settings_ZoomiesRaidStrategy_Consecutive".Translate(), MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Consecutive))
            {
                MiaSettings.zoomiesRaidStrategy = ZoomiesRaidStrategy.Consecutive;
            }
            listing.CheckboxLabeled("Mia_Settings_EnableZoomiesSpecialRaidStrategies".Translate(), ref MiaSettings.enableZoomiesSpecialRaidStrategies);
            listing.Label("Mia_Settings_CrazyAttackCount".Translate() + ": " + MiaSettings.crazyAttackCount.ToString());
            MiaSettings.crazyAttackCount = (int)listing.Slider(MiaSettings.crazyAttackCount, 5f, 20f);
            listing.Label("Mia_Settings_PositiveEventInterval".Translate() + ": " + MiaSettings.positiveEventIntervalHours.ToString("F0"));
            MiaSettings.positiveEventIntervalHours = listing.Slider(MiaSettings.positiveEventIntervalHours, 12f, 48f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Preparation".Translate());
            listing.CheckboxLabeled("Mia_Settings_EnablePreparation".Translate(), ref MiaSettings.enablePreparationMode);
            if (MiaSettings.enablePreparationMode)
            {
                listing.Label("Mia_Settings_PreparationDays".Translate() + ": " + MiaSettings.preparationModeDays.ToString("F1"));
                MiaSettings.preparationModeDays = listing.Slider(MiaSettings.preparationModeDays, 1f, 30f);
            }
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Risk".Translate());
            listing.Label("Mia_Settings_HighRiskWealth".Translate() + ": " + MiaSettings.highRiskWealthPerColonist.ToString("F0"));
            MiaSettings.highRiskWealthPerColonist = listing.Slider(MiaSettings.highRiskWealthPerColonist, 10000f, 50000f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Misc".Translate());
            listing.Label("Mia_Settings_TrendDuration".Translate() + ": " + MiaSettings.trendTrackingDurationDays.ToString());
            MiaSettings.trendTrackingDurationDays = (int)listing.Slider(MiaSettings.trendTrackingDurationDays, 0.5f, 3f);
            listing.Label("Mia_Settings_MaxRecentEvents".Translate() + ": " + MiaSettings.maxRecentEvents.ToString());
            MiaSettings.maxRecentEvents = (int)listing.Slider(MiaSettings.maxRecentEvents, 3f, 10f);
            listing.GapLine();
            DrawCategoryHeader(listing, "Mia_Settings_Group_Reward".Translate());
            DrawSectionHeader(listing, "Mia_Settings_Section_Offering".Translate());
            listing.Label("Mia_Settings_OfferingCost".Translate() + ": " + MiaSettings.offeringSilverCost.ToString());
            MiaSettings.offeringSilverCost = (int)listing.Slider(MiaSettings.offeringSilverCost, 100f, 5000f);
            listing.Label("Mia_Settings_OfferingDelta".Translate() + ": " + MiaSettings.offeringInterestDelta.ToString("F0"));
            MiaSettings.offeringInterestDelta = listing.Slider(MiaSettings.offeringInterestDelta, -50f, 0f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Rewards".Translate());
            listing.CheckboxLabeled("Mia_Settings_EnableZoomiesMaterialReward".Translate(), ref MiaSettings.enableZoomiesMaterialReward);
            listing.Label("Mia_Settings_RewardMultiplier".Translate() + ": " + MiaSettings.materialRewardMultiplier.ToString("F1"));
            MiaSettings.materialRewardMultiplier = listing.Slider(MiaSettings.materialRewardMultiplier, 0.5f, 10f);
            listing.Label("Mia_Settings_DropValueWeightExponent".Translate() + ": " + MiaSettings.dropValueWeightExponent.ToString("F2"));
            MiaSettings.dropValueWeightExponent = listing.Slider(MiaSettings.dropValueWeightExponent, 0.2f, 3f);
            listing.Label("Mia_Settings_DropOfficialWeightBonus".Translate() + ": " + MiaSettings.dropOfficialWeightBonus.ToString("F2"));
            MiaSettings.dropOfficialWeightBonus = listing.Slider(MiaSettings.dropOfficialWeightBonus, 1f, 2f);
            listing.Label($"{"Mia_Settings_WeightReforge".Translate()}: {MiaSettings.weightReforge:F0}");
            MiaSettings.weightReforge = listing.Slider(MiaSettings.weightReforge, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightInspiration".Translate()}: {MiaSettings.weightInspiration:F0}");
            MiaSettings.weightInspiration = listing.Slider(MiaSettings.weightInspiration, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightBuff".Translate()}: {MiaSettings.weightBuff:F0}");
            MiaSettings.weightBuff = listing.Slider(MiaSettings.weightBuff, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightAlchemy".Translate()}: {MiaSettings.weightAlchemy:F0}");
            MiaSettings.weightAlchemy = listing.Slider(MiaSettings.weightAlchemy, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightRecruit".Translate()}: {MiaSettings.weightNewRecruit:F0}");
            MiaSettings.weightNewRecruit = listing.Slider(MiaSettings.weightNewRecruit, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightHeal".Translate()}: {MiaSettings.weightHeal:F0}");
            MiaSettings.weightHeal = listing.Slider(MiaSettings.weightHeal, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightSkillFocus".Translate()}: {MiaSettings.weightSkillFocus:F0}");
            MiaSettings.weightSkillFocus = listing.Slider(MiaSettings.weightSkillFocus, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightSkillBoost".Translate()}: {MiaSettings.weightSkillBoost:F0}");
            MiaSettings.weightSkillBoost = listing.Slider(MiaSettings.weightSkillBoost, 0f, 100f);
            listing.Label($"{"Mia_Settings_WeightSingleBuff".Translate()}: {MiaSettings.weightSingleBuff:F0}");
            MiaSettings.weightSingleBuff = listing.Slider(MiaSettings.weightSingleBuff, 0f, 100f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Buffs".Translate());
            listing.Label($"{"Mia_Settings_BuffMoveSpeed".Translate()}: {MiaSettings.buffMoveSpeed:P0}");
            MiaSettings.buffMoveSpeed = listing.Slider(MiaSettings.buffMoveSpeed, 0f, 2f);
            listing.Label($"{"Mia_Settings_BuffWorkSpeed".Translate()}: {MiaSettings.buffWorkSpeed:P0}");
            MiaSettings.buffWorkSpeed = listing.Slider(MiaSettings.buffWorkSpeed, 0f, 2f);
            listing.Label($"{"Mia_Settings_BuffMood".Translate()}: {MiaSettings.buffMood:F0}");
            MiaSettings.buffMood = listing.Slider(MiaSettings.buffMood, 0f, 100f);
            listing.Label($"{"Mia_Settings_BuffDuration".Translate()}: {MiaSettings.buffDurationDays:F1}");
            MiaSettings.buffDurationDays = listing.Slider(MiaSettings.buffDurationDays, 0.1f, 10f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Status".Translate());
            listing.Label($"{"Mia_Settings_StatusTriggerChance".Translate()}: {MiaSettings.statusTriggerChance:P0}");
            MiaSettings.statusTriggerChance = listing.Slider(MiaSettings.statusTriggerChance, 0f, 1f);
            listing.Label($"{"Mia_Settings_StatusMinDuration".Translate()}: {MiaSettings.statusMinDurationDays:F1}");
            MiaSettings.statusMinDurationDays = listing.Slider(MiaSettings.statusMinDurationDays, 0.1f, 2f);
            listing.Label($"{"Mia_Settings_StatusMaxDuration".Translate()}: {MiaSettings.statusMaxDurationDays:F1}");
            MiaSettings.statusMaxDurationDays = listing.Slider(MiaSettings.statusMaxDurationDays, MiaSettings.statusMinDurationDays, 3f);
            listing.Label($"{"Mia_Settings_SetEventChance".Translate()}: {MiaSettings.setEventChance:P0}");
            MiaSettings.setEventChance = listing.Slider(MiaSettings.setEventChance, 0f, 1f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_Alchemy".Translate());
            listing.Label($"{"Mia_Settings_AlchemyMin".Translate()}: {MiaSettings.alchemyMinChunks}");
            MiaSettings.alchemyMinChunks = (int)listing.Slider(MiaSettings.alchemyMinChunks, 1f, 50f);
            listing.Label($"{"Mia_Settings_AlchemyMax".Translate()}: {MiaSettings.alchemyMaxChunks}");
            MiaSettings.alchemyMaxChunks = (int)listing.Slider(MiaSettings.alchemyMaxChunks, MiaSettings.alchemyMinChunks, 100f);
            listing.GapLine();
            DrawCategoryHeader(listing, "Mia_Settings_Group_Set".Translate());
            DrawSectionHeader(listing, "Mia_Settings_Section_SetTypes".Translate());
            listing.Label("Mia_Settings_SwitchSetCost".Translate() + ": " + MiaSettings.setTypeSwitchCost.ToString());
            MiaSettings.setTypeSwitchCost = (int)listing.Slider(MiaSettings.setTypeSwitchCost, 0f, 5000f);
            listing.Gap();
            listing.Label("Mia_Settings_HorrorSetLabel".Translate() + ":");
            listing.CheckboxLabeled("  " + "Mia_Settings_EnableHorrorWeather".Translate(), ref MiaSettings.enableHorrorWeather);
            listing.CheckboxLabeled("  " + "Mia_Settings_EnableHorrorAnomaly".Translate(), ref MiaSettings.enableHorrorAnomaly);
            listing.Gap();
            DrawIntRange(listing, "Mia_Settings_StandardSetDuration".Translate(), ref MiaSettings.standardSetDurationMin, ref MiaSettings.standardSetDurationMax, 1, 60);
            DrawIntRange(listing, "Mia_Settings_ActionSetDuration".Translate(), ref MiaSettings.actionSetDurationMin, ref MiaSettings.actionSetDurationMax, 1, 30);
            DrawIntRange(listing, "Mia_Settings_HorrorSetDuration".Translate(), ref MiaSettings.horrorSetDurationMin, ref MiaSettings.horrorSetDurationMax, 1, 30);
            DrawIntRange(listing, "Mia_Settings_RomanceSetDuration".Translate(), ref MiaSettings.romanceSetDurationMin, ref MiaSettings.romanceSetDurationMax, 1, 30);
            DrawIntRange(listing, "Mia_Settings_SciFiSetDuration".Translate(), ref MiaSettings.sciFiSetDurationMin, ref MiaSettings.sciFiSetDurationMax, 1, 30);
            DrawIntRange(listing, "Mia_Settings_AnimeSetDuration".Translate(), ref MiaSettings.animeSetDurationMin, ref MiaSettings.animeSetDurationMax, 1, 30);
            DrawIntRange(listing, "Mia_Settings_ComedySetDuration".Translate(), ref MiaSettings.comedySetDurationMin, ref MiaSettings.comedySetDurationMax, 1, 30);
            listing.GapLine();
            DrawCategoryHeader(listing, "Mia_Settings_Group_Kidnap".Translate());
            DrawSectionHeader(listing, "Mia_Settings_Section_Kidnap".Translate());
            listing.Label("Mia_Settings_KidnapCheckInterval".Translate() + ": " + MiaSettings.kidnapCheckIntervalHours.ToString("F1"));
            MiaSettings.kidnapCheckIntervalHours = listing.Slider(MiaSettings.kidnapCheckIntervalHours, 0.2f, 6f);
            listing.Label("Mia_Settings_KidnapReturnCheck".Translate() + ": " + MiaSettings.kidnapReturnCheckDays.ToString("F1"));
            MiaSettings.kidnapReturnCheckDays = listing.Slider(MiaSettings.kidnapReturnCheckDays, 0.2f, 5f);
            listing.Label("Mia_Settings_KidnapPunishWindow".Translate() + ": " + MiaSettings.kidnapPunishWindowDays.ToString("F1"));
            MiaSettings.kidnapPunishWindowDays = listing.Slider(MiaSettings.kidnapPunishWindowDays, 1f, 15f);
            listing.Label("Mia_Settings_KidnapInterestGain".Translate() + ": " + MiaSettings.kidnapInterestGain.ToString("F0"));
            MiaSettings.kidnapInterestGain = listing.Slider(MiaSettings.kidnapInterestGain, -20f, 30f);
            listing.Label("Mia_Settings_KidnapFavoredInterestGain".Translate() + ": " + MiaSettings.kidnapFavoredInterestGain.ToString("F0"));
            MiaSettings.kidnapFavoredInterestGain = listing.Slider(MiaSettings.kidnapFavoredInterestGain, -20f, 40f);
            listing.Label("Mia_Settings_KidnapDeathInterestGain".Translate() + ": " + MiaSettings.kidnapDeathInterestGain.ToString("F0"));
            MiaSettings.kidnapDeathInterestGain = listing.Slider(MiaSettings.kidnapDeathInterestGain, -40f, 40f);
            listing.Label("Mia_Settings_KidnapFavoredDeathInterestGain".Translate() + ": " + MiaSettings.kidnapFavoredDeathInterestGain.ToString("F0"));
            MiaSettings.kidnapFavoredDeathInterestGain = listing.Slider(MiaSettings.kidnapFavoredDeathInterestGain, -60f, 60f);
            listing.Label("Mia_Settings_KidnapLostInterestGain".Translate() + ": " + MiaSettings.kidnapLostInterestGain.ToString("F0"));
            MiaSettings.kidnapLostInterestGain = listing.Slider(MiaSettings.kidnapLostInterestGain, -40f, 20f);
            listing.Label("Mia_Settings_KidnapFavoredLostInterestGain".Translate() + ": " + MiaSettings.kidnapFavoredLostInterestGain.ToString("F0"));
            MiaSettings.kidnapFavoredLostInterestGain = listing.Slider(MiaSettings.kidnapFavoredLostInterestGain, -60f, 20f);
            listing.Label("Mia_Settings_KidnapReturnInterestGain".Translate() + ": " + MiaSettings.kidnapReturnInterestGain.ToString("F0"));
            MiaSettings.kidnapReturnInterestGain = listing.Slider(MiaSettings.kidnapReturnInterestGain, -20f, 30f);
            listing.Label("Mia_Settings_KidnapReturnMiracleGain".Translate() + ": " + MiaSettings.kidnapReturnMiracleInterestGain.ToString("F0"));
            MiaSettings.kidnapReturnMiracleInterestGain = listing.Slider(MiaSettings.kidnapReturnMiracleInterestGain, -20f, 40f);
            listing.Label("Mia_Settings_KidnapReturnDealGain".Translate() + ": " + MiaSettings.kidnapReturnDealInterestGain.ToString("F0"));
            MiaSettings.kidnapReturnDealInterestGain = listing.Slider(MiaSettings.kidnapReturnDealInterestGain, -20f, 30f);
            listing.Label("Mia_Settings_KidnapReturnEscapeGain".Translate() + ": " + MiaSettings.kidnapReturnEscapeInterestGain.ToString("F0"));
            MiaSettings.kidnapReturnEscapeInterestGain = listing.Slider(MiaSettings.kidnapReturnEscapeInterestGain, -20f, 20f);
            listing.Label("Mia_Settings_KidnapReturnBaseChance".Translate() + ": " + MiaSettings.kidnapReturnBaseChance.ToString("P0"));
            MiaSettings.kidnapReturnBaseChance = listing.Slider(MiaSettings.kidnapReturnBaseChance, 0f, 0.5f);
            listing.Label("Mia_Settings_KidnapReturnPerDayChance".Translate() + ": " + MiaSettings.kidnapReturnPerDayChance.ToString("P0"));
            MiaSettings.kidnapReturnPerDayChance = listing.Slider(MiaSettings.kidnapReturnPerDayChance, 0f, 0.2f);
            listing.Label("Mia_Settings_KidnapReturnInterestFactor".Translate() + ": " + MiaSettings.kidnapReturnInterestFactor.ToString("P0"));
            MiaSettings.kidnapReturnInterestFactor = listing.Slider(MiaSettings.kidnapReturnInterestFactor, 0f, 0.5f);
            listing.Label("Mia_Settings_KidnapReturnFavoredBonus".Translate() + ": " + MiaSettings.kidnapReturnFavoredBonus.ToString("P0"));
            MiaSettings.kidnapReturnFavoredBonus = listing.Slider(MiaSettings.kidnapReturnFavoredBonus, 0f, 0.3f);
            listing.Label("Mia_Settings_KidnapReturnMinDaysEscape".Translate() + ": " + MiaSettings.kidnapReturnMinDaysForEscape.ToString("F1"));
            MiaSettings.kidnapReturnMinDaysForEscape = listing.Slider(MiaSettings.kidnapReturnMinDaysForEscape, 0f, 10f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_SoloBlessing".Translate());
            listing.Label("Mia_Settings_SoloBlessingDuration".Translate() + ": " + MiaSettings.soloBlessingDurationDays.ToString("F1"));
            MiaSettings.soloBlessingDurationDays = listing.Slider(MiaSettings.soloBlessingDurationDays, 0.1f, 10f);
            listing.Label("Mia_Settings_SoloBlessingMoveSpeed".Translate() + ": " + MiaSettings.soloBlessingMoveSpeed.ToString("P0"));
            MiaSettings.soloBlessingMoveSpeed = listing.Slider(MiaSettings.soloBlessingMoveSpeed, 0f, 2f);
            listing.Label("Mia_Settings_SoloBlessingWorkSpeed".Translate() + ": " + MiaSettings.soloBlessingWorkSpeed.ToString("P0"));
            MiaSettings.soloBlessingWorkSpeed = listing.Slider(MiaSettings.soloBlessingWorkSpeed, 0f, 2f);
            listing.Label("Mia_Settings_SoloBlessingShooting".Translate() + ": " + MiaSettings.soloBlessingShooting.ToString("P0"));
            MiaSettings.soloBlessingShooting = listing.Slider(MiaSettings.soloBlessingShooting, 0f, 1f);
            listing.Label("Mia_Settings_SoloBlessingMelee".Translate() + ": " + MiaSettings.soloBlessingMelee.ToString("P0"));
            MiaSettings.soloBlessingMelee = listing.Slider(MiaSettings.soloBlessingMelee, 0f, 1f);
            listing.Label("Mia_Settings_SoloBlessingLearning".Translate() + ": " + MiaSettings.soloBlessingLearning.ToString("P0"));
            MiaSettings.soloBlessingLearning = listing.Slider(MiaSettings.soloBlessingLearning, 0f, 2f);
            listing.Label("Mia_Settings_SoloBlessingImmunity".Translate() + ": " + MiaSettings.soloBlessingImmunity.ToString("P0"));
            MiaSettings.soloBlessingImmunity = listing.Slider(MiaSettings.soloBlessingImmunity, 0f, 1f);
            listing.Label("Mia_Settings_SoloBlessingConsciousness".Translate() + ": " + MiaSettings.soloBlessingConsciousness.ToString("P0"));
            MiaSettings.soloBlessingConsciousness = listing.Slider(MiaSettings.soloBlessingConsciousness, 0f, 1f);
            listing.Label("Mia_Settings_SoloBlessingManipulation".Translate() + ": " + MiaSettings.soloBlessingManipulation.ToString("P0"));
            MiaSettings.soloBlessingManipulation = listing.Slider(MiaSettings.soloBlessingManipulation, 0f, 1f);
            listing.Label("Mia_Settings_SoloBlessingMoving".Translate() + ": " + MiaSettings.soloBlessingMoving.ToString("P0"));
            MiaSettings.soloBlessingMoving = listing.Slider(MiaSettings.soloBlessingMoving, 0f, 1f);
            listing.GapLine();
            DrawSectionHeader(listing, "Mia_Settings_Section_KidnapPunish".Translate());
            listing.Label("Mia_Settings_KidnapPunishDuration".Translate() + ": " + MiaSettings.kidnapPunishDurationDays.ToString("F1"));
            MiaSettings.kidnapPunishDurationDays = listing.Slider(MiaSettings.kidnapPunishDurationDays, 0.1f, 5f);
            listing.Label("Mia_Settings_KidnapPunishMoveSpeed".Translate() + ": " + MiaSettings.kidnapPunishMoveSpeed.ToString("P0"));
            MiaSettings.kidnapPunishMoveSpeed = listing.Slider(MiaSettings.kidnapPunishMoveSpeed, -1f, 0f);
            listing.Label("Mia_Settings_KidnapPunishShooting".Translate() + ": " + MiaSettings.kidnapPunishShooting.ToString("P0"));
            MiaSettings.kidnapPunishShooting = listing.Slider(MiaSettings.kidnapPunishShooting, -1f, 0f);
            listing.Label("Mia_Settings_KidnapPunishMelee".Translate() + ": " + MiaSettings.kidnapPunishMelee.ToString("P0"));
            MiaSettings.kidnapPunishMelee = listing.Slider(MiaSettings.kidnapPunishMelee, -1f, 0f);
            listing.Label("Mia_Settings_KidnapPunishWorkSpeed".Translate() + ": " + MiaSettings.kidnapPunishWorkSpeed.ToString("P0"));
            MiaSettings.kidnapPunishWorkSpeed = listing.Slider(MiaSettings.kidnapPunishWorkSpeed, -1f, 0f);
            if (Event.current.type == EventType.Layout)
            {
                viewRectHeight = listing.CurHeight + 100f; 
            }
            listing.End();
            Widgets.EndScrollView();
            GUI.EndGroup();
            base.DoSettingsWindowContents(inRect);
        }
        private void DrawSectionHeader(Listing_Standard listing, string text)
        {
            Rect rect = listing.GetRect(28f);
            Widgets.DrawBoxSolid(rect, new Color(0.18f, 0.18f, 0.18f, 0.55f));
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 4f, rect.height), new Color(0.42f, 0.72f, 1f, 0.9f));
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(rect.x + 8f, rect.y, rect.width - 8f, rect.height), text);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            listing.Gap(4f);
        }
        private void DrawCategoryHeader(Listing_Standard listing, string text)
        {
            Rect rect = listing.GetRect(30f);
            Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.08f, 0.08f, 0.8f));
            Text.Anchor = TextAnchor.MiddleCenter;
            Text.Font = GameFont.Medium;
            Widgets.Label(rect, text);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            listing.Gap(4f);
        }
        private void DrawDifficultyPresetButtons(Listing_Standard listing)
        {
            DrawSectionHeader(listing, "Mia_Settings_DifficultyPreset".Translate());
            Rect rowRect = listing.GetRect(32f);
            const float spacing = 8f;
            float buttonWidth = (rowRect.width - spacing * 2f) / 3f;
            Rect casualRect = new Rect(rowRect.x, rowRect.y, buttonWidth, rowRect.height);
            Rect standardRect = new Rect(casualRect.xMax + spacing, rowRect.y, buttonWidth, rowRect.height);
            Rect hardcoreRect = new Rect(standardRect.xMax + spacing, rowRect.y, buttonWidth, rowRect.height);
            if (Widgets.ButtonText(casualRect, "Mia_Settings_DifficultyPreset_Casual".Translate()))
            {
                MiaSettings.ApplyDifficultyPreset(MiaDifficultyPreset.Casual);
                WriteSettings();
            }
            if (Widgets.ButtonText(standardRect, "Mia_Settings_DifficultyPreset_Standard".Translate()))
            {
                MiaSettings.ApplyDifficultyPreset(MiaDifficultyPreset.Standard);
                WriteSettings();
            }
            if (Widgets.ButtonText(hardcoreRect, "Mia_Settings_DifficultyPreset_Hardcore".Translate()))
            {
                MiaSettings.ApplyDifficultyPreset(MiaDifficultyPreset.Hardcore);
                WriteSettings();
            }
            Color prevColor = GUI.color;
            GUI.color = Color.gray;
            listing.Label("Mia_Settings_DifficultyPreset_Desc".Translate());
            GUI.color = prevColor;
            listing.Gap(4f);
        }
        private void DrawIntRange(Listing_Standard listing, string label, ref int min, ref int max, int minLimit, int maxLimit)
        {
            listing.Label(label + $": {min} - {max}");
            Rect rect = listing.GetRect(28f);
            IntRange range = new IntRange(min, max);
            Widgets.IntRange(rect, (int)rect.y, ref range, minLimit, maxLimit);
            min = range.min;
            max = range.max;
            listing.Gap(4f);
        }
        public override void WriteSettings()
        {
            base.WriteSettings();
            MiaStartup.ApplySettings();
        }
        public override string SettingsCategory()
        {
            return "Mia_Settings_Category".Translate();
        }
    }
    public class MiaSettings : ModSettings
    {
        public static float dailyInterestDecay = 5f;
        public static float highMoodInterestGain = 1f;
        public static float colonistDownedInterestGain = 8f;
        public static float baseEventMultiplier = 1f;
        public static float traderVisitorMultiplier = 1f;
        public static float positiveEventChanceMultiplier = 1f;
        public static float baseQuestChance = 0.15f;
        public static float highInterestQuestBonus = 0.35f;
        public static float longTermPeaceDecay = 3f;
        public static float noNewColonistsPenalty = -10f;
        public static int longTermPeaceThresholdDays = 7;
        public static int longTermNoNewColonistsThresholdDays = 14;
        public static float highRiskWealthPerColonist = 30000f;
        public static float deepSleepThreshold = 15f;
        public static float drowsyThreshold = 40f;
        public static float attentiveThreshold = 75f;
        public static float playfulThreshold = 95f;
        public static int deepSleepGrumpinessThresholdDays = 15;
        public static float deepSleepGrumpinessInterestGain = 30f;
        public static float deepSleepGrumpinessRaidMultiplier = 5f;
        public static float furyEventIntervalHours = 6f;
        public static float crazyEventIntervalHours = 3f;
        public static int zoomiesTotalRaidsMin = 5;
        public static int zoomiesTotalRaidsMax = 10;
        public static int zoomiesWavesPerAttackMin = 1;
        public static int zoomiesWavesPerAttackMax = 4;
        public static float zoomiesConsecutiveGapMinHours = 1f;
        public static float zoomiesConsecutiveGapMaxHours = 3f;
        public static float zoomiesDurationDays = 3f;
        public static float zoomiesInterestPenalty = -40f;
        public static bool enablePostZoomiesRestStatus = true;
        public static float postZoomiesRestMinDays = 2f;
        public static float postZoomiesRestMaxDays = 3f;
        public static int crazyAttackCount = 10;
        public static float positiveEventIntervalHours = 24f;
        public static int trendTrackingDurationDays = 1;
        public static int maxRecentEvents = 5;
        public static ZoomiesRaidStrategy zoomiesRaidStrategy = ZoomiesRaidStrategy.Consecutive;
        public static bool enableZoomiesSpecialRaidStrategies = true;
        public static int storytellerPortraitIndex = 0;
        public static float overlayGlobalPosX = -1f;
        public static float overlayGlobalPosY = -1f;
        public static bool overlayResetPending = false;
        public static int offeringSilverCost = 1000;
        public static float offeringInterestDelta = -20f;
        public static bool enableZoomiesMaterialReward = true;
        public static float materialRewardMultiplier = 2.5f;
        public static float dropValueWeightExponent = 1.0f;
        public static float dropOfficialWeightBonus = 1.15f;
        public static float weightReforge = 8f;
        public static float weightInspiration = 12f;
        public static float weightBuff = 15f;
        public static float weightAlchemy = 25f;
        public static float weightNewRecruit = 5f;
        public static float weightHeal = 10f;
        public static float weightSkillFocus = 20f;
        public static float weightSkillBoost = 20f;
        public static float weightSingleBuff = 25f;
        public static float buffMoveSpeed = 0.25f;
        public static float buffWorkSpeed = 0.25f;
        public static float buffMood = 15f;
        public static float buffDurationDays = 1f;
        public static float statusTriggerChance = 0.25f;
        public static float statusMinDurationDays = 0.5f;
        public static float statusMaxDurationDays = 0.8f;
        public static float setEventChance = 0.25f;
        public static bool enablePreparationMode = true;
        public static float preparationModeDays = 6f;
        public static int alchemyMinChunks = 10;
        public static int alchemyMaxChunks = 20;
        public static int setTypeSwitchCost = 1000;
        public static bool enableHorrorWeather = true;
        public static bool enableHorrorAnomaly = true;
        public static int standardSetDurationMin = 15;
        public static int standardSetDurationMax = 30;
        public static int actionSetDurationMin = 5;
        public static int actionSetDurationMax = 10;
        public static int horrorSetDurationMin = 3;
        public static int horrorSetDurationMax = 7;
        public static int romanceSetDurationMin = 7;
        public static int romanceSetDurationMax = 15;
        public static int sciFiSetDurationMin = 6;
        public static int sciFiSetDurationMax = 12;
        public static int animeSetDurationMin = 6;
        public static int animeSetDurationMax = 12;
        public static int comedySetDurationMin = 4;
        public static int comedySetDurationMax = 9;
        public static List<string> disabledIncidents = new List<string>();
        public static float kidnapCheckIntervalHours = 1f;
        public static float kidnapReturnCheckDays = 1f;
        public static float kidnapInterestGain = 6f;
        public static float kidnapFavoredInterestGain = 12f;
        public static float kidnapDeathInterestGain = 8f;
        public static float kidnapFavoredDeathInterestGain = 15f;
        public static float kidnapLostInterestGain = -6f;
        public static float kidnapFavoredLostInterestGain = -12f;
        public static float kidnapReturnInterestGain = 5f;
        public static float kidnapReturnMiracleInterestGain = 12f;
        public static float kidnapReturnDealInterestGain = 6f;
        public static float kidnapReturnEscapeInterestGain = 3f;
        public static float kidnapReturnBaseChance = 0.02f;
        public static float kidnapReturnPerDayChance = 0.02f;
        public static float kidnapReturnInterestFactor = 0.12f;
        public static float kidnapReturnFavoredBonus = 0.05f;
        public static float kidnapReturnMinDaysForEscape = 3f;
        public static float kidnapPunishWindowDays = 6f;
        public static float soloBlessingDurationDays = 1f;
        public static float soloBlessingMoveSpeed = 0.6f;
        public static float soloBlessingWorkSpeed = 0.6f;
        public static float soloBlessingShooting = 0.25f;
        public static float soloBlessingMelee = 0.25f;
        public static float soloBlessingLearning = 0.6f;
        public static float soloBlessingImmunity = 0.3f;
        public static float soloBlessingConsciousness = 0.2f;
        public static float soloBlessingManipulation = 0.2f;
        public static float soloBlessingMoving = 0.2f;
        public static float kidnapPunishDurationDays = 0.5f;
        public static float kidnapPunishMoveSpeed = -0.25f;
        public static float kidnapPunishShooting = -0.15f;
        public static float kidnapPunishMelee = -0.15f;
        public static float kidnapPunishWorkSpeed = -0.2f;
        public static void ApplyDifficultyPreset(MiaDifficultyPreset preset)
        {
            ResetToDefaults();
            switch (preset)
            {
                case MiaDifficultyPreset.Casual:
                    ApplyCasualPreset();
                    break;
                case MiaDifficultyPreset.Standard:
                    zoomiesRaidStrategy = ZoomiesRaidStrategy.Consecutive;
                    break;
                case MiaDifficultyPreset.Hardcore:
                    ApplyHardcorePreset();
                    break;
            }
            EnsureRangeConsistency();
        }
        private static void ApplyCasualPreset()
        {
            ApplyScaledPreset(0.5f, ZoomiesRaidStrategy.Consecutive);
        }
        private static void ApplyHardcorePreset()
        {
            ApplyScaledPreset(1.5f, ZoomiesRaidStrategy.Simultaneous);
        }
        private static void ApplyScaledPreset(float difficultyScale, ZoomiesRaidStrategy raidStrategy)
        {
            float inverseDifficultyScale = 2f - difficultyScale;
            float intervalScale = 1f / difficultyScale;
            baseEventMultiplier = ScaleFloat(baseEventMultiplier, inverseDifficultyScale, 0.5f, 3f);
            traderVisitorMultiplier = ScaleFloat(traderVisitorMultiplier, inverseDifficultyScale, 0.5f, 3f);
            deepSleepGrumpinessRaidMultiplier = ScaleFloat(deepSleepGrumpinessRaidMultiplier, difficultyScale, 1f, 10f);
            zoomiesTotalRaidsMin = ScaleInt(zoomiesTotalRaidsMin, difficultyScale, 1, 30);
            zoomiesTotalRaidsMax = ScaleInt(zoomiesTotalRaidsMax, difficultyScale, 1, 30);
            zoomiesWavesPerAttackMin = ScaleInt(zoomiesWavesPerAttackMin, difficultyScale, 1, 6);
            zoomiesWavesPerAttackMax = ScaleInt(zoomiesWavesPerAttackMax, difficultyScale, 1, 6);
            zoomiesDurationDays = ScaleFloat(zoomiesDurationDays, difficultyScale, 1f, 7f);
            crazyAttackCount = ScaleInt(crazyAttackCount, difficultyScale, 5, 20);
            furyEventIntervalHours = ScaleFloat(furyEventIntervalHours, intervalScale, 1f, 12f);
            crazyEventIntervalHours = ScaleFloat(crazyEventIntervalHours, intervalScale, 0.5f, 6f);
            zoomiesConsecutiveGapMinHours = ScaleFloat(zoomiesConsecutiveGapMinHours, intervalScale, 0.1f, 24f);
            zoomiesConsecutiveGapMaxHours = ScaleFloat(zoomiesConsecutiveGapMaxHours, intervalScale, 0.1f, 24f);
            deepSleepGrumpinessThresholdDays = ScaleInt(deepSleepGrumpinessThresholdDays, intervalScale, 5, 30);
            highRiskWealthPerColonist = ScaleFloat(highRiskWealthPerColonist, intervalScale, 10000f, 50000f);
            dailyInterestDecay = ScaleFloat(dailyInterestDecay, inverseDifficultyScale, 0f, 10f);
            longTermPeaceDecay = ScaleFloat(longTermPeaceDecay, inverseDifficultyScale, 0f, 5f);
            noNewColonistsPenalty = ScaleFloat(noNewColonistsPenalty, inverseDifficultyScale, -20f, 0f);
            highMoodInterestGain = ScaleFloat(highMoodInterestGain, difficultyScale, 0f, 5f);
            colonistDownedInterestGain = ScaleFloat(colonistDownedInterestGain, difficultyScale, 0f, 20f);
            deepSleepGrumpinessInterestGain = ScaleFloat(deepSleepGrumpinessInterestGain, difficultyScale, 10f, 50f);
            zoomiesInterestPenalty = ScaleFloat(zoomiesInterestPenalty, inverseDifficultyScale, -60f, -20f);
            offeringInterestDelta = ScaleFloat(offeringInterestDelta, inverseDifficultyScale, -50f, 0f);
            positiveEventChanceMultiplier = ScaleFloat(positiveEventChanceMultiplier, inverseDifficultyScale, 0.5f, 3f);
            baseQuestChance = ScaleFloat(baseQuestChance, inverseDifficultyScale, 0.05f, 0.5f);
            highInterestQuestBonus = ScaleFloat(highInterestQuestBonus, inverseDifficultyScale, 0.1f, 1f);
            materialRewardMultiplier = ScaleFloat(materialRewardMultiplier, inverseDifficultyScale, 0.5f, 10f);
            dropOfficialWeightBonus = Mathf.Clamp(1f + (dropOfficialWeightBonus - 1f) * inverseDifficultyScale, 1f, 2f);
            offeringSilverCost = ScaleInt(offeringSilverCost, difficultyScale, 100, 5000);
            buffMoveSpeed = ScaleFloat(buffMoveSpeed, inverseDifficultyScale, 0f, 2f);
            buffWorkSpeed = ScaleFloat(buffWorkSpeed, inverseDifficultyScale, 0f, 2f);
            buffMood = ScaleFloat(buffMood, inverseDifficultyScale, 0f, 100f);
            buffDurationDays = ScaleFloat(buffDurationDays, inverseDifficultyScale, 0.1f, 10f);
            soloBlessingDurationDays = ScaleFloat(soloBlessingDurationDays, inverseDifficultyScale, 0.1f, 10f);
            soloBlessingMoveSpeed = ScaleFloat(soloBlessingMoveSpeed, inverseDifficultyScale, 0f, 2f);
            soloBlessingWorkSpeed = ScaleFloat(soloBlessingWorkSpeed, inverseDifficultyScale, 0f, 2f);
            soloBlessingShooting = ScaleFloat(soloBlessingShooting, inverseDifficultyScale, 0f, 1f);
            soloBlessingMelee = ScaleFloat(soloBlessingMelee, inverseDifficultyScale, 0f, 1f);
            soloBlessingLearning = ScaleFloat(soloBlessingLearning, inverseDifficultyScale, 0f, 2f);
            soloBlessingImmunity = ScaleFloat(soloBlessingImmunity, inverseDifficultyScale, 0f, 1f);
            soloBlessingConsciousness = ScaleFloat(soloBlessingConsciousness, inverseDifficultyScale, 0f, 1f);
            soloBlessingManipulation = ScaleFloat(soloBlessingManipulation, inverseDifficultyScale, 0f, 1f);
            soloBlessingMoving = ScaleFloat(soloBlessingMoving, inverseDifficultyScale, 0f, 1f);
            zoomiesRaidStrategy = raidStrategy;
        }
        private static float ScaleFloat(float value, float factor, float min, float max)
        {
            return Mathf.Clamp(value * factor, min, max);
        }
        private static int ScaleInt(int value, float factor, int min, int max)
        {
            return Mathf.Clamp(Mathf.RoundToInt(value * factor), min, max);
        }
        private static void EnsureRangeConsistency()
        {
            if (zoomiesTotalRaidsMax < zoomiesTotalRaidsMin)
            {
                zoomiesTotalRaidsMax = zoomiesTotalRaidsMin;
            }
            if (zoomiesWavesPerAttackMax < zoomiesWavesPerAttackMin)
            {
                zoomiesWavesPerAttackMax = zoomiesWavesPerAttackMin;
            }
            if (zoomiesConsecutiveGapMaxHours < zoomiesConsecutiveGapMinHours)
            {
                zoomiesConsecutiveGapMaxHours = zoomiesConsecutiveGapMinHours;
            }
            if (postZoomiesRestMaxDays < postZoomiesRestMinDays)
            {
                postZoomiesRestMaxDays = postZoomiesRestMinDays;
            }
            if (statusMaxDurationDays < statusMinDurationDays)
            {
                statusMaxDurationDays = statusMinDurationDays;
            }
            if (alchemyMaxChunks < alchemyMinChunks)
            {
                alchemyMaxChunks = alchemyMinChunks;
            }
            if (standardSetDurationMax < standardSetDurationMin)
            {
                standardSetDurationMax = standardSetDurationMin;
            }
            if (actionSetDurationMax < actionSetDurationMin)
            {
                actionSetDurationMax = actionSetDurationMin;
            }
            if (horrorSetDurationMax < horrorSetDurationMin)
            {
                horrorSetDurationMax = horrorSetDurationMin;
            }
            if (romanceSetDurationMax < romanceSetDurationMin)
            {
                romanceSetDurationMax = romanceSetDurationMin;
            }
            if (sciFiSetDurationMax < sciFiSetDurationMin)
            {
                sciFiSetDurationMax = sciFiSetDurationMin;
            }
            if (animeSetDurationMax < animeSetDurationMin)
            {
                animeSetDurationMax = animeSetDurationMin;
            }
            if (comedySetDurationMax < comedySetDurationMin)
            {
                comedySetDurationMax = comedySetDurationMin;
            }
        }
        public static void ResetToDefaults()
        {
            dailyInterestDecay = 5f;
            highMoodInterestGain = 1f;
            colonistDownedInterestGain = 8f;
            baseEventMultiplier = 1f;
            traderVisitorMultiplier = 1f;
            positiveEventChanceMultiplier = 1f;
            baseQuestChance = 0.15f;
            highInterestQuestBonus = 0.35f;
            longTermPeaceDecay = 3f;
            noNewColonistsPenalty = -10f;
            longTermPeaceThresholdDays = 7;
            longTermNoNewColonistsThresholdDays = 14;
            highRiskWealthPerColonist = 30000f;
            deepSleepThreshold = 15f;
            drowsyThreshold = 40f;
            attentiveThreshold = 75f;
            playfulThreshold = 95f;
            deepSleepGrumpinessThresholdDays = 15;
            deepSleepGrumpinessInterestGain = 30f;
            deepSleepGrumpinessRaidMultiplier = 5f;
            furyEventIntervalHours = 6f;
            crazyEventIntervalHours = 3f;
            zoomiesTotalRaidsMin = 5;
            zoomiesTotalRaidsMax = 10;
            zoomiesWavesPerAttackMin = 1;
            zoomiesWavesPerAttackMax = 4;
            zoomiesConsecutiveGapMinHours = 1f;
            zoomiesConsecutiveGapMaxHours = 3f;
            zoomiesDurationDays = 3f;
            zoomiesInterestPenalty = -40f;
            enablePostZoomiesRestStatus = true;
            postZoomiesRestMinDays = 2f;
            postZoomiesRestMaxDays = 3f;
            crazyAttackCount = 10;
            positiveEventIntervalHours = 24f;
            trendTrackingDurationDays = 1;
            maxRecentEvents = 5;
            zoomiesRaidStrategy = ZoomiesRaidStrategy.Consecutive;
            enableZoomiesSpecialRaidStrategies = true;
            storytellerPortraitIndex = 0;
            overlayGlobalPosX = -1f;
            overlayGlobalPosY = -1f;
            overlayResetPending = false;
            offeringSilverCost = 1000;
            offeringInterestDelta = -20f;
            enableZoomiesMaterialReward = true;
            materialRewardMultiplier = 2.5f;
            dropValueWeightExponent = 1.0f;
            dropOfficialWeightBonus = 1.15f;
            weightReforge = 8f;
            weightInspiration = 12f;
            weightBuff = 15f;
            weightAlchemy = 25f;
            weightNewRecruit = 5f;
            weightHeal = 10f;
            weightSkillFocus = 20f;
            weightSkillBoost = 20f;
            weightSingleBuff = 25f;
            buffMoveSpeed = 0.25f;
            buffWorkSpeed = 0.25f;
            buffMood = 15f;
            buffDurationDays = 1f;
            statusTriggerChance = 0.25f;
            statusMinDurationDays = 0.5f;
            statusMaxDurationDays = 0.8f;
            setEventChance = 0.25f;
            enablePreparationMode = true;
            preparationModeDays = 6f;
            alchemyMinChunks = 10;
            alchemyMaxChunks = 20;
            setTypeSwitchCost = 1000;
            enableHorrorWeather = true;
            enableHorrorAnomaly = true;
            standardSetDurationMin = 15;
            standardSetDurationMax = 30;
            actionSetDurationMin = 5;
            actionSetDurationMax = 10;
            horrorSetDurationMin = 3;
            horrorSetDurationMax = 7;
            romanceSetDurationMin = 7;
            romanceSetDurationMax = 15;
            sciFiSetDurationMin = 6;
            sciFiSetDurationMax = 12;
            animeSetDurationMin = 6;
            animeSetDurationMax = 12;
            comedySetDurationMin = 4;
            comedySetDurationMax = 9;
            kidnapCheckIntervalHours = 1f;
            kidnapReturnCheckDays = 1f;
            kidnapInterestGain = 6f;
            kidnapFavoredInterestGain = 12f;
            kidnapDeathInterestGain = 8f;
            kidnapFavoredDeathInterestGain = 15f;
            kidnapLostInterestGain = -6f;
            kidnapFavoredLostInterestGain = -12f;
            kidnapReturnInterestGain = 5f;
            kidnapReturnMiracleInterestGain = 12f;
            kidnapReturnDealInterestGain = 6f;
            kidnapReturnEscapeInterestGain = 3f;
            kidnapReturnBaseChance = 0.02f;
            kidnapReturnPerDayChance = 0.02f;
            kidnapReturnInterestFactor = 0.12f;
            kidnapReturnFavoredBonus = 0.05f;
            kidnapReturnMinDaysForEscape = 3f;
            kidnapPunishWindowDays = 6f;
            soloBlessingDurationDays = 1f;
            soloBlessingMoveSpeed = 0.6f;
            soloBlessingWorkSpeed = 0.6f;
            soloBlessingShooting = 0.25f;
            soloBlessingMelee = 0.25f;
            soloBlessingLearning = 0.6f;
            soloBlessingImmunity = 0.3f;
            soloBlessingConsciousness = 0.2f;
            soloBlessingManipulation = 0.2f;
            soloBlessingMoving = 0.2f;
            kidnapPunishDurationDays = 0.5f;
            kidnapPunishMoveSpeed = -0.25f;
            kidnapPunishShooting = -0.15f;
            kidnapPunishMelee = -0.15f;
            kidnapPunishWorkSpeed = -0.2f;
        }
        public override void ExposeData()
        {
            Scribe_Values.Look(ref dailyInterestDecay, "dailyInterestDecay", 5f);
            Scribe_Values.Look(ref highMoodInterestGain, "highMoodInterestGain", 1f);
            Scribe_Values.Look(ref colonistDownedInterestGain, "colonistDownedInterestGain", 8f);
            Scribe_Values.Look(ref baseEventMultiplier, "baseEventMultiplier", 1f);
            Scribe_Values.Look(ref traderVisitorMultiplier, "traderVisitorMultiplier", 1f);
            Scribe_Values.Look(ref positiveEventChanceMultiplier, "positiveEventChanceMultiplier", 1f);
            Scribe_Values.Look(ref baseQuestChance, "baseQuestChance", 0.15f);
            Scribe_Values.Look(ref highInterestQuestBonus, "highInterestQuestBonus", 0.35f);
            Scribe_Values.Look(ref longTermPeaceDecay, "longTermPeaceDecay", 3f);
            Scribe_Values.Look(ref noNewColonistsPenalty, "noNewColonistsPenalty", -10f);
            Scribe_Values.Look(ref longTermPeaceThresholdDays, "longTermPeaceThresholdDays", 7);
            Scribe_Values.Look(ref longTermNoNewColonistsThresholdDays, "longTermNoNewColonistsThresholdDays", 14);
            Scribe_Values.Look(ref highRiskWealthPerColonist, "highRiskWealthPerColonist", 30000f);
            Scribe_Values.Look(ref deepSleepThreshold, "deepSleepThreshold", 15f);
            Scribe_Values.Look(ref drowsyThreshold, "drowsyThreshold", 40f);
            Scribe_Values.Look(ref attentiveThreshold, "attentiveThreshold", 75f);
            Scribe_Values.Look(ref playfulThreshold, "playfulThreshold", 95f);
            Scribe_Values.Look(ref deepSleepGrumpinessThresholdDays, "deepSleepGrumpinessThresholdDays", 15);
            Scribe_Values.Look(ref deepSleepGrumpinessInterestGain, "deepSleepGrumpinessInterestGain", 30f);
            Scribe_Values.Look(ref deepSleepGrumpinessRaidMultiplier, "deepSleepGrumpinessRaidMultiplier", 5f);
            Scribe_Values.Look(ref furyEventIntervalHours, "furyEventIntervalHours", 6f);
            Scribe_Values.Look(ref crazyEventIntervalHours, "crazyEventIntervalHours", 3f);
            Scribe_Values.Look(ref zoomiesTotalRaidsMin, "zoomiesTotalRaidsMin", 5);
            Scribe_Values.Look(ref zoomiesTotalRaidsMax, "zoomiesTotalRaidsMax", 10);
            Scribe_Values.Look(ref zoomiesWavesPerAttackMin, "zoomiesWavesPerAttackMin", 1);
            Scribe_Values.Look(ref zoomiesWavesPerAttackMax, "zoomiesWavesPerAttackMax", 4);
            Scribe_Values.Look(ref zoomiesConsecutiveGapMinHours, "zoomiesConsecutiveGapMinHours", 1f);
            Scribe_Values.Look(ref zoomiesConsecutiveGapMaxHours, "zoomiesConsecutiveGapMaxHours", 3f);
            if (zoomiesTotalRaidsMax < zoomiesTotalRaidsMin)
            {
                zoomiesTotalRaidsMax = zoomiesTotalRaidsMin;
            }
            if (zoomiesWavesPerAttackMax < zoomiesWavesPerAttackMin)
            {
                zoomiesWavesPerAttackMax = zoomiesWavesPerAttackMin;
            }
            if (zoomiesConsecutiveGapMaxHours < zoomiesConsecutiveGapMinHours)
            {
                zoomiesConsecutiveGapMaxHours = zoomiesConsecutiveGapMinHours;
            }
            Scribe_Values.Look(ref zoomiesDurationDays, "zoomiesDurationDays", 3f);
            Scribe_Values.Look(ref zoomiesInterestPenalty, "zoomiesInterestPenalty", -40f);
            Scribe_Values.Look(ref enablePostZoomiesRestStatus, "enablePostZoomiesRestStatus", true);
            Scribe_Values.Look(ref postZoomiesRestMinDays, "postZoomiesRestMinDays", 2f);
            Scribe_Values.Look(ref postZoomiesRestMaxDays, "postZoomiesRestMaxDays", 3f);
            Scribe_Values.Look(ref crazyAttackCount, "crazyAttackCount", 10);
            Scribe_Values.Look(ref positiveEventIntervalHours, "positiveEventIntervalHours", 24f);
            Scribe_Values.Look(ref trendTrackingDurationDays, "trendTrackingDurationDays", 1);
            Scribe_Values.Look(ref maxRecentEvents, "maxRecentEvents", 5);
            Scribe_Values.Look(ref zoomiesRaidStrategy, "zoomiesRaidStrategy", ZoomiesRaidStrategy.Consecutive);
            Scribe_Values.Look(ref enableZoomiesSpecialRaidStrategies, "enableZoomiesSpecialRaidStrategies", true);
            Scribe_Values.Look(ref storytellerPortraitIndex, "storytellerPortraitIndex", 0);
            Scribe_Values.Look(ref overlayGlobalPosX, "overlayGlobalPosX", -1f);
            Scribe_Values.Look(ref overlayGlobalPosY, "overlayGlobalPosY", -1f);
            Scribe_Values.Look(ref overlayResetPending, "overlayResetPending", false);
            Scribe_Values.Look(ref offeringSilverCost, "offeringSilverCost", 1000);
            Scribe_Values.Look(ref offeringInterestDelta, "offeringInterestDelta", -20f);
            Scribe_Values.Look(ref enableZoomiesMaterialReward, "enableZoomiesMaterialReward", true);
            Scribe_Values.Look(ref materialRewardMultiplier, "materialRewardMultiplier", 2.5f);
            Scribe_Values.Look(ref dropValueWeightExponent, "dropValueWeightExponent", 1.0f);
            Scribe_Values.Look(ref dropOfficialWeightBonus, "dropOfficialWeightBonus", 1.15f);
            Scribe_Values.Look(ref weightReforge, "weightReforge", 8f);
            Scribe_Values.Look(ref weightInspiration, "weightInspiration", 12f);
            Scribe_Values.Look(ref weightBuff, "weightBuff", 15f);
            Scribe_Values.Look(ref weightAlchemy, "weightAlchemy", 25f);
            Scribe_Values.Look(ref weightNewRecruit, "weightNewRecruit", 5f);
            Scribe_Values.Look(ref weightHeal, "weightHeal", 10f);
            Scribe_Values.Look(ref weightSkillFocus, "weightSkillFocus", 20f);
            Scribe_Values.Look(ref weightSkillBoost, "weightSkillBoost", 20f);
            Scribe_Values.Look(ref weightSingleBuff, "weightSingleBuff", 25f);
            Scribe_Values.Look(ref buffMoveSpeed, "buffMoveSpeed", 0.25f);
            Scribe_Values.Look(ref buffWorkSpeed, "buffWorkSpeed", 0.25f);
            Scribe_Values.Look(ref buffMood, "buffMood", 15f);
            Scribe_Values.Look(ref buffDurationDays, "buffDurationDays", 1f);
            Scribe_Values.Look(ref statusTriggerChance, "statusTriggerChance", 0.25f);
            Scribe_Values.Look(ref statusMinDurationDays, "statusMinDurationDays", 0.5f);
            Scribe_Values.Look(ref statusMaxDurationDays, "statusMaxDurationDays", 0.8f);
            Scribe_Values.Look(ref setEventChance, "setEventChance", 0.25f);
            Scribe_Values.Look(ref enablePreparationMode, "enablePreparationMode", true);
            Scribe_Values.Look(ref preparationModeDays, "preparationModeDays", 6f);
            Scribe_Values.Look(ref alchemyMinChunks, "alchemyMinChunks", 10);
            Scribe_Values.Look(ref alchemyMaxChunks, "alchemyMaxChunks", 20);
            Scribe_Values.Look(ref setTypeSwitchCost, "setTypeSwitchCost", 1000);
            Scribe_Values.Look(ref enableHorrorWeather, "enableHorrorWeather", true);
            Scribe_Values.Look(ref enableHorrorAnomaly, "enableHorrorAnomaly", true);
            Scribe_Values.Look(ref standardSetDurationMin, "standardSetDurationMin", 15);
            Scribe_Values.Look(ref standardSetDurationMax, "standardSetDurationMax", 30);
            Scribe_Values.Look(ref actionSetDurationMin, "actionSetDurationMin", 5);
            Scribe_Values.Look(ref actionSetDurationMax, "actionSetDurationMax", 10);
            Scribe_Values.Look(ref horrorSetDurationMin, "horrorSetDurationMin", 3);
            Scribe_Values.Look(ref horrorSetDurationMax, "horrorSetDurationMax", 7);
            Scribe_Values.Look(ref romanceSetDurationMin, "romanceSetDurationMin", 7);
            Scribe_Values.Look(ref romanceSetDurationMax, "romanceSetDurationMax", 15);
            Scribe_Values.Look(ref sciFiSetDurationMin, "sciFiSetDurationMin", 6);
            Scribe_Values.Look(ref sciFiSetDurationMax, "sciFiSetDurationMax", 12);
            Scribe_Values.Look(ref animeSetDurationMin, "animeSetDurationMin", 6);
            Scribe_Values.Look(ref animeSetDurationMax, "animeSetDurationMax", 12);
            Scribe_Values.Look(ref comedySetDurationMin, "comedySetDurationMin", 4);
            Scribe_Values.Look(ref comedySetDurationMax, "comedySetDurationMax", 9);
            Scribe_Collections.Look(ref disabledIncidents, "disabledIncidents", LookMode.Value);
            if (disabledIncidents == null) disabledIncidents = new List<string>();
            Scribe_Values.Look(ref kidnapCheckIntervalHours, "kidnapCheckIntervalHours", 1f);
            Scribe_Values.Look(ref kidnapReturnCheckDays, "kidnapReturnCheckDays", 1f);
            Scribe_Values.Look(ref kidnapInterestGain, "kidnapInterestGain", 6f);
            Scribe_Values.Look(ref kidnapFavoredInterestGain, "kidnapFavoredInterestGain", 12f);
            Scribe_Values.Look(ref kidnapDeathInterestGain, "kidnapDeathInterestGain", 8f);
            Scribe_Values.Look(ref kidnapFavoredDeathInterestGain, "kidnapFavoredDeathInterestGain", 15f);
            Scribe_Values.Look(ref kidnapLostInterestGain, "kidnapLostInterestGain", -6f);
            Scribe_Values.Look(ref kidnapFavoredLostInterestGain, "kidnapFavoredLostInterestGain", -12f);
            Scribe_Values.Look(ref kidnapReturnInterestGain, "kidnapReturnInterestGain", 5f);
            Scribe_Values.Look(ref kidnapReturnMiracleInterestGain, "kidnapReturnMiracleInterestGain", 12f);
            Scribe_Values.Look(ref kidnapReturnDealInterestGain, "kidnapReturnDealInterestGain", 6f);
            Scribe_Values.Look(ref kidnapReturnEscapeInterestGain, "kidnapReturnEscapeInterestGain", 3f);
            Scribe_Values.Look(ref kidnapReturnBaseChance, "kidnapReturnBaseChance", 0.02f);
            Scribe_Values.Look(ref kidnapReturnPerDayChance, "kidnapReturnPerDayChance", 0.02f);
            Scribe_Values.Look(ref kidnapReturnInterestFactor, "kidnapReturnInterestFactor", 0.12f);
            Scribe_Values.Look(ref kidnapReturnFavoredBonus, "kidnapReturnFavoredBonus", 0.05f);
            Scribe_Values.Look(ref kidnapReturnMinDaysForEscape, "kidnapReturnMinDaysForEscape", 3f);
            Scribe_Values.Look(ref kidnapPunishWindowDays, "kidnapPunishWindowDays", 6f);
            Scribe_Values.Look(ref soloBlessingDurationDays, "soloBlessingDurationDays", 1f);
            Scribe_Values.Look(ref soloBlessingMoveSpeed, "soloBlessingMoveSpeed", 0.6f);
            Scribe_Values.Look(ref soloBlessingWorkSpeed, "soloBlessingWorkSpeed", 0.6f);
            Scribe_Values.Look(ref soloBlessingShooting, "soloBlessingShooting", 0.25f);
            Scribe_Values.Look(ref soloBlessingMelee, "soloBlessingMelee", 0.25f);
            Scribe_Values.Look(ref soloBlessingLearning, "soloBlessingLearning", 0.6f);
            Scribe_Values.Look(ref soloBlessingImmunity, "soloBlessingImmunity", 0.3f);
            Scribe_Values.Look(ref soloBlessingConsciousness, "soloBlessingConsciousness", 0.2f);
            Scribe_Values.Look(ref soloBlessingManipulation, "soloBlessingManipulation", 0.2f);
            Scribe_Values.Look(ref soloBlessingMoving, "soloBlessingMoving", 0.2f);
            Scribe_Values.Look(ref kidnapPunishDurationDays, "kidnapPunishDurationDays", 0.5f);
            Scribe_Values.Look(ref kidnapPunishMoveSpeed, "kidnapPunishMoveSpeed", -0.25f);
            Scribe_Values.Look(ref kidnapPunishShooting, "kidnapPunishShooting", -0.15f);
            Scribe_Values.Look(ref kidnapPunishMelee, "kidnapPunishMelee", -0.15f);
            Scribe_Values.Look(ref kidnapPunishWorkSpeed, "kidnapPunishWorkSpeed", -0.2f);
            base.ExposeData();
        }
    }
}
