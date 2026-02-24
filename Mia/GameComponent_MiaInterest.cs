﻿﻿﻿using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using RimWorld.QuestGen;
using Verse.AI.Group;
using RimWorld.Planet;
namespace Mia
{
    public enum MiaSetType
    {
        Standard,
        Action,
        Horror,
        Romance,
        SciFi,
        Anime,
        Comedy
    }
    public enum MiaStatusType
    {
        None,
        Slacking,
        Tipsy,
        Excited,
        Bored,
        Generous,
        Sleepy,
        PostZoomiesRest
    }
    public class GameComponent_MiaInterest : GameComponent
    {
        public float interestLevel = 50f; 
        public Pawn favoredPawn;
        public bool isFuryMode;
        public bool isCrazyMode;
        public MiaStatusType currentStatus = MiaStatusType.None;
        public int statusEndTick = 0;
        public int miaAvatarTokens = 0;
        public bool miaAvatarJoined = false;
        public int unknownGiftCooldown = 0; 
        public float overlayPosX = -1f;
        public float overlayPosY = -1f;
        public int crazyAttacksRemaining;
        public bool isPreparationMode = false;
        public int preparationEndTick = -1;
        private bool preparationStartupProcessed = false;
        private int preparationLastTick = -1;
        private int lastFireCheckTick;
        private int lastRiskCheckTick;
        private int lastPositiveEventTick;
        private int lastQuestTick;
        private int lastFuryEventTick;
        private int lastCrazyAttackTick;
        private int deepSleepStartTick = -1;
        public int zoomiesStartTick = -1;
        private bool deepSleepGrumpinessFired;
        private int zoomiesPlannedTotalRaids;
        private int zoomiesPlannedRemainingRaids;
        private int zoomiesNextScheduledIndex;
        private int zoomiesNextConsecutiveRaidTick = -1;
        private List<ZoomiesScheduledAttack> zoomiesSchedule = new List<ZoomiesScheduledAttack>();
        private bool zoomiesTimeoutReached;
        private int lastKidnapCheckTick;
        private int postLoadIncidentGraceUntilTick = -1;
        public int zoomiesQueuedRaids = 0;
        public HashSet<Pawn> currentWavePawns = new HashSet<Pawn>();
        public float currentWavePoints = 0f;
        public bool isRegisteringZoomiesRaid = false;
        private List<KidnapInfo> kidnappedPawns = new List<KidnapInfo>();
        private HashSet<Pawn> lastKnownColonists = new HashSet<Pawn>();
        private HashSet<Pawn> pawnsBeingKidnapped = new HashSet<Pawn>();
        private Faction pendingKidnapPunishFaction;
        private int pendingKidnapPunishExpiresTick;
        private int legendaryCraftCharges;
        private int calmMindUntilTick = -1;
        private int gestaltMindUntilTick = -1;
        private Faction lastRaidFaction;
        private int lastRaidFactionTick;
        private List<MiaStatusType> recentStatusTriggers = new List<MiaStatusType>();
        private float lastInterestLevel;
        private int interestTrendTicks = 0;
        private const int ZoomiesRewardEnvelopeTimeoutTicks = 60000;
        private const float HighDifficultyThreatScaleCap = 5f;
        private const int PostLoadIncidentGraceTicks = 2500;
        private int TrendTrackingDuration => MiaSettings.trendTrackingDurationDays * 60000; 
        public bool IsZoomiesCarryoverActive => zoomiesTimeoutReached;
        public class InterestEvent : IExposable
        {
            public string source;
            public float amount;
            public int tick;
            public void ExposeData()
            {
                Scribe_Values.Look(ref source, "source", "");
                Scribe_Values.Look(ref amount, "amount", 0f);
                Scribe_Values.Look(ref tick, "tick", 0);
            }
        }
        public class ZoomiesScheduledAttack : IExposable
        {
            public int offsetTicks;
            public int waveCount;
            public void ExposeData()
            {
                Scribe_Values.Look(ref offsetTicks, "offsetTicks", 0);
                Scribe_Values.Look(ref waveCount, "waveCount", 1);
            }
        }
        private System.Collections.Generic.List<InterestEvent> recentEvents = new System.Collections.Generic.List<InterestEvent>();
        public int ZoomiesPlannedTotalRaids => zoomiesPlannedTotalRaids;
        public int ZoomiesPlannedRemainingRaids => zoomiesPlannedRemainingRaids;
        public int ZoomiesPendingRaidsForDisplay
        {
            get
            {
                int pending = GetZoomiesPendingRaidEntryCount();
                if (pending > 0) return pending;
                return Mathf.Max(0, zoomiesPlannedRemainingRaids);
            }
        }
        private int MaxRecentEvents => MiaSettings.maxRecentEvents;
        private float DecayPerTick => MiaSettings.dailyInterestDecay / 60000f;
        private int DeepSleepGrumpinessThresholdTicks => MiaSettings.deepSleepGrumpinessThresholdDays * 60000;
        private float DeepSleepGrumpinessInterestGain => MiaSettings.deepSleepGrumpinessInterestGain;
        private int FuryEventIntervalTicks => Mathf.RoundToInt(MiaSettings.furyEventIntervalHours * 2500f); 
        private int CrazyEventIntervalTicks => Mathf.RoundToInt(MiaSettings.crazyEventIntervalHours * 2500f);
        private int ZoomiesDurationTicks => Mathf.RoundToInt(MiaSettings.zoomiesDurationDays * 60000f);
        private float ZoomiesInterestPenalty => MiaSettings.zoomiesInterestPenalty;
        private int CrazyAttackCount => MiaSettings.crazyAttackCount;
        private int PositiveEventIntervalTicks => Mathf.RoundToInt(MiaSettings.positiveEventIntervalHours * 2500f);
        private int lastMajorEventTick = 0;
        private int LongTermPeaceThresholdTicks => MiaSettings.longTermPeaceThresholdDays * 60000;
        private float LongTermPeaceDecayPerTick => MiaSettings.longTermPeaceDecay / 60000f; 
        private int lastNewColonistTick = 0;
        private int LongTermNoNewColonistsThresholdTicks => MiaSettings.longTermNoNewColonistsThresholdDays * 60000;
        private float NoNewColonistsPenalty => MiaSettings.noNewColonistsPenalty; 
        private bool noNewColonistsPenaltyApplied = false;
        public Dictionary<Pawn, MiaPersonaDef> pawnPersonas = new Dictionary<Pawn, MiaPersonaDef>();
        private Dictionary<Pawn, int> personaGoodActionLastTick = new Dictionary<Pawn, int>();
        private Dictionary<Pawn, int> personaBadActionLastTick = new Dictionary<Pawn, int>();
        private List<Lord> lordInfoLoadKeys = new List<Lord>();
        private List<MiaRaidRewardTracker.RaidInfo> lordInfoLoadValues = new List<MiaRaidRewardTracker.RaidInfo>();
        private int PersonaActionCooldownTicks => 60000;
        public int nextIncidentID = 1;
        public Dictionary<Lord, MiaRaidRewardTracker.RaidInfo> lordInfo = new Dictionary<Lord, MiaRaidRewardTracker.RaidInfo>();
        public HashSet<int> rewardedZoomiesIncidentIds = new HashSet<int>();
        public void AssignPersona(Pawn pawn, MiaPersonaDef def)
        {
            Pawn existingOwner = GetPersonaOwner(def);
            if (existingOwner != null && existingOwner != pawn)
            {
                RemovePersona(existingOwner);
            }
            if (pawnPersonas.ContainsKey(pawn))
            {
                RemovePersona(pawn);
            }
            pawnPersonas[pawn] = def;
            def.Worker.OnAssigned(pawn);
            var logicDef = HediffDef.Named("Mia_PersonaLogic");
            if (logicDef != null && pawn.health != null && !pawn.health.hediffSet.HasHediff(logicDef))
            {
                pawn.health.AddHediff(logicDef);
            }
        }
        public void RemovePersona(Pawn pawn)
        {
            if (pawnPersonas.ContainsKey(pawn))
            {
                pawnPersonas[pawn].Worker.OnUnassigned(pawn);
                pawnPersonas.Remove(pawn);
                personaGoodActionLastTick.Remove(pawn);
                personaBadActionLastTick.Remove(pawn);
                var logicDef = HediffDef.Named("Mia_PersonaLogic");
                if (logicDef != null && pawn.health != null)
                {
                    var h = pawn.health.hediffSet.GetFirstHediffOfDef(logicDef);
                    if (h != null) pawn.health.RemoveHediff(h);
                }
            }
        }
        public MiaPersonaDef GetPersona(Pawn pawn)
        {
            if (pawnPersonas.TryGetValue(pawn, out MiaPersonaDef def))
            {
                return def;
            }
            return null;
        }
        public Pawn GetPersonaOwner(MiaPersonaDef def)
        {
            foreach (var kvp in pawnPersonas)
            {
                if (kvp.Value == def)
                {
                    return kvp.Key;
                }
            }
            return null;
        }
        public bool TryConsumePersonaActionCooldown(Pawn pawn, bool isGoodAction)
        {
            if (pawn == null) return false;
            if (Find.TickManager == null) return false;
            int ticksNow = Find.TickManager.TicksGame;
            var dict = isGoodAction ? personaGoodActionLastTick : personaBadActionLastTick;
            if (dict.TryGetValue(pawn, out int lastTick))
            {
                if (ticksNow - lastTick < PersonaActionCooldownTicks) return false;
            }
            dict[pawn] = ticksNow;
            return true;
        }
        private static bool TryGetAnyPlayerHomeMap(out Map map)
        {
            map = Find.AnyPlayerHomeMap;
            return map != null;
        }
        private static LookTargets MapCenterLookTargets(Map map)
        {
            return map != null ? new LookTargets(new TargetInfo(map.Center, map)) : LookTargets.Invalid;
        }
        private static LookTargets AnyPlayerHomeMapLookTargets()
        {
            return TryGetAnyPlayerHomeMap(out Map map) ? MapCenterLookTargets(map) : LookTargets.Invalid;
        }
        public GameComponent_MiaInterest(Game game)
        {
        }
        public InterestStage CurrentStage
        {
            get
            {
                if (isFuryMode || isCrazyMode) return InterestStage.Fury;
                if (interestLevel <= MiaSettings.deepSleepThreshold) return InterestStage.DeepSleep;
                if (interestLevel <= MiaSettings.drowsyThreshold) return InterestStage.Drowsy;
                if (interestLevel <= MiaSettings.attentiveThreshold) return InterestStage.Attentive;
                if (interestLevel <= MiaSettings.playfulThreshold) return InterestStage.Playful;
                return InterestStage.Zoomies;
            }
        }
        public override void GameComponentTick()
        {
            base.GameComponentTick();
            if (Find.TickManager == null) return;
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            int ticksNow = Find.TickManager.TicksGame;
            if (!preparationStartupProcessed)
            {
                preparationStartupProcessed = true;
                if (MiaSettings.enablePreparationMode && ticksNow < 360000)
                {
                    StartPreparationMode();
                }
            }
            if (isPreparationMode)
            {
                interestLevel = 50f;
                if (preparationLastTick < 0) preparationLastTick = ticksNow;
                int pausedDelta = ticksNow - preparationLastTick;
                if (pausedDelta > 0)
                {
                    lastMajorEventTick += pausedDelta;
                    lastNewColonistTick += pausedDelta;
                    preparationLastTick = ticksNow;
                }
                if (ticksNow >= preparationEndTick)
                {
                    EndPreparationMode();
                }
                return; 
            }
            if (Find.TickManager.TicksGame % 60 == 0) 
            {
                DecayInterest(DecayPerTick * 60f);
                TickGestaltMindLock(ticksNow);
                if (!isFuryMode && !isCrazyMode && ticksNow - lastMajorEventTick > LongTermPeaceThresholdTicks)
                {
                    DecayInterest(LongTermPeaceDecayPerTick * 60f);
                }
                if (!isFuryMode && !isCrazyMode && !noNewColonistsPenaltyApplied && ticksNow - lastNewColonistTick > LongTermNoNewColonistsThresholdTicks)
                {
                    AddInterest(NoNewColonistsPenalty, "Mia_LackOfFreshBlood".Translate());
                    noNewColonistsPenaltyApplied = true;
                }
            }
            InterestStage stageNow = CurrentStage;
            if (!isFuryMode && !isCrazyMode && stageNow == InterestStage.DeepSleep)
            {
                if (deepSleepStartTick < 0) deepSleepStartTick = ticksNow;
                if (!deepSleepGrumpinessFired && ticksNow - deepSleepStartTick >= DeepSleepGrumpinessThresholdTicks)
                {
                    if (TryGetAnyPlayerHomeMap(out Map map))
                    {
                        ForceHumanRaid(map, MiaSettings.deepSleepGrumpinessRaidMultiplier, allowHiddenFactions: true);
                        AddInterest(DeepSleepGrumpinessInterestGain, "Mia_Grumpiness".Translate());
                        Find.LetterStack.ReceiveLetter("Mia_Grumpiness".Translate(), "Mia_GrumpinessDesc".Translate(), LetterDefOf.ThreatBig, MapCenterLookTargets(map));
                        deepSleepGrumpinessFired = true;
                    }
                }
            }
            else
            {
                deepSleepStartTick = -1;
                deepSleepGrumpinessFired = false;
            }
            if (isCrazyMode)
            {
                if (TryGetAnyPlayerHomeMap(out Map map))
                {
                    if (lastCrazyAttackTick == 0)
                    {
                        lastCrazyAttackTick = ticksNow;
                    }
                    else if (ticksNow - lastCrazyAttackTick >= CrazyEventIntervalTicks)
                    {
                        lastCrazyAttackTick = ticksNow;
                        if (crazyAttacksRemaining > 0)
                        {
                            ForceCrazyRaid(map);
                            crazyAttacksRemaining--;
                            if (crazyAttacksRemaining <= 0)
                            {
                                EndCrazyMode();
                            }
                        }
                        else
                        {
                            EndCrazyMode();
                        }
                    }
                }
            }
            if (Find.TickManager.TicksGame - lastFireCheckTick >= 2500)
            {
                lastFireCheckTick = Find.TickManager.TicksGame;
                CheckFire();
                CheckStatusExpiration();
            }
            bool inZoomiesStage = CurrentStage == InterestStage.Zoomies;
            if (inZoomiesStage && Find.Storyteller.def.defName == "Mia")
            {
                Map map = Find.AnyPlayerHomeMap;
                if (ShouldRestartZoomiesSession(ticksNow))
                {
                    StartZoomiesSession(ticksNow);
                }
                if (ticksNow % 250 == 0 && !isRegisteringZoomiesRaid && MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Consecutive && zoomiesQueuedRaids > 0)
                {
                    if (!AnyZoomiesThreatRemaining(map))
                    {
                        NotifyZoomiesRaidDefeated();
                    }
                }
                TryTriggerScheduledZoomiesAttacks(map, ticksNow);
                if (ticksNow - zoomiesStartTick >= ZoomiesDurationTicks && !zoomiesTimeoutReached)
                {
                    EndZoomiesAndStartRest(ticksNow);
                }
            }
            else
            {
                if (zoomiesTimeoutReached)
                {
                    if (TryGetAnyPlayerHomeMap(out Map map))
                    {
                        TryTriggerScheduledZoomiesAttacks(map, ticksNow);
                    }
                }
                else
                {
                    ClearZoomiesRaidPlanState();
                }
                if (ticksNow % 250 == 0 && !isRegisteringZoomiesRaid && MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Consecutive && zoomiesQueuedRaids > 0)
                {
                    if (TryGetAnyPlayerHomeMap(out Map queuedMap))
                    {
                        if (!AnyZoomiesThreatRemaining(queuedMap))
                        {
                            NotifyZoomiesRaidDefeated();
                        }
                    }
                }
                if (zoomiesTimeoutReached && GetZoomiesPendingRaidEntryCount() <= 0 && currentWavePoints <= 0f)
                {
                    zoomiesTimeoutReached = false;
                    ClearZoomiesRaidPlanState();
                }
            }
            if (isFuryMode && !isCrazyMode)
            {
                if (TryGetAnyPlayerHomeMap(out Map map))
                {
                    if (lastFuryEventTick == 0)
                    {
                        lastFuryEventTick = ticksNow;
                    }
                    else if (ticksNow - lastFuryEventTick >= FuryEventIntervalTicks)
                    {
                        lastFuryEventTick = ticksNow;
                        ForceFuryRaid(map);
                    }
                }
            }
            int kidnapCheckInterval = Mathf.Max(60, Mathf.RoundToInt(MiaSettings.kidnapCheckIntervalHours * 2500f));
            if (ticksNow - lastKidnapCheckTick >= kidnapCheckInterval)
            {
                lastKidnapCheckTick = ticksNow;
                CheckKidnappings();
                CheckKidnapReturns();
                if (pendingKidnapPunishFaction != null && ticksNow > pendingKidnapPunishExpiresTick)
                {
                    pendingKidnapPunishFaction = null;
                }
            }
            if (Find.TickManager.TicksGame - lastRiskCheckTick >= 60000)
            {
                lastRiskCheckTick = ticksNow;
                bool allowTimedIncidentChecks = ticksNow >= postLoadIncidentGraceUntilTick;
                CheckRisk();
                if (allowTimedIncidentChecks)
                {
                    CheckPositiveEvents();
                    CheckQuestEvents();
                }
                CheckHighMood();
                TryTriggerStatus();
            }
            if (Find.TickManager.TicksGame % 60000 == 1234)
            {
                ResolveFavoredPawn();
            }
            if (Find.TickManager.TicksGame % 2500 == 137)
            {
                AdjustStorytellerMtb();
            }
        }
        private static Dictionary<StorytellerCompProperties, float> originalMtbDays = new Dictionary<StorytellerCompProperties, float>();
        private void AdjustStorytellerMtb()
        {
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            float multiplier = 1f;
            InterestStage stage = CurrentStage;
             switch (stage)
            {
                case InterestStage.DeepSleep: multiplier = 0.3f; break;
                case InterestStage.Drowsy: multiplier = 0.7f; break;
                case InterestStage.Attentive: multiplier = 1.2f; break;
                case InterestStage.Playful: multiplier = 1.8f; break;
                case InterestStage.Zoomies: multiplier = 2.5f; break;
            }
            multiplier *= MiaSettings.baseEventMultiplier;
            foreach (var comp in Find.Storyteller.def.comps)
            {
                float baseMtb = -1f;
                if (comp is StorytellerCompProperties_RandomMain c2)
                {
                    if (!originalMtbDays.ContainsKey(comp)) originalMtbDays[comp] = c2.mtbDays;
                    baseMtb = originalMtbDays[comp];
                    if (baseMtb > 0) c2.mtbDays = baseMtb / multiplier;
                }
            }
        }
        private bool ShouldRestartZoomiesSession(int ticksNow)
        {
            if (zoomiesStartTick < 0) return true;
            if (zoomiesTimeoutReached) return true;
            if (zoomiesStartTick > ticksNow) return true;
            return false;
        }
        private void StartZoomiesSession(int ticksNow)
        {
            zoomiesStartTick = ticksNow;
            zoomiesTimeoutReached = false;
            zoomiesQueuedRaids = 0;
            zoomiesNextConsecutiveRaidTick = -1;
            ResetZoomiesWave();
            BuildZoomiesSchedule();
            if (currentStatus == MiaStatusType.Slacking)
            {
                currentStatus = MiaStatusType.None;
                statusEndTick = 0;
            }
        }
        public void NotifyZoomiesRaidDefeated()
        {
            if (zoomiesQueuedRaids > 0)
            {
                int ticksNow = Find.TickManager?.TicksGame ?? 0;
                if (MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Consecutive)
                {
                    if (zoomiesNextConsecutiveRaidTick < 0)
                    {
                        float minHours = Mathf.Max(0.1f, MiaSettings.zoomiesConsecutiveGapMinHours);
                        float maxHours = Mathf.Max(minHours, MiaSettings.zoomiesConsecutiveGapMaxHours);
                        int delayTicks = Mathf.RoundToInt(Rand.Range(minHours, maxHours) * 2500f);
                        delayTicks = Mathf.Max(1, delayTicks);
                        zoomiesNextConsecutiveRaidTick = ticksNow + delayTicks;
                        if (Prefs.DevMode)
                        {
                            float remainHours = Mathf.Max(0f, (zoomiesNextConsecutiveRaidTick - ticksNow) / 2500f);
                            Messages.Message("Mia_Msg_ZoomiesConsecutiveNextDebug".Translate(remainHours.ToString("F1"), zoomiesQueuedRaids.ToString()), MessageTypeDefOf.NeutralEvent, false);
                        }
                    }
                    if (ticksNow < zoomiesNextConsecutiveRaidTick)
                    {
                        return;
                    }
                }
                if (TryGetAnyPlayerHomeMap(out Map map))
                {
                    if (ForceZoomiesEvent(map))
                    {
                        zoomiesQueuedRaids--;
                        zoomiesPlannedRemainingRaids = Mathf.Max(0, zoomiesPlannedRemainingRaids - 1);
                        zoomiesNextConsecutiveRaidTick = -1;
                        if (Prefs.DevMode)
                        {
                            Messages.Message("Mia_Msg_ZoomiesConsecutiveTriggeredDebug".Translate(zoomiesQueuedRaids.ToString()), MessageTypeDefOf.NeutralEvent, false);
                        }
                        Find.LetterStack.ReceiveLetter("Mia_Zoomies_NextWave".Translate(), "Mia_Zoomies_NextWaveDesc".Translate(zoomiesQueuedRaids), LetterDefOf.ThreatBig, MapCenterLookTargets(map));
                    }
                }
            }
        }
        public void ResetZoomiesWave()
        {
            currentWavePawns.Clear();
            currentWavePoints = 0f;
            isRegisteringZoomiesRaid = false;
        }
        private int GetZoomiesPendingRaidEntryCount()
        {
            int pending = Mathf.Max(0, zoomiesQueuedRaids);
            if (zoomiesSchedule == null)
            {
                return pending;
            }

            int startIndex = Mathf.Clamp(zoomiesNextScheduledIndex, 0, zoomiesSchedule.Count);
            for (int i = startIndex; i < zoomiesSchedule.Count; i++)
            {
                ZoomiesScheduledAttack scheduled = zoomiesSchedule[i];
                if (scheduled == null)
                {
                    continue;
                }
                pending += Mathf.Max(1, scheduled.waveCount);
            }
            return pending;
        }
        private void ClearZoomiesRaidPlanState()
        {
            zoomiesStartTick = -1;
            zoomiesPlannedTotalRaids = 0;
            zoomiesPlannedRemainingRaids = 0;
            zoomiesNextScheduledIndex = 0;
            zoomiesQueuedRaids = 0;
            zoomiesNextConsecutiveRaidTick = -1;
            zoomiesSchedule.Clear();
            if (currentWavePawns.Count == 0)
            {
                ResetZoomiesWave();
            }
        }
        private void EndZoomiesAndStartRest(int ticksNow)
        {
            int pendingEntries = GetZoomiesPendingRaidEntryCount();
            AddInterest(ZoomiesInterestPenalty, "Mia_ZoomiesEnded".Translate());

            // Ensure the stage actually exits Zoomies even if a status modified penalty behavior.
            float nonZoomiesCap = Mathf.Max(0f, MiaSettings.playfulThreshold - 0.01f);
            if (interestLevel > nonZoomiesCap)
            {
                interestLevel = nonZoomiesCap;
            }

            TriggerPostZoomiesRestStatus(ticksNow);
            if (pendingEntries > 0)
            {
                zoomiesTimeoutReached = true;
                if (zoomiesQueuedRaids <= 0)
                {
                    zoomiesNextConsecutiveRaidTick = -1;
                }
                return;
            }
            zoomiesTimeoutReached = false;
            ClearZoomiesRaidPlanState();
        }
        public bool TryOpenZoomiesRewardChoiceDialog()
        {
            List<MiaRewardOption> options = MiaRewardWorker.GenerateOptions(2);
            if (options == null || options.Count < 2)
            {
                return false;
            }

            Find.WindowStack.Add(new Dialog_MiaRewardChoice(options));
            return true;
        }
        public void QueueZoomiesRewardEnvelope(Map sourceMap)
        {
            Map map = sourceMap ?? Find.AnyPlayerHomeMap;
            LookTargets targets = LookTargets.Invalid;
            ChoiceLetter_MiaZoomiesRewardEnvelope letter = new ChoiceLetter_MiaZoomiesRewardEnvelope
            {
                ID = MiaLetterIdUtility.GetNextRuntimeLetterId(),
                def = LetterDefOf.PositiveEvent,
                Label = "Mia_Letter_ZoomiesRewardEnvelope".Translate(),
                title = "Mia_Letter_ZoomiesRewardEnvelope".Translate(),
                Text = "Mia_Letter_ZoomiesRewardEnvelopeDesc".Translate(),
                lookTargets = targets,
                map = map
            };
            letter.StartTimeout(ZoomiesRewardEnvelopeTimeoutTicks);
            Find.LetterStack.ReceiveLetter(letter);
        }
        public bool AnyZoomiesThreatRemaining(Map map)
        {
            if (map == null) return false;
            currentWavePawns.RemoveWhere(p => p == null || p.Dead || p.Destroyed || (p.MapHeld == null && !p.Spawned));
            foreach (var p in currentWavePawns)
            {
                if (p.MapHeld == map && !p.Downed && !p.IsPrisoner && p.HostileTo(Faction.OfPlayer))
                {
                    if (MiaRaidRewardTracker.IsPawnFleeing(p)) continue;
                    return true;
                }
            }
            return false;
        }
        public bool TryPaySilver(int amount, Map map)
        {
            int totalSilver = 0;
            List<Thing> silverThings = new List<Thing>();
            if (map != null && map.IsPlayerHome)
            {
                var things = map.listerThings.ThingsOfDef(ThingDefOf.Silver);
                foreach (var t in things)
                {
                    if (!t.IsForbidden(Faction.OfPlayer))
                    {
                        totalSilver += t.stackCount;
                        silverThings.Add(t);
                    }
                }
            }
            if (totalSilver < amount) return false;
            int remaining = amount;
            foreach (var t in silverThings)
            {
                if (remaining <= 0) break;
                int toTake = Mathf.Min(t.stackCount, remaining);
                t.SplitOff(toTake).Destroy();
                remaining -= toTake;
            }
            return true;
        }
        private void BuildZoomiesSchedule()
        {
            zoomiesSchedule.Clear();
            zoomiesNextScheduledIndex = 0;
            zoomiesQueuedRaids = 0;
            int minTotal = Mathf.Max(1, MiaSettings.zoomiesTotalRaidsMin);
            int maxTotal = Mathf.Max(minTotal, MiaSettings.zoomiesTotalRaidsMax);
            int minWaves = Mathf.Max(1, MiaSettings.zoomiesWavesPerAttackMin);
            int maxWaves = Mathf.Max(minWaves, MiaSettings.zoomiesWavesPerAttackMax);
            zoomiesPlannedTotalRaids = Rand.RangeInclusive(minTotal, maxTotal);
            zoomiesPlannedRemainingRaids = zoomiesPlannedTotalRaids;
            int remaining = zoomiesPlannedTotalRaids;
            List<int> batches = new List<int>();
            while (remaining > 0)
            {
                int waveCount = Rand.RangeInclusive(minWaves, maxWaves);
                waveCount = Mathf.Min(waveCount, remaining);
                batches.Add(waveCount);
                remaining -= waveCount;
            }
            int durationTicks = Mathf.Max(1, ZoomiesDurationTicks);
            foreach (int waves in batches)
            {
                int offset = Rand.RangeInclusive(0, durationTicks - 1);
                zoomiesSchedule.Add(new ZoomiesScheduledAttack
                {
                    offsetTicks = offset,
                    waveCount = waves
                });
            }
            zoomiesSchedule.Sort((a, b) => a.offsetTicks.CompareTo(b.offsetTicks));
            if (Prefs.DevMode)
            {
                string split = string.Join("+", zoomiesSchedule.Select(s => s.waveCount.ToString()));
                string hours = string.Join(", ", zoomiesSchedule.Select(s => (s.offsetTicks / 2500f).ToString("F1")));
                Messages.Message("Mia_Msg_ZoomiesPlanDebug".Translate(zoomiesPlannedTotalRaids.ToString(), split, hours), MessageTypeDefOf.NeutralEvent, false);
            }
        }
        private void TryTriggerScheduledZoomiesAttacks(Map map, int ticksNow)
        {
            if (map == null || zoomiesStartTick < 0 || zoomiesSchedule == null || zoomiesSchedule.Count == 0)
            {
                return;
            }
            int elapsed = ticksNow - zoomiesStartTick;
            while (zoomiesNextScheduledIndex < zoomiesSchedule.Count)
            {
                ZoomiesScheduledAttack scheduled = zoomiesSchedule[zoomiesNextScheduledIndex];
                if (elapsed < scheduled.offsetTicks)
                {
                    break;
                }
                if (!TryExecuteZoomiesAttackWaveBatch(map, scheduled.waveCount))
                {
                    scheduled.offsetTicks = elapsed + 250;
                    return;
                }
                zoomiesNextScheduledIndex++;
            }
        }
        private bool TryExecuteZoomiesAttackWaveBatch(Map map, int waveCount)
        {
            int clampedWaveCount = Mathf.Max(1, waveCount);
            if (MiaSettings.zoomiesRaidStrategy == ZoomiesRaidStrategy.Simultaneous)
            {
                int successCount = 0;
                for (int i = 0; i < clampedWaveCount; i++)
                {
                    if (ForceZoomiesEvent(map))
                    {
                        successCount++;
                    }
                }
                if (successCount <= 0)
                {
                    return false;
                }
                if (successCount < clampedWaveCount)
                {
                    int queued = clampedWaveCount - successCount;
                    zoomiesQueuedRaids += queued;
                }
                zoomiesPlannedRemainingRaids = Mathf.Max(0, zoomiesPlannedRemainingRaids - successCount);
                if (successCount > 1)
                {
                    Find.LetterStack.ReceiveLetter("Mia_Zoomies_RaidMultiWave_Label".Translate(), "Mia_Zoomies_RaidMultiWave_Desc".Translate(successCount), LetterDefOf.ThreatBig, MapCenterLookTargets(map));
                }
                return true;
            }
            if (!ForceZoomiesEvent(map))
            {
                return false;
            }
            zoomiesPlannedRemainingRaids = Mathf.Max(0, zoomiesPlannedRemainingRaids - 1);
            if (clampedWaveCount > 1)
            {
                int queued = clampedWaveCount - 1;
                zoomiesQueuedRaids += queued;
                Find.LetterStack.ReceiveLetter("Mia_Zoomies_RaidMultiWave_Label".Translate(), "Mia_Zoomies_RaidMultiWave_Desc".Translate(clampedWaveCount), LetterDefOf.ThreatBig, MapCenterLookTargets(map));
            }
            return true;
        }
        public MiaSetType PickWeightedSetType(MiaSetType? excludeType = null)
        {
            var allowedTypes = new Dictionary<MiaSetType, float>();
            allowedTypes.Add(MiaSetType.Standard, 100f);
            allowedTypes.Add(MiaSetType.Action, 20f);
            allowedTypes.Add(MiaSetType.Horror, 10f);
            allowedTypes.Add(MiaSetType.Romance, 20f);
            allowedTypes.Add(MiaSetType.SciFi, 15f);
            allowedTypes.Add(MiaSetType.Anime, 18f);
            allowedTypes.Add(MiaSetType.Comedy, 16f);
            if (excludeType.HasValue && allowedTypes.ContainsKey(excludeType.Value))
            {
                allowedTypes.Remove(excludeType.Value);
            }
            if (allowedTypes.Count == 0)
            {
                allowedTypes.Add(MiaSetType.Standard, 100f);
            }
            return allowedTypes.RandomElementByWeight(kvp => kvp.Value).Key;
        }
        public (int minDays, int maxDays) GetSetTypeConfig(MiaSetType type)
        {
            switch (type)
            {
                case MiaSetType.Standard: return (MiaSettings.standardSetDurationMin, MiaSettings.standardSetDurationMax);
                case MiaSetType.Action: return (MiaSettings.actionSetDurationMin, MiaSettings.actionSetDurationMax);
                case MiaSetType.Horror: return (MiaSettings.horrorSetDurationMin, MiaSettings.horrorSetDurationMax);
                case MiaSetType.Romance: return (MiaSettings.romanceSetDurationMin, MiaSettings.romanceSetDurationMax);
                case MiaSetType.SciFi: return (MiaSettings.sciFiSetDurationMin, MiaSettings.sciFiSetDurationMax);
                case MiaSetType.Anime: return (MiaSettings.animeSetDurationMin, MiaSettings.animeSetDurationMax);
                case MiaSetType.Comedy: return (MiaSettings.comedySetDurationMin, MiaSettings.comedySetDurationMax);
                default: return (10, 20);
            }
        }
        public string GetSetTypeLabel(MiaSetType type)
        {
            switch (type)
            {
                case MiaSetType.Standard: return "Mia_SetType_Standard".Translate();
                case MiaSetType.Action: return "Mia_SetType_Action".Translate();
                case MiaSetType.Horror: return "Mia_SetType_Horror".Translate();
                case MiaSetType.Romance: return "Mia_SetType_Romance".Translate();
                case MiaSetType.SciFi: return "Mia_SetType_SciFi".Translate();
                case MiaSetType.Anime: return "Mia_SetType_Anime".Translate();
                case MiaSetType.Comedy: return "Mia_SetType_Comedy".Translate();
                default: return type.ToString();
            }
        }
        public string GetSetTypeDescription(MiaSetType type)
        {
            switch (type)
            {
                case MiaSetType.Standard: return "Mia_SetType_StandardDesc".Translate();
                case MiaSetType.Action: return "Mia_SetType_ActionDesc".Translate();
                case MiaSetType.Horror: return "Mia_SetType_HorrorDesc".Translate();
                case MiaSetType.Romance: return "Mia_SetType_RomanceDesc".Translate();
                case MiaSetType.SciFi: return "Mia_SetType_SciFiDesc".Translate();
                case MiaSetType.Anime: return "Mia_SetType_AnimeDesc".Translate();
                case MiaSetType.Comedy: return "Mia_SetType_ComedyDesc".Translate();
                default: return "";
            }
        }
        public void TryForceAnomalyEvent(Map map, MapComponent_MiaSetType mapComp)
        {
            if (!ModsConfig.AnomalyActive) return;
            if (!MiaSettings.enableHorrorAnomaly) return;
            if (map == null) return;
            int monolithLevel = 0;
            if (Find.Storyteller.def.defName == "Mia") 
            {
                Quest monolithQuest = Find.QuestManager.QuestsListForReading.FirstOrDefault(q => q.root.defName == "Anomaly_Monolith");
                if (monolithQuest != null)
                {
                    if (monolithQuest.State == QuestState.Ongoing)
                    {
                        Thing monolith = map.listerThings.AllThings.FirstOrDefault(t => t.def.defName == "VoidMonolith");
                        if (monolith != null)
                        {
                            if (DefDatabase<ResearchProjectDef>.GetNamed("Anomaly_AdvancedEntityContainment", false)?.IsFinished ?? false)
                            {
                                monolithLevel = 2;
                            }
                            else
                            {
                                monolithLevel = 1;
                            }
                        }
                    }
                }
            }
            var anomalyIncidents = DefDatabase<IncidentDef>.AllDefsListForReading
                .Where(d => d.modContentPack != null && 
                            (d.modContentPack.IsOfficialMod && d.modContentPack.PackageIdPlayerFacing.ToLower().Contains("anomaly")) &&
                            (d.category == IncidentCategoryDefOf.ThreatBig || d.category == IncidentCategoryDefOf.ThreatSmall) &&
                            d.TargetAllowed(map))
                .ToList();
            if (anomalyIncidents.NullOrEmpty())
            {
                return; 
            }
            if (monolithLevel <= 1)
            {
                anomalyIncidents.RemoveAll(d => d != null && (
                    (d.letterLabel != null && d.letterLabel.Contains("Advanced")) || 
                    d.defName.Contains("Advanced") || 
                    d.tale != null
                ));
            }
            anomalyIncidents.Shuffle();
            foreach (var def in anomalyIncidents)
            {
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                parms.forced = true;
                parms.points *= 0.8f; 
                if (def.Worker.CanFireNow(parms))
                {
                    if (def.Worker.TryExecute(parms))
                    {
                        if (mapComp != null)
                        {
                            mapComp.anomalyFiredInCurrentHorrorSet = true;
                        }
                        return; 
                    }
                }
            }
        }
        private bool ForceZoomiesEvent(Map map)
        {
            if (map == null) return false;
            float multiplier = 1.5f;
            var mapComp = map.GetComponent<MapComponent_MiaSetType>();
            if (mapComp != null && mapComp.currentSetType == MiaSetType.Action)
            {
                multiplier = 2.5f;
            }
            if (mapComp != null && mapComp.currentSetType == MiaSetType.SciFi)
            {
                multiplier = 1.0f;
            }
            return ForceHumanRaid(map, multiplier, null, allowHiddenFactions: true);
        }
        private bool ForceFuryRaid(Map map)
        {
            if (map == null) return false;
            return ForceHumanRaid(map, 2.25f, allowHiddenFactions: true);
        }
        private bool ForceCrazyRaid(Map map)
        {
            if (map == null) return false;
            return ForceHumanRaid(map, 2.25f, allowHiddenFactions: true);
        }
        private bool ForceHumanRaid(Map map, float pointsMultiplier, Faction forcedFaction = null, bool allowHiddenFactions = false)
        {
            if (map == null) return false;
            var mapComp = map.GetComponent<MapComponent_MiaSetType>();
            if (mapComp != null && mapComp.currentSetType == MiaSetType.SciFi)
            {
                return ForceMechRaid(map, pointsMultiplier);
            }
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
            parms.points *= pointsMultiplier;
            parms.forced = true;
            if (mapComp != null && mapComp.currentSetType == MiaSetType.Action)
            {
                parms.points *= 1.5f;
            }
            if (forcedFaction != null)
            {
                parms.faction = forcedFaction;
            }
            else if (Find.FactionManager != null)
            {
                var factions = Find.FactionManager.AllFactionsListForReading
                    .Where(f => f != null && !f.IsPlayer && f.def != null && (allowHiddenFactions || !f.Hidden) && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer))
                    .ToList();
                if (factions.Count > 0)
                {
                    parms.faction = factions.RandomElement();
                }
            }
            if (parms.faction == null)
            {
                return ForceMechRaid(map, pointsMultiplier);
            }
            IncidentDef def = IncidentDefOf.RaidEnemy;
            bool result = def.Worker.TryExecute(parms);
            if (result)
            {
                UpdateLastMajorEvent();
            }
            return result;
        }
        private bool ForceMechRaid(Map map, float pointsMultiplier)
        {
            if (map == null) return false;
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
            parms.points *= pointsMultiplier;
            parms.faction = Faction.OfMechanoids;
            parms.forced = true;
            if (parms.faction == null) return false;
            IncidentDef def = IncidentDefOf.RaidEnemy;
            bool result = def.Worker.TryExecute(parms);
            if (result)
            {
                UpdateLastMajorEvent();
            }
            return result;
        }
        public void TryApplyKidnapPunish(Lord lord)
        {
            if (lord == null || lord.faction == null) return;
            if (pendingKidnapPunishFaction == null) return;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (pendingKidnapPunishExpiresTick > 0 && ticksNow > pendingKidnapPunishExpiresTick)
            {
                pendingKidnapPunishFaction = null;
                return;
            }
            if (lord.faction != pendingKidnapPunishFaction) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_KidnapPunish");
            if (def == null) return;
            if (lord.ownedPawns != null)
            {
                foreach (var p in lord.ownedPawns)
                {
                    if (p?.health == null) continue;
                    var existing = p.health.hediffSet.GetFirstHediffOfDef(def);
                    if (existing != null) p.health.RemoveHediff(existing);
                    p.health.AddHediff(def);
                }
            }
            pendingKidnapPunishFaction = null;
            Find.LetterStack.ReceiveLetter("Mia_Kidnap_Punish_Label".Translate(), "Mia_Kidnap_Punish_Desc".Translate(lord.faction.Name), LetterDefOf.PositiveEvent, AnyPlayerHomeMapLookTargets());
        }
        public void RegisterRaidFaction(Faction faction)
        {
            if (faction == null) return;
            if (!faction.HostileTo(Faction.OfPlayer)) return;
            lastRaidFaction = faction;
            lastRaidFactionTick = Find.TickManager?.TicksGame ?? 0;
        }
        public bool IsBeingKidnapped(Pawn p)
        {
            return pawnsBeingKidnapped.Contains(p);
        }
        public void Notify_KidnapAttempt(Pawn victim, Pawn carrier)
        {
            if (pawnsBeingKidnapped.Contains(victim)) return;
            pawnsBeingKidnapped.Add(victim);
            string carrierName = carrier?.LabelShort ?? "Enemy";
            Find.LetterStack.ReceiveLetter(
                "Mia_KidnapAttempt_Label".Translate(),
                "Mia_KidnapAttempt_Desc".Translate(victim.LabelShort, carrierName),
                LetterDefOf.ThreatBig,
                carrier
            );
        }
        public void Notify_RescueSuccess(Pawn victim)
        {
            if (pawnsBeingKidnapped.Contains(victim))
            {
                pawnsBeingKidnapped.Remove(victim);
                AddInterest(5f, "Mia_History_RescueSuccess".Translate());
                Find.LetterStack.ReceiveLetter(
                    "Mia_RescueSuccess_Label".Translate(),
                    "Mia_RescueSuccess_Desc".Translate(victim.LabelShort),
                    LetterDefOf.PositiveEvent,
                    victim
                );
            }
        }
        public void Notify_KidnapEnded(Pawn victim)
        {
            if (pawnsBeingKidnapped.Contains(victim))
            {
                pawnsBeingKidnapped.Remove(victim);
            }
        }
        public void Notify_Kidnapped(Pawn victim, Pawn kidnapper)
        {
            Faction faction = kidnapper?.Faction ?? kidnapper?.guest?.HostFaction;
            MarkKidnapped(victim, null, faction);
        }
        private void CheckKidnappings()
        {
            CheckKidnapReturns();
            pawnsBeingKidnapped.RemoveWhere(p => 
                p == null || 
                p.Dead || 
                (p.Spawned && p.ParentHolder == null) || 
                (p.ParentHolder is Pawn carrier && !carrier.HostileTo(Faction.OfPlayer))
            );
        }
        private void CheckKidnapReturns()
        {
            if (kidnappedPawns == null || kidnappedPawns.Count == 0) return;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            for (int i = kidnappedPawns.Count - 1; i >= 0; i--)
            {
                var info = kidnappedPawns[i];
                if (info == null || info.pawn == null)
                {
                    kidnappedPawns.RemoveAt(i);
                    continue;
                }
                if (info.pawn.Dead)
                {
                    HandleKidnapDeath(info);
                    kidnappedPawns.RemoveAt(i);
                    continue;
                }
                if (info.pawn.Destroyed)
                {
                    HandleKidnapLost(info);
                    kidnappedPawns.RemoveAt(i);
                    continue;
                }
                if (IsPawnReturned(info.pawn))
                {
                    HandleKidnapReturn(info);
                    kidnappedPawns.RemoveAt(i);
                    continue;
                }
                int returnCheckTicks = Mathf.Max(250, Mathf.RoundToInt(MiaSettings.kidnapReturnCheckDays * 60000f));
                if (ticksNow - info.lastReturnCheckTick < returnCheckTicks) continue;
                info.lastReturnCheckTick = ticksNow;
                TryTriggerKidnapReturn(info);
            }
        }
        private bool IsPlayerPawn(Pawn pawn)
        {
            if (pawn == null) return false;
            return pawn.IsColonist || pawn.IsSlaveOfColony;
        }
        private static Func<Pawn, bool> pawnIsKidnappedGetter;
        private static bool IsKidnappedByRimWorld(Pawn pawn)
        {
            if (pawn == null) return false;
            pawnIsKidnappedGetter ??= BuildPawnIsKidnappedGetter();
            return pawnIsKidnappedGetter(pawn);
        }
        private static Func<Pawn, bool> BuildPawnIsKidnappedGetter()
        {
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                PropertyInfo pawnIsKidnappedProp = typeof(Pawn).GetProperty("IsKidnapped", flags);
                if (pawnIsKidnappedProp != null && pawnIsKidnappedProp.PropertyType == typeof(bool) && pawnIsKidnappedProp.GetGetMethod(true) != null)
                {
                    return pawn => (bool)pawnIsKidnappedProp.GetValue(pawn, null);
                }
                MethodInfo pawnIsKidnappedMethod = typeof(Pawn).GetMethod("IsKidnapped", flags, null, Type.EmptyTypes, null);
                if (pawnIsKidnappedMethod != null && pawnIsKidnappedMethod.ReturnType == typeof(bool))
                {
                    return pawn => (bool)pawnIsKidnappedMethod.Invoke(pawn, null);
                }
                PropertyInfo pawnGuestProp = typeof(Pawn).GetProperty("guest", flags);
                if (pawnGuestProp != null)
                {
                    Type guestType = pawnGuestProp.PropertyType;
                    PropertyInfo guestIsKidnappedProp = guestType.GetProperty("IsKidnapped", flags);
                    if (guestIsKidnappedProp != null && guestIsKidnappedProp.PropertyType == typeof(bool) && guestIsKidnappedProp.GetGetMethod(true) != null)
                    {
                        return pawn =>
                        {
                            object guest = pawnGuestProp.GetValue(pawn, null);
                            if (guest == null) return false;
                            return (bool)guestIsKidnappedProp.GetValue(guest, null);
                        };
                    }
                    MethodInfo guestIsKidnappedMethod = guestType.GetMethod("IsKidnapped", flags, null, Type.EmptyTypes, null);
                    if (guestIsKidnappedMethod != null && guestIsKidnappedMethod.ReturnType == typeof(bool))
                    {
                        return pawn =>
                        {
                            object guest = pawnGuestProp.GetValue(pawn, null);
                            if (guest == null) return false;
                            return (bool)guestIsKidnappedMethod.Invoke(guest, null);
                        };
                    }
                }
                Assembly asm = typeof(Pawn).Assembly;
                foreach (Type t in asm.GetTypes())
                {
                    MethodInfo m = t.GetMethod("IsKidnapped", staticFlags, null, new[] { typeof(Pawn) }, null);
                    if (m == null || m.ReturnType != typeof(bool)) continue;
                    if (m.IsGenericMethodDefinition) continue;
                    try
                    {
                        return (Func<Pawn, bool>)Delegate.CreateDelegate(typeof(Func<Pawn, bool>), m);
                    }
                    catch
                    {
                        return pawn => (bool)m.Invoke(null, new object[] { pawn });
                    }
                }
            }
            catch
            {
            }
            return _ => false;
        }
        private bool IsLikelyKidnapped(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.Dead) return false;
            if (pawn.SpawnedOrAnyParentSpawned) return false;
            if (pawn.MapHeld != null) return false;
            if (IsPawnInCaravan(pawn)) return false;
            if (pawn.IsPrisonerOfColony) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return false;
            if (IsKidnappedByRimWorld(pawn)) return true;
            if (pawn.Faction != null && pawn.Faction.HostileTo(Faction.OfPlayer)) return true;
            if (pawn.guest != null && pawn.guest.HostFaction != null && pawn.guest.HostFaction.HostileTo(Faction.OfPlayer)) return true;
            return false;
        }
        private Faction GuessKidnapperFaction(Pawn pawn)
        {
            if (pawn == null) return null;
            if (pawn.Faction != null && pawn.Faction != Faction.OfPlayer) return pawn.Faction;
            if (pawn.guest != null && pawn.guest.HostFaction != null) return pawn.guest.HostFaction;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (lastRaidFaction != null && ticksNow - lastRaidFactionTick <= 60000)
            {
                return lastRaidFaction;
            }
            Faction best = null;
            int bestCount = 0;
            if (Find.Maps != null)
            {
                for (int i = 0; i < Find.Maps.Count; i++)
                {
                    Map map = Find.Maps[i];
                    if (map?.mapPawns?.AllPawnsSpawned == null) continue;
                    var pawns = map.mapPawns.AllPawnsSpawned;
                    for (int j = 0; j < pawns.Count; j++)
                    {
                        Pawn p = pawns[j];
                        if (p?.Faction == null) continue;
                        if (!p.Faction.HostileTo(Faction.OfPlayer)) continue;
                        int count = pawns.Count(x => x?.Faction == p.Faction);
                        if (count > bestCount)
                        {
                            bestCount = count;
                            best = p.Faction;
                        }
                    }
                }
            }
            return best;
        }
        private void MarkKidnapped(Pawn pawn, bool? favoredOverride, Faction kidnapperOverride)
        {
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            Faction kidnapper = kidnapperOverride ?? GuessKidnapperFaction(pawn);
            bool wasFavored = favoredOverride ?? (favoredPawn != null && pawn == favoredPawn);
            var info = new KidnapInfo
            {
                pawn = pawn,
                kidnappedTick = ticksNow,
                kidnapperFaction = kidnapper,
                wasFavored = wasFavored,
                lastReturnCheckTick = ticksNow
            };
            kidnappedPawns.Add(info);
            string factionName = kidnapper != null ? kidnapper.Name : "Mia_Kidnap_UnknownFaction".Translate();
            if (wasFavored)
            {
                AddInterest(MiaSettings.kidnapFavoredInterestGain, "Mia_KidnapDrama".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Favored_Label".Translate(), "Mia_Kidnap_Favored_Desc".Translate(pawn.LabelShort, factionName), LetterDefOf.NegativeEvent, pawn);
                if (kidnapper != null)
                {
                    pendingKidnapPunishFaction = kidnapper;
                    pendingKidnapPunishExpiresTick = ticksNow + Mathf.RoundToInt(MiaSettings.kidnapPunishWindowDays * 60000f);
                }
            }
            else
            {
                AddInterest(MiaSettings.kidnapInterestGain, "Mia_KidnapDrama".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Notice_Label".Translate(), "Mia_Kidnap_Notice_Desc".Translate(pawn.LabelShort, factionName), LetterDefOf.NegativeEvent, pawn);
            }
        }
        public void DebugKidnapPawn(Pawn pawn, bool treatAsFavored)
        {
            if (pawn == null) return;
            if (kidnappedPawns.Any(k => k.pawn == pawn)) return;
            if (pawn.Spawned) pawn.DeSpawn();
            MarkKidnapped(pawn, treatAsFavored, GuessKidnapperFaction(pawn));
        }
        public void DebugReturnPawn(Pawn pawn, KidnapReturnType type)
        {
            if (pawn == null) return;
            KidnapInfo info = kidnappedPawns.FirstOrDefault(k => k.pawn == pawn);
            if (info == null)
            {
                bool treatAsFavored = type == KidnapReturnType.Miracle;
                info = CreateKidnapInfo(pawn, treatAsFavored);
                kidnappedPawns.Add(info);
            }
            if (TryReturnPawn(info, type))
            {
                kidnappedPawns.Remove(info);
            }
        }
        public void DebugKidnapDeath(Pawn pawn)
        {
            if (pawn == null) return;
            KidnapInfo info = kidnappedPawns.FirstOrDefault(k => k.pawn == pawn) ?? CreateKidnapInfo(pawn, false);
            HandleKidnapDeath(info);
            kidnappedPawns.Remove(info);
        }
        public void DebugKidnapLost(Pawn pawn)
        {
            if (pawn == null) return;
            KidnapInfo info = kidnappedPawns.FirstOrDefault(k => k.pawn == pawn) ?? CreateKidnapInfo(pawn, false);
            HandleKidnapLost(info);
            kidnappedPawns.Remove(info);
        }
        public bool HasKidnapInfo(Pawn pawn)
        {
            if (pawn == null || kidnappedPawns == null) return false;
            return kidnappedPawns.Any(k => k != null && k.pawn == pawn);
        }
        public bool ResolveKidnapTransaction(Pawn pawn, bool payRansom, int ransomFee)
        {
            if (pawn == null) return false;
            KidnapInfo info = kidnappedPawns.FirstOrDefault(k => k.pawn == pawn);
            if (info == null) return false;
            if (!TryGetAnyPlayerHomeMap(out Map map))
            {
                return false;
            }
            if (payRansom)
            {
                int fee = ransomFee > 0 ? ransomFee : CalculateKidnapRansomFee(pawn);
                if (!TradeUtility.ColonyHasEnoughSilver(map, fee))
                {
                    Messages.Message("NeedSilverLaunchable".Translate(fee.ToString()), MessageTypeDefOf.RejectInput, false);
                    return false;
                }
                if (!TryReturnPawn(info, KidnapReturnType.TransactionRansom))
                {
                    return false;
                }
                TradeUtility.LaunchSilver(map, fee);
                AddInterest(MiaSettings.kidnapReturnDealInterestGain, "Mia_KidnapReturn".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Transaction_Paid_Label".Translate(), "Mia_Kidnap_Transaction_Paid_Desc".Translate(pawn.LabelShort, fee.ToString()), LetterDefOf.PositiveEvent, pawn);
                kidnappedPawns.Remove(info);
                return true;
            }
            if (Rand.Chance(0.8f))
            {
                if (!TryReturnPawn(info, KidnapReturnType.TransactionFlesh))
                {
                    return false;
                }
                AddInterest(MiaSettings.kidnapReturnEscapeInterestGain, "Mia_KidnapReturn".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Transaction_Flesh_Label".Translate(), "Mia_Kidnap_Transaction_Flesh_Desc".Translate(pawn.LabelShort), LetterDefOf.NegativeEvent, pawn);
            }
            else
            {
                HandleKidnapDeath(info);
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Transaction_Death_Label".Translate(), "Mia_Kidnap_Transaction_Death_Desc".Translate(pawn.LabelShort), LetterDefOf.NegativeEvent, pawn);
            }
            kidnappedPawns.Remove(info);
            return true;
        }
        private KidnapInfo CreateKidnapInfo(Pawn pawn, bool treatAsFavored)
        {
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            Faction kidnapper = GuessKidnapperFaction(pawn);
            return new KidnapInfo
            {
                pawn = pawn,
                kidnappedTick = ticksNow,
                kidnapperFaction = kidnapper,
                wasFavored = treatAsFavored || (favoredPawn != null && pawn == favoredPawn),
                lastReturnCheckTick = ticksNow
            };
        }
        private void HandleKidnapDeath(KidnapInfo info)
        {
            if (info == null || info.pawn == null) return;
            if (info.wasFavored)
            {
                StartFuryMode();
                AddInterest(MiaSettings.kidnapFavoredDeathInterestGain, "Mia_KidnapDeath".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Favored_Dead_Label".Translate(), "Mia_Kidnap_Favored_Dead_Desc".Translate(info.pawn.LabelShort), LetterDefOf.NegativeEvent, info.pawn);
            }
            else
            {
                AddInterest(MiaSettings.kidnapDeathInterestGain, "Mia_KidnapDeath".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Dead_Label".Translate(), "Mia_Kidnap_Dead_Desc".Translate(info.pawn.LabelShort), LetterDefOf.NegativeEvent, info.pawn);
            }
        }
        private void HandleKidnapLost(KidnapInfo info)
        {
            if (info == null || info.pawn == null) return;
            if (info.wasFavored)
            {
                AddInterest(MiaSettings.kidnapFavoredLostInterestGain, "Mia_KidnapLost".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Favored_Lost_Label".Translate(), "Mia_Kidnap_Favored_Lost_Desc".Translate(info.pawn.LabelShort), LetterDefOf.NegativeEvent, info.pawn);
            }
            else
            {
                AddInterest(MiaSettings.kidnapLostInterestGain, "Mia_KidnapLost".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Lost_Label".Translate(), "Mia_Kidnap_Lost_Desc".Translate(info.pawn.LabelShort), LetterDefOf.NegativeEvent, info.pawn);
            }
        }
        private bool IsPawnReturned(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.Faction != Faction.OfPlayer) return false;
            if (pawn.Spawned) return true;
            if (IsPawnInCaravan(pawn)) return true;
            IThingHolder holder = pawn.ParentHolder;
            while (holder != null)
            {
                if (holder is WorldObject worldObj && worldObj.Faction == Faction.OfPlayer)
                {
                    return true;
                }
                holder = holder.ParentHolder;
            }
            return false;
        }
        private bool IsPawnInCaravan(Pawn pawn)
        {
            if (pawn == null) return false;
            if (Find.WorldObjects?.Caravans == null) return false;
            var caravans = Find.WorldObjects.Caravans;
            for (int i = 0; i < caravans.Count; i++)
            {
                Caravan caravan = caravans[i];
                if (caravan?.PawnsListForReading == null) continue;
                if (caravan.PawnsListForReading.Contains(pawn)) return true;
            }
            return false;
        }
        private void HandleKidnapReturn(KidnapInfo info)
        {
            if (info == null || info.pawn == null) return;
            AddInterest(MiaSettings.kidnapReturnInterestGain, "Mia_KidnapReturn".Translate());
            Find.LetterStack.ReceiveLetter("Mia_Kidnap_Return_Label".Translate(), "Mia_Kidnap_Return_Desc".Translate(info.pawn.LabelShort), LetterDefOf.PositiveEvent, info.pawn);
        }
        private void TryTriggerKidnapReturn(KidnapInfo info)
        {
            if (info == null || info.pawn == null) return;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            float days = (ticksNow - info.kidnappedTick) / 60000f;
            float interestFactor = Mathf.Clamp01(interestLevel / 100f);
            if (info.wasFavored)
            {
                if (days < 1f) return;
                bool forceMiracle = days >= 2.8f;
                float miracleChance = Mathf.Clamp01(0.45f + (days - 1f) * 0.3f + interestFactor * 0.2f);
                if (!forceMiracle && !Rand.Chance(miracleChance)) return;
                if (TryReturnPawn(info, KidnapReturnType.Miracle))
                {
                    kidnappedPawns.Remove(info);
                }
                return;
            }
            if (days < 3f) return;
            if (days < 7f)
            {
                bool forceGuidedEscape = days >= 6.8f;
                float escapeChance = Mathf.Clamp01(0.25f + (days - 3f) * 0.2f + interestFactor * 0.15f);
                if (!forceGuidedEscape && !Rand.Chance(escapeChance)) return;
                if (TryReturnPawn(info, KidnapReturnType.GuidedEscape))
                {
                    kidnappedPawns.Remove(info);
                }
                return;
            }
            if (info.transactionOffered) return;
            if (TriggerKidnapTransactionDemand(info))
            {
                info.transactionOffered = true;
            }
        }
        private bool TriggerKidnapTransactionDemand(KidnapInfo info)
        {
            if (info == null || info.pawn == null) return false;
            if (!TryGetAnyPlayerHomeMap(out Map map)) return false;
            int fee = CalculateKidnapRansomFee(info.pawn);
            string kidnapperName = info.kidnapperFaction != null ? info.kidnapperFaction.Name : "Mia_Kidnap_UnknownFaction".Translate();
            ChoiceLetter_MiaKidnapRansom letter = new ChoiceLetter_MiaKidnapRansom
            {
                ID = MiaLetterIdUtility.GetNextRuntimeLetterId(),
                def = LetterDefOf.ThreatSmall,
                Label = "Mia_Kidnap_Transaction_Label".Translate(),
                title = "Mia_Kidnap_Transaction_Label".Translate(),
                Text = "Mia_Kidnap_Transaction_Desc".Translate(info.pawn.LabelShort, fee.ToString(), kidnapperName),
                lookTargets = info.pawn != null && info.pawn.Spawned && info.pawn.MapHeld != null
                    ? new LookTargets(info.pawn)
                    : LookTargets.Invalid,
                relatedFaction = info.kidnapperFaction != null && !info.kidnapperFaction.IsPlayer ? info.kidnapperFaction : null,
                map = map,
                kidnapped = info.pawn,
                fee = fee
            };
            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }
        private int CalculateKidnapRansomFee(Pawn pawn)
        {
            float marketValue = pawn?.MarketValue ?? 0f;
            marketValue = Mathf.Max(400f, marketValue);
            return Mathf.RoundToInt(marketValue * 0.5f);
        }
        private bool TryReturnPawn(KidnapInfo info, KidnapReturnType type)
        {
            if (info == null || info.pawn == null) return false;
            if (!TryGetAnyPlayerHomeMap(out Map map)) return false;
            Pawn pawn = info.pawn;
            if (pawn.Faction != Faction.OfPlayer)
            {
                pawn.SetFaction(Faction.OfPlayer);
            }
            if (type == KidnapReturnType.Miracle)
            {
                HealMiracleInjuries(pawn);
                ApplyHediffByDefName(pawn, "Mia_TouchedByVoid");
                Thing stolenItem = TryCreateMiracleStolenItem();
                IntVec3 cell = DropSafetyUtility.GetSafeDropCenter(map);
                List<Thing> drops = new List<Thing> { pawn };
                string stolenText = string.Empty;
                if (stolenItem != null)
                {
                    drops.Add(stolenItem);
                    stolenText = "\n\n" + "Mia_Kidnap_Return_StolenItem".Translate(stolenItem.LabelCap);
                }
                DropPodUtility.DropThingsNear(cell, map, drops, 1, false, false);
                AddInterest(MiaSettings.kidnapReturnMiracleInterestGain, "Mia_KidnapReturn".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Return_Miracle_Label".Translate(), "Mia_Kidnap_Return_Miracle_Desc".Translate(pawn.LabelShort, stolenText), LetterDefOf.PositiveEvent, pawn);
                return true;
            }
            if (!TrySpawnReturnPawnAtEdge(pawn, map))
            {
                return false;
            }
            if (type == KidnapReturnType.GuidedEscape)
            {
                ApplyGuidedEscapeState(pawn);
                ApplyHediffByDefName(pawn, "Mia_MysticGuidance");
                AddInterest(MiaSettings.kidnapReturnEscapeInterestGain, "Mia_KidnapReturn".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Kidnap_Return_Escape_Label".Translate(), "Mia_Kidnap_Return_Escape_Desc".Translate(pawn.LabelShort), LetterDefOf.PositiveEvent, pawn);
                return true;
            }
            if (type == KidnapReturnType.TransactionRansom)
            {
                ApplyThoughtByDefName(pawn, "Mia_RansomBurden");
                return true;
            }
            if (type == KidnapReturnType.TransactionFlesh)
            {
                ApplyFleshPenaltyState(pawn);
                return true;
            }
            return false;
        }
        private static void HealMiracleInjuries(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs.ToList();
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                if (hediffs[i] is Hediff_Injury injury)
                {
                    injury.Heal(9999f);
                }
            }
            Hediff bloodLoss = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
            if (bloodLoss != null)
            {
                pawn.health.RemoveHediff(bloodLoss);
            }
        }
        private static Thing TryCreateMiracleStolenItem()
        {
            if (!Rand.Chance(0.45f)) return null;
            ThingSetMakerParams parms = default(ThingSetMakerParams);
            parms.totalMarketValueRange = new FloatRange(120f, 380f);
            List<Thing> things = ThingSetMakerDefOf.Reward_ItemsStandard.root.Generate(parms);
            things.RemoveAll(t => t == null || !MiaRewardWorker.IsItemAllowed(t.def));
            return things.Count > 0 ? things.RandomElement() : null;
        }
        private static bool TrySpawnReturnPawnAtEdge(Pawn pawn, Map map)
        {
            if (pawn == null || map == null) return false;
            if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && map.reachability.CanReachColony(c), map, 0f, out IntVec3 edgeCell) &&
                !CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map), map, 0f, out edgeCell))
            {
                edgeCell = CellFinder.RandomEdgeCell(map);
            }
            GenSpawn.Spawn(pawn, edgeCell, map);
            return true;
        }
        private static void ApplyGuidedEscapeState(Pawn pawn)
        {
            if (pawn == null) return;
            Need_Rest rest = pawn.needs?.rest;
            if (rest != null) rest.CurLevelPercentage = 0.1f;
            Need_Food food = pawn.needs?.food;
            if (food != null) food.CurLevelPercentage = 0.1f;
            int woundCount = Rand.RangeInclusive(1, 3);
            for (int i = 0; i < woundCount; i++)
            {
                BodyPartRecord part = pawn.health?.hediffSet?.GetNotMissingParts()?.Where(p => p.depth == BodyPartDepth.Outside).RandomElementWithFallback();
                if (part == null) continue;
                Hediff_Injury injury = (Hediff_Injury)HediffMaker.MakeHediff(HediffDefOf.Cut, pawn, part);
                injury.Severity = Rand.Range(2f, 6f);
                pawn.health.AddHediff(injury, part);
            }
        }
        private static void ApplyFleshPenaltyState(Pawn pawn)
        {
            if (pawn == null) return;
            RemoveRandomOrgans(pawn, Rand.RangeInclusive(1, 2));
            int woundCount = Rand.RangeInclusive(1, 3);
            for (int i = 0; i < woundCount; i++)
            {
                BodyPartRecord part = pawn.health?.hediffSet?.GetNotMissingParts()?.Where(p => p.depth == BodyPartDepth.Outside).RandomElementWithFallback();
                if (part == null) continue;
                Hediff_Injury injury = (Hediff_Injury)HediffMaker.MakeHediff(HediffDefOf.Cut, pawn, part);
                injury.Severity = Rand.Range(4f, 9f);
                pawn.health.AddHediff(injury, part);
            }
            if (Rand.Chance(0.45f))
            {
                BodyPartRecord infectionPart = pawn.health?.hediffSet?.GetNotMissingParts()?.Where(p => p.depth == BodyPartDepth.Outside).RandomElementWithFallback();
                if (infectionPart != null)
                {
                    pawn.health.AddHediff(HediffDefOf.WoundInfection, infectionPart);
                }
            }
            ApplyThoughtByDefName(pawn, "Mia_SoldBody");
            ApplyHediffByDefName(pawn, "Mia_SoldBodyTrauma");
        }
        private static void RemoveRandomOrgans(Pawn pawn, int count)
        {
            if (pawn?.health?.hediffSet == null || count <= 0) return;
            string[] candidateDefs = { "Kidney", "Lung", "Eye", "Liver" };
            List<BodyPartRecord> candidates = pawn.health.hediffSet.GetNotMissingParts()
                .Where(p => candidateDefs.Contains(p.def.defName))
                .GroupBy(p => p.def.defName)
                .Select(g => g.RandomElement())
                .ToList();
            int removeCount = Mathf.Min(count, candidates.Count);
            for (int i = 0; i < removeCount; i++)
            {
                BodyPartRecord part = candidates[i];
                if (part == null || pawn.health.hediffSet.PartIsMissing(part)) continue;
                pawn.health.AddHediff(HediffDefOf.MissingBodyPart, part);
            }
        }
        private static void ApplyHediffByDefName(Pawn pawn, string defName)
        {
            if (pawn?.health == null || defName.NullOrEmpty()) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (existing != null) pawn.health.RemoveHediff(existing);
            pawn.health.AddHediff(def);
        }
        private static void ApplyThoughtByDefName(Pawn pawn, string defName)
        {
            if (pawn?.needs?.mood?.thoughts?.memories == null || defName.NullOrEmpty()) return;
            ThoughtDef def = DefDatabase<ThoughtDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            pawn.needs.mood.thoughts.memories.TryGainMemory(def);
        }
        public enum KidnapReturnType
        {
            Miracle,
            GuidedEscape,
            TransactionRansom,
            TransactionFlesh
        }
        private class KidnapInfo : IExposable
        {
            public Pawn pawn;
            public int kidnappedTick;
            public Faction kidnapperFaction;
            public bool wasFavored;
            public int lastReturnCheckTick;
            public bool transactionOffered;
            public void ExposeData()
            {
                Scribe_References.Look(ref pawn, "pawn");
                Scribe_References.Look(ref kidnapperFaction, "kidnapperFaction");
                Scribe_Values.Look(ref kidnappedTick, "kidnappedTick", 0);
                Scribe_Values.Look(ref wasFavored, "wasFavored", false);
                Scribe_Values.Look(ref lastReturnCheckTick, "lastReturnCheckTick", 0);
                Scribe_Values.Look(ref transactionOffered, "transactionOffered", false);
            }
        }
        private void DecayInterest(float amount)
        {
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (isPreparationMode) return;
            if (isFuryMode || isCrazyMode || CurrentStage == InterestStage.Zoomies) return;
            if (currentStatus == MiaStatusType.Slacking) return;
            if (currentStatus == MiaStatusType.Tipsy)
            {
                AddInterest(amount, "Mia_Status_Tipsy".Translate());
                return;
            }
            if (currentStatus == MiaStatusType.Excited)
            {
                amount *= 2.0f;
            }
            if (currentStatus == MiaStatusType.Bored)
            {
                amount *= 1.5f;
            }
            if (currentStatus == MiaStatusType.Sleepy)
            {
                amount *= 0.5f;
            }
            float threatScale = Mathf.Min(Find.Storyteller.difficulty.threatScale, HighDifficultyThreatScaleCap);
            float adjustedAmount = amount;
            if (Find.CurrentMap != null)
            {
                var mapComp = Find.CurrentMap.GetComponent<MapComponent_MiaSetType>();
                if (mapComp != null)
                {
                    if (mapComp.currentSetType == MiaSetType.Action)
                    {
                        adjustedAmount *= 0.8f;
                    }
                    else if (mapComp.currentSetType == MiaSetType.Romance)
                    {
                        adjustedAmount *= 0.6f;
                    }
                    else if (mapComp.currentSetType == MiaSetType.Anime)
                    {
                        adjustedAmount *= 0.5f;
                    }
                    else if (mapComp.currentSetType == MiaSetType.Comedy)
                    {
                        adjustedAmount *= 1.15f;
                    }
                }
            }
            if (threatScale > 1.0f)
            {
                float reductionFactor = (threatScale - 1.0f) * 0.85f;
                adjustedAmount -= adjustedAmount * reductionFactor;
            }
            if (adjustedAmount > 0f)
            {
                interestLevel = Mathf.Clamp(interestLevel - adjustedAmount, 0f, 100f);
            }
            else
            {
                AddInterest(-adjustedAmount, "Mia_Interest_HighDifficulty".Translate());
            }
        }
        public void AddInterest(float amount, string source = "")
        {
            if (Find.Storyteller?.def?.defName != "Mia") return;
            if (isPreparationMode) return;
            if (isFuryMode || isCrazyMode) return;
            if (ShouldBlockInterestGainDuringPostZoomiesRest(amount, source)) return;
            bool isTipsyConversion = source == "Mia_Status_Tipsy".Translate();
            if (!isTipsyConversion)
            {
                if (currentStatus == MiaStatusType.Slacking) return;
                if (currentStatus == MiaStatusType.Tipsy)
                {
                    interestLevel = Mathf.Clamp(interestLevel - amount, 0f, 100f);
                    return;
                }
                if (currentStatus == MiaStatusType.Excited)
                {
                    amount *= 2.0f;
                }
                if (currentStatus == MiaStatusType.Sleepy)
                {
                    amount *= 0.5f;
                }
            }
            bool anyHorror = false;
            if (Current.Game != null && Current.Game.Maps != null)
            {
                foreach(var map in Current.Game.Maps)
                {
                    if (map.IsPlayerHome)
                    {
                        var mc = map.GetComponent<MapComponent_MiaSetType>();
                        if (mc != null && mc.currentSetType == MiaSetType.Horror)
                        {
                            anyHorror = true;
                            break;
                        }
                    }
                }
            }
            if (anyHorror && source.Contains("Mia_History_MentalBreak".Translate()))
            {
                amount *= 2.0f;
            }
            float oldLevel = interestLevel;
            interestLevel = Mathf.Clamp(interestLevel + amount, 0f, 100f);
            float actualAmount = interestLevel - oldLevel;
            bool isHighDifficulty = source == "Mia_Interest_HighDifficulty".Translate();
            if ((Mathf.Abs(actualAmount) > 0.01f || isHighDifficulty) && !string.IsNullOrEmpty(source))
            {
                if (isHighDifficulty && recentEvents.Count > 0 && recentEvents.Last().source == source && Find.TickManager.TicksGame - recentEvents.Last().tick < 120)
                {
                    recentEvents.Last().amount += actualAmount;
                    recentEvents.Last().tick = Find.TickManager.TicksGame;
                }
                else
                {
                    recentEvents.Add(new InterestEvent { source = source, amount = actualAmount, tick = Find.TickManager.TicksGame });
                    if (recentEvents.Count > MaxRecentEvents)
                    {
                        recentEvents.RemoveAt(0);
                    }
                }
            }
        }
        private bool ShouldBlockInterestGainDuringPostZoomiesRest(float amount, string source)
        {
            if (!MiaSettings.enablePostZoomiesRestStatus) return false;
            if (currentStatus != MiaStatusType.PostZoomiesRest) return false;
            if (amount <= 0f) return false;
            if (source.NullOrEmpty()) return false;

            return source == "Mia_History_ColonistDowned".Translate()
                || source == "Mia_History_HumanDowned".Translate()
                || source == "Mia_Interest_Fire".Translate()
                || source == "Mia_Interest_HighRisk".Translate()
                || source == "Mia_Interest_HighDifficulty".Translate();
        }
        public string GetInterestTrend()
        {
            int ticksNow = Find.TickManager.TicksGame;
            if (ticksNow - interestTrendTicks < TrendTrackingDuration)
            {
                float trend = interestLevel - lastInterestLevel;
                if (Mathf.Abs(trend) < 1f)
                {
                    return "Mia_Trend_Stable".Translate();
                }
                else if (trend > 0)
                {
                    return "Mia_Trend_Rising".Translate();
                }
                else
                {
                    return "Mia_Trend_Falling".Translate();
                }
            }
            lastInterestLevel = interestLevel;
            interestTrendTicks = ticksNow;
            return "Mia_Trend_Stable".Translate();
        }
        public System.Collections.Generic.List<(string source, float amount, int tick)> GetRecentEvents()
        {
            var result = new System.Collections.Generic.List<(string, float, int)>();
            foreach (var e in recentEvents)
            {
                result.Add((e.source, e.amount, e.tick));
            }
            return result;
        }
        public void StartFuryMode()
        {
            if (isFuryMode) return;
            isFuryMode = true;
            interestLevel = 100f; 
            lastFuryEventTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            Find.LetterStack.ReceiveLetter("Mia_FuryTitle".Translate(), "Mia_FuryDesc".Translate(), LetterDefOf.ThreatBig, favoredPawn != null ? new LookTargets(favoredPawn) : AnyPlayerHomeMapLookTargets());
        }
        public void StartCrazyMode(string reason = null)
        {
            if (isCrazyMode) return;
            isCrazyMode = true;
            isFuryMode = true;
            interestLevel = 100f;
            crazyAttacksRemaining = CrazyAttackCount;
            lastCrazyAttackTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            string label = "Mia_CrazyTitle".Translate();
            string text = "Mia_CrazyDesc".Translate(MiaSettings.crazyEventIntervalHours.ToString("F0"), MiaSettings.crazyAttackCount);
            if (!string.IsNullOrEmpty(reason))
            {
                text = reason;
            }
            Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.ThreatBig, favoredPawn != null ? new LookTargets(favoredPawn) : AnyPlayerHomeMapLookTargets());
        }
        public void EndFuryMode(string reason)
        {
            if (!isFuryMode) return;
            isFuryMode = false;
            interestLevel = 50f; 
            Find.LetterStack.ReceiveLetter("Mia_CalmedDown".Translate(), "Mia_CalmedDownDesc".Translate(reason.Translate()), LetterDefOf.PositiveEvent);
            ResolveFavoredPawn(); 
        }
        public void CalmFromFavoredResurrection(Pawn pawn)
        {
            if (pawn == null) return;
            if (!isFuryMode || isCrazyMode) return;
            if (favoredPawn != pawn) return;
            isFuryMode = false;
            interestLevel = 50f;
            lastFuryEventTick = Find.TickManager != null ? Find.TickManager.TicksGame : lastFuryEventTick;
            ApplyFavoredHediff(pawn);
            Find.LetterStack.ReceiveLetter("Mia_FavoriteResurrected".Translate(), "Mia_FavoriteResurrectedDesc".Translate(), LetterDefOf.PositiveEvent, pawn);
        }
        private void EndCrazyMode()
        {
            isCrazyMode = false;
            isFuryMode = false;
            crazyAttacksRemaining = 0;
            interestLevel = 50f;
            favoredPawn = null;
            lastFuryEventTick = 0;
            ResolveFavoredPawn();
            Find.LetterStack.ReceiveLetter("Mia_RestoredToCalm".Translate(), "Mia_RestoredToCalmDesc".Translate(), LetterDefOf.PositiveEvent);
        }
        public void UpdateLastMajorEvent()
        {
            lastMajorEventTick = Find.TickManager.TicksGame;
        }
        public void UpdateLastNewColonist()
        {
            lastNewColonistTick = Find.TickManager.TicksGame;
            noNewColonistsPenaltyApplied = false; 
        }
        public int LastMajorEventTick => lastMajorEventTick;
        public int LastNewColonistTick => lastNewColonistTick;
        public bool NoNewColonistsPenaltyApplied => noNewColonistsPenaltyApplied;
        private void CheckStatusExpiration()
        {
            if (currentStatus != MiaStatusType.None)
            {
                if (currentStatus == MiaStatusType.PostZoomiesRest && !MiaSettings.enablePostZoomiesRestStatus)
                {
                    currentStatus = MiaStatusType.None;
                    statusEndTick = 0;
                    return;
                }
                if (Find.TickManager.TicksGame >= statusEndTick)
                {
                    currentStatus = MiaStatusType.None;
                    Find.LetterStack.ReceiveLetter("Mia_Status_Ended".Translate(), "Mia_Status_EndedDesc".Translate(), LetterDefOf.NeutralEvent);
                }
            }
        }
        private void TriggerPostZoomiesRestStatus(int ticksNow)
        {
            if (!MiaSettings.enablePostZoomiesRestStatus) return;
            float minDays = Mathf.Min(MiaSettings.postZoomiesRestMinDays, MiaSettings.postZoomiesRestMaxDays);
            float maxDays = Mathf.Max(MiaSettings.postZoomiesRestMinDays, MiaSettings.postZoomiesRestMaxDays);
            int durationTicks = Mathf.Max(1, Mathf.RoundToInt(Rand.Range(minDays, maxDays) * 60000f));
            currentStatus = MiaStatusType.PostZoomiesRest;
            statusEndTick = ticksNow + durationTicks;
            string labelKey = $"Mia_Status_{MiaStatusType.PostZoomiesRest}";
            string descKey = $"Mia_Status_{MiaStatusType.PostZoomiesRest}Desc";
            Find.LetterStack.ReceiveLetter(labelKey.Translate(), descKey.Translate(), LetterDefOf.NeutralEvent);
        }
        private void TryTriggerStatus()
        {
            if (currentStatus != MiaStatusType.None) return;
            if (isFuryMode || isCrazyMode) return;
            if (CurrentStage == InterestStage.Zoomies) return;
            if (Rand.Value < MiaSettings.statusTriggerChance)
            {
                MiaStatusType newStatus = PickStatusType();
                currentStatus = newStatus;
                recentStatusTriggers.Add(newStatus);
                if (recentStatusTriggers.Count > 2)
                {
                    recentStatusTriggers.RemoveAt(0);
                }
                float minDays = Mathf.Min(MiaSettings.statusMinDurationDays, MiaSettings.statusMaxDurationDays);
                float maxDays = Mathf.Max(MiaSettings.statusMinDurationDays, MiaSettings.statusMaxDurationDays);
                int duration = Mathf.RoundToInt(Rand.Range(minDays, maxDays) * 60000f);
                statusEndTick = Find.TickManager.TicksGame + duration;
                string labelKey = $"Mia_Status_{newStatus}";
                string descKey = $"Mia_Status_{newStatus}Desc";
                Find.LetterStack.ReceiveLetter(labelKey.Translate(), descKey.Translate(), LetterDefOf.NeutralEvent);
            }
        }
        private MiaStatusType PickStatusType()
        {
            MiaStatusType[] types = new[]
            {
                MiaStatusType.Slacking,
                MiaStatusType.Tipsy,
                MiaStatusType.Excited,
                MiaStatusType.Bored,
                MiaStatusType.Generous,
                MiaStatusType.Sleepy
            };
            float[] weights = new[] { 0.25f, 0.10f, 0.15f, 0.20f, 0.15f, 0.15f };
            var indices = new List<int>();
            for (int i = 0; i < types.Length; i++)
            {
                if (recentStatusTriggers == null || !recentStatusTriggers.Contains(types[i]))
                {
                    indices.Add(i);
                }
            }
            if (indices.Count == 0)
            {
                for (int i = 0; i < types.Length; i++)
                {
                    indices.Add(i);
                }
            }
            float total = 0f;
            for (int i = 0; i < indices.Count; i++)
            {
                total += weights[indices[i]];
            }
            float roll = Rand.Value * total;
            float cumulative = 0f;
            for (int i = 0; i < indices.Count; i++)
            {
                cumulative += weights[indices[i]];
                if (roll <= cumulative)
                {
                    return types[indices[i]];
                }
            }
            return types[indices[indices.Count - 1]];
        }
        private void CheckFire()
        {
            if (Current.Game == null || Current.Game.Maps == null) return;
            int fireCount = 0;
            foreach (var map in Current.Game.Maps)
            {
                if (map.listerThings == null) continue;
                fireCount += map.listerThings.ThingsOfDef(ThingDefOf.Fire).Count;
            }
            if (fireCount > 10)
            {
                AddInterest(0.5f, "Mia_Interest_Fire".Translate()); 
            }
        }
        private void CheckRisk()
        {
            if (Current.Game == null || Current.Game.Maps == null) return;
            foreach (var map in Current.Game.Maps)
            {
                if (map.IsPlayerHome)
                {
                    if (map.wealthWatcher == null || map.mapPawns == null) continue;
                    float wealth = map.wealthWatcher.WealthTotal;
                    int colonists = map.mapPawns.FreeColonistsCount;
                    if (colonists > 0 && wealth / colonists > MiaSettings.highRiskWealthPerColonist)
                    {
                        AddInterest(2f, "Mia_Interest_HighRisk".Translate());
                    }
                }
            }
        }
        private void CheckHighMood()
        {
            if (isFuryMode || isCrazyMode) return;
            if (Current.Game == null || Current.Game.Maps == null) return;
            foreach (var map in Current.Game.Maps)
            {
                if (!map.IsPlayerHome) continue;
                if (map.mapPawns == null) continue;
                var pawns = map.mapPawns.FreeColonistsSpawned;
                if (pawns == null || pawns.Count == 0) continue;
                float sum = 0f;
                int count = 0;
                for (int i = 0; i < pawns.Count; i++)
                {
                    Pawn p = pawns[i];
                    if (p?.needs?.mood == null) continue;
                    if ((p.DevelopmentalStage & (DevelopmentalStage.Baby | DevelopmentalStage.Newborn)) != 0) continue; 
                    sum += p.needs.mood.CurLevel;
                    count++;
                }
                if (count <= 0) continue;
                float avg = sum / count;
                if (avg >= 0.72f)
                {
                    float gain = MiaSettings.highMoodInterestGain;
                    var mapComp = map.GetComponent<MapComponent_MiaSetType>();
                    if (mapComp != null && mapComp.currentSetType == MiaSetType.Romance)
                    {
                        gain *= 3.0f;
                    }
                    AddInterest(gain, "Mia_Interest_HighMood".Translate() + $" ({map.Parent.Label})");
                }
            }
        }
        private void CheckPositiveEvents()
        {
            if (isFuryMode || isCrazyMode) return;
            InterestStage stage = CurrentStage;
            if (stage < InterestStage.Attentive || stage > InterestStage.Zoomies) return;
            int ticksNow = Find.TickManager.TicksGame;
            if (ticksNow - lastPositiveEventTick < PositiveEventIntervalTicks) return;
            lastPositiveEventTick = ticksNow;
            if (!TryGetAnyPlayerHomeMap(out Map map)) return;
            float t = Mathf.InverseLerp(40f, 100f, interestLevel);
            float chance = Mathf.Lerp(0.08f, 0.45f, t) * MiaSettings.positiveEventChanceMultiplier;
            if (currentStatus == MiaStatusType.Generous)
            {
                chance *= 2.0f;
            }
            else if (currentStatus == MiaStatusType.Sleepy)
            {
                chance *= 0.5f;
            }
            chance = Mathf.Clamp01(chance);
            if (!Rand.Chance(chance)) return;
            TryExecutePositiveIncident(map);
        }
        private void CheckQuestEvents()
        {
            if (isFuryMode || isCrazyMode) return;
            InterestStage stage = CurrentStage;
            if (stage < InterestStage.Attentive) return;
            int ticksNow = Find.TickManager.TicksGame;
            bool anyAnimeSet = false;
            if (Current.Game != null && Current.Game.Maps != null)
            {
                for (int i = 0; i < Current.Game.Maps.Count; i++)
                {
                    Map homeMap = Current.Game.Maps[i];
                    if (homeMap == null || !homeMap.IsPlayerHome)
                    {
                        continue;
                    }

                    MapComponent_MiaSetType mapComp = homeMap.GetComponent<MapComponent_MiaSetType>();
                    if (mapComp != null && mapComp.currentSetType == MiaSetType.Anime)
                    {
                        anyAnimeSet = true;
                        break;
                    }
                }
            }
            int questCheckInterval = anyAnimeSet ? 30000 : 60000;
            if (ticksNow - lastQuestTick < questCheckInterval) return;
            float chance = MiaSettings.baseQuestChance;
            if (stage >= InterestStage.Playful)
            {
                chance = MiaSettings.baseQuestChance + MiaSettings.highInterestQuestBonus * 0.5f;
            }
            if (stage >= InterestStage.Zoomies)
            {
                chance = MiaSettings.baseQuestChance + MiaSettings.highInterestQuestBonus;
            }
            if (anyAnimeSet)
            {
                chance *= 1.6f;
            }
            chance = Mathf.Clamp01(chance);
            if (Rand.Value < chance)
            {
                lastQuestTick = ticksNow;
                TryExecuteRandomQuest();
            }
        }
        public void ResolveFavoredPawn()
        {
            if (isFuryMode || isCrazyMode) return;
            if (favoredPawn != null && !favoredPawn.Dead) return;
            if (Current.Game == null || Current.Game.Maps == null) return;
            var candidates = new System.Collections.Generic.List<Pawn>();
            foreach (var map in Current.Game.Maps)
            {
                if (map.mapPawns != null)
                {
                    candidates.AddRange(map.mapPawns.FreeColonists.Where(p => !p.Dead && p.RaceProps.Humanlike && (p.DevelopmentalStage & (DevelopmentalStage.Baby | DevelopmentalStage.Newborn)) == 0));
                }
            }
            if (candidates.Count > 0)
            {
                favoredPawn = candidates.RandomElement();
                ApplyFavoredHediff(favoredPawn);
                Find.LetterStack.ReceiveLetter("Mia_FavoriteChosen".Translate(), "Mia_FavoriteChosenDesc".Translate(favoredPawn.LabelShort), LetterDefOf.PositiveEvent, favoredPawn);
            }
        }
        public void StartPreparationMode()
        {
            isPreparationMode = true;
            int durationTicks = Mathf.RoundToInt(MiaSettings.preparationModeDays * 60000f);
            preparationEndTick = Find.TickManager.TicksGame + durationTicks;
            interestLevel = 50f;
            preparationLastTick = Find.TickManager.TicksGame;
            Find.LetterStack.ReceiveLetter("Mia_PrepMode_Label".Translate(), "Mia_PrepMode_Desc".Translate(MiaSettings.preparationModeDays), LetterDefOf.NeutralEvent);
        }
        public void EndPreparationMode()
        {
            if (!isPreparationMode) return;
            isPreparationMode = false;
            preparationEndTick = -1;
            preparationLastTick = -1;
            Find.LetterStack.ReceiveLetter("Mia_PrepMode_End_Label".Translate(), "Mia_PrepMode_End_Desc".Translate(), LetterDefOf.PositiveEvent);
        }
        private void ApplyFavoredHediff(Pawn p)
        {
            var def = DefDatabase<HediffDef>.GetNamed("MiasGaze", false);
            if (def != null)
            {
                var existing = p.health.hediffSet.GetFirstHediffOfDef(def);
                if (existing == null)
                {
                    p.health.AddHediff(def);
                }
            }
        }
        private void TryExecuteRandomQuest()
        {
            if (!TryGetAnyPlayerHomeMap(out Map map)) return;
            IncidentDef def = IncidentDefOf.GiveQuest_Random;
            if (def == null) return;
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            if (def.Worker.TryExecute(parms))
            {
            }
        }
        private static void TryExecutePositiveIncident(Map map)
        {
            if (map == null) return;
            string[] incidentDefNames = 
            {
                "CargoPods",
                "AmbrosiaSprout",
                "WandererJoin",
                "TraderCaravanArrival",
                "VisitorGroup",
                "FarmAnimalsWanderIn",
                "FertileGround",
                "WildManJoin",
                "GiftFromHeaven",
                "RefugeeChased",
                "Quest_AncientComplex",
                "Quest_AncientShrine",
                "Quest_FindArtifact"
            };
            for (int i = 0; i < 12; i++)
            {
                string defName = incidentDefNames[Rand.Range(0, incidentDefNames.Length)];
                IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail(defName);
                if (def == null) continue;
                if (!def.TargetAllowed(map)) continue;
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                if (defName == "VisitorGroup" || defName == "TraderCaravanArrival" || defName == "TravelerGroup" || defName == "RaidFriendly")
                {
                    parms.forced = false;
                }
                else
                {
                    parms.forced = true;
                }
                if (def.Worker.TryExecute(parms)) return;
            }
        }
        public void DecreaseDeepSleepTimer(int ticks)
        {
            if (deepSleepStartTick > 0)
            {
                deepSleepStartTick -= ticks;
            }
        }
        public void AddLegendaryCraftCharge(int count)
        {
            if (count <= 0) return;
            legendaryCraftCharges = Mathf.Max(0, legendaryCraftCharges + count);
        }
        public bool TryConsumeLegendaryCraftCharge(Pawn pawn)
        {
            if (legendaryCraftCharges <= 0) return false;
            if (pawn == null || pawn.Faction != Faction.OfPlayer) return false;
            legendaryCraftCharges--;
            return true;
        }
        public void ActivateCalmMind(int durationTicks)
        {
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            int targetTick = ticksNow + Mathf.Max(1, durationTicks);
            calmMindUntilTick = Math.Max(calmMindUntilTick, targetTick);
        }
        public bool IsCalmMindActiveFor(Pawn pawn)
        {
            if (pawn == null) return false;
            if (!pawn.IsColonist && !pawn.IsSlaveOfColony) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            return calmMindUntilTick > ticksNow;
        }
        public void ActivateGestaltMind(int durationTicks)
        {
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            int targetTick = ticksNow + Mathf.Max(1, durationTicks);
            gestaltMindUntilTick = Math.Max(gestaltMindUntilTick, targetTick);
            TickGestaltMindLock(ticksNow);
        }
        public bool IsGestaltMindActive
        {
            get
            {
                int ticksNow = Find.TickManager?.TicksGame ?? 0;
                return gestaltMindUntilTick > ticksNow;
            }
        }
        private void TickGestaltMindLock(int ticksNow)
        {
            if (gestaltMindUntilTick <= ticksNow) return;
            List<Pawn> pawns = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers;
            if (pawns == null || pawns.Count == 0) return;
            List<Pawn> moodPawns = pawns.Where(p => p?.needs?.mood != null && !p.Dead).ToList();
            if (moodPawns.Count == 0) return;
            float maxMood = moodPawns.Max(p => p.needs.mood.CurLevel);
            for (int i = 0; i < moodPawns.Count; i++)
            {
                moodPawns[i].needs.mood.CurLevel = maxMood;
            }
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref interestLevel, "interestLevel", 50f);
            Scribe_Values.Look(ref isFuryMode, "isFuryMode", false);
            Scribe_Values.Look(ref isCrazyMode, "isCrazyMode", false);
            Scribe_Values.Look(ref currentStatus, "currentStatus", MiaStatusType.None);
            Scribe_Values.Look(ref statusEndTick, "statusEndTick", 0);
            Scribe_Values.Look(ref miaAvatarTokens, "miaAvatarTokens", 0);
            Scribe_Values.Look(ref miaAvatarJoined, "miaAvatarJoined", false);
            Scribe_Values.Look(ref unknownGiftCooldown, "unknownGiftCooldown", 0);
            Scribe_Values.Look(ref overlayPosX, "overlayPosX", -1f);
            Scribe_Values.Look(ref overlayPosY, "overlayPosY", -1f);
            Scribe_Values.Look(ref lastFireCheckTick, "lastFireCheckTick", 0);
            Scribe_Values.Look(ref lastRiskCheckTick, "lastRiskCheckTick", 0);
            Scribe_Values.Look(ref lastKidnapCheckTick, "lastKidnapCheckTick", 0);
            Scribe_Values.Look(ref lastFuryEventTick, "lastFuryEventTick", 0);
            Scribe_Values.Look(ref lastCrazyAttackTick, "lastCrazyAttackTick", 0);
            Scribe_Values.Look(ref crazyAttacksRemaining, "crazyAttacksRemaining", 0);
            Scribe_Values.Look(ref isPreparationMode, "isPreparationMode", false);
            Scribe_Values.Look(ref preparationEndTick, "preparationEndTick", -1);
            Scribe_Values.Look(ref preparationStartupProcessed, "preparationStartupProcessed", false);
            Scribe_Values.Look(ref preparationLastTick, "preparationLastTick", -1);
            Scribe_Values.Look(ref deepSleepStartTick, "deepSleepStartTick", -1);
            Scribe_Values.Look(ref zoomiesStartTick, "zoomiesStartTick", -1);
            Scribe_Values.Look(ref zoomiesPlannedTotalRaids, "zoomiesPlannedTotalRaids", 0);
            Scribe_Values.Look(ref zoomiesPlannedRemainingRaids, "zoomiesPlannedRemainingRaids", 0);
            Scribe_Values.Look(ref zoomiesNextScheduledIndex, "zoomiesNextScheduledIndex", 0);
            Scribe_Values.Look(ref zoomiesNextConsecutiveRaidTick, "zoomiesNextConsecutiveRaidTick", -1);
            Scribe_Collections.Look(ref zoomiesSchedule, "zoomiesSchedule", LookMode.Deep);
            Scribe_Values.Look(ref zoomiesTimeoutReached, "zoomiesTimeoutReached", false);
            Scribe_Values.Look(ref zoomiesQueuedRaids, "zoomiesQueuedRaids", 0);
            Scribe_Collections.Look(ref currentWavePawns, "currentWavePawns", LookMode.Reference);
            Scribe_Values.Look(ref currentWavePoints, "currentWavePoints", 0f);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && zoomiesSchedule == null)
            {
                zoomiesSchedule = new List<ZoomiesScheduledAttack>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && currentWavePawns == null)
            {
                currentWavePawns = new HashSet<Pawn>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && currentWavePawns != null)
            {
                currentWavePawns.RemoveWhere(p => p == null);
            }
            Scribe_Values.Look(ref deepSleepGrumpinessFired, "deepSleepGrumpinessFired", false);
            Scribe_Values.Look(ref lastPositiveEventTick, "lastPositiveEventTick", 0);
            Scribe_Values.Look(ref lastQuestTick, "lastQuestTick", 0);
            Scribe_References.Look(ref favoredPawn, "favoredPawn");
            Scribe_Values.Look(ref lastInterestLevel, "lastInterestLevel", 50f);
            Scribe_Values.Look(ref interestTrendTicks, "interestTrendTicks", 0);
            Scribe_Collections.Look(ref recentEvents, "recentEvents", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && recentEvents == null)
            {
                recentEvents = new System.Collections.Generic.List<InterestEvent>();
            }
            Scribe_Collections.Look(ref kidnappedPawns, "kidnappedPawns", LookMode.Deep);
            Scribe_Collections.Look(ref pawnsBeingKidnapped, "pawnsBeingKidnapped", LookMode.Reference);
            Scribe_References.Look(ref pendingKidnapPunishFaction, "pendingKidnapPunishFaction");
            Scribe_Values.Look(ref pendingKidnapPunishExpiresTick, "pendingKidnapPunishExpiresTick", 0);
            Scribe_Values.Look(ref legendaryCraftCharges, "legendaryCraftCharges", 0);
            Scribe_Values.Look(ref calmMindUntilTick, "calmMindUntilTick", -1);
            Scribe_Values.Look(ref gestaltMindUntilTick, "gestaltMindUntilTick", -1);
            Scribe_References.Look(ref lastRaidFaction, "lastRaidFaction");
            Scribe_Values.Look(ref lastRaidFactionTick, "lastRaidFactionTick", 0);
            Scribe_Collections.Look(ref recentStatusTriggers, "recentStatusTriggers", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && recentStatusTriggers == null)
            {
                recentStatusTriggers = new List<MiaStatusType>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && kidnappedPawns == null)
            {
                kidnappedPawns = new List<KidnapInfo>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && pawnsBeingKidnapped == null)
            {
                pawnsBeingKidnapped = new HashSet<Pawn>();
            }
            Scribe_Values.Look(ref lastMajorEventTick, "lastMajorEventTick", 0);
            Scribe_Values.Look(ref lastNewColonistTick, "lastNewColonistTick", 0);
            Scribe_Values.Look(ref noNewColonistsPenaltyApplied, "noNewColonistsPenaltyApplied", false);
            Scribe_Values.Look(ref nextIncidentID, "nextIncidentID", 1);
            Scribe_Collections.Look(ref rewardedZoomiesIncidentIds, "rewardedZoomiesIncidentIds", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && rewardedZoomiesIncidentIds == null)
            {
                rewardedZoomiesIncidentIds = new HashSet<int>();
            }

            if (Scribe.mode == LoadSaveMode.Saving)
            {
                List<Lord> legacyLordInfoKeys = null;
                List<MiaRaidRewardTracker.RaidInfo> legacyLordInfoValues = null;
                Scribe_Collections.Look(ref lordInfo, "lordInfo", LookMode.Reference, LookMode.Deep, ref legacyLordInfoKeys, ref legacyLordInfoValues);
                lordInfoLoadKeys = lordInfo?.Keys?.ToList() ?? new List<Lord>();
                lordInfoLoadValues = lordInfo?.Values?.ToList() ?? new List<MiaRaidRewardTracker.RaidInfo>();
            }
            Scribe_Collections.Look(ref lordInfoLoadKeys, "lordInfoKeys", LookMode.Reference);
            Scribe_Collections.Look(ref lordInfoLoadValues, "lordInfoValues", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (lordInfo == null)
                {
                    lordInfo = new Dictionary<Lord, MiaRaidRewardTracker.RaidInfo>();
                }
                else
                {
                    lordInfo.Clear();
                }

                int keyCount = lordInfoLoadKeys?.Count ?? 0;
                int valueCount = lordInfoLoadValues?.Count ?? 0;
                int count = Mathf.Min(keyCount, valueCount);
                for (int i = 0; i < count; i++)
                {
                    Lord lord = lordInfoLoadKeys[i];
                    MiaRaidRewardTracker.RaidInfo info = lordInfoLoadValues[i];
                    if (lord != null && info != null && !lordInfo.ContainsKey(lord))
                    {
                        lordInfo.Add(lord, info);
                    }
                }
            }
            List<Pawn> personaPawns = new List<Pawn>();
            List<MiaPersonaDef> personaDefs = new List<MiaPersonaDef>();
            Scribe_Collections.Look(ref pawnPersonas, "pawnPersonas", LookMode.Reference, LookMode.Def, ref personaPawns, ref personaDefs);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && pawnPersonas == null)
            {
                pawnPersonas = new Dictionary<Pawn, MiaPersonaDef>();
            }
            List<Pawn> personaGoodKeys = new List<Pawn>();
            List<int> personaGoodValues = new List<int>();
            Scribe_Collections.Look(ref personaGoodActionLastTick, "personaGoodActionLastTick", LookMode.Reference, LookMode.Value, ref personaGoodKeys, ref personaGoodValues);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && personaGoodActionLastTick == null)
            {
                personaGoodActionLastTick = new Dictionary<Pawn, int>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && personaGoodActionLastTick != null)
            {
                var toRemove = personaGoodActionLastTick.Keys.Where(k => k == null).ToList();
                for (int i = 0; i < toRemove.Count; i++)
                {
                    personaGoodActionLastTick.Remove(toRemove[i]);
                }
            }
            List<Pawn> personaBadKeys = new List<Pawn>();
            List<int> personaBadValues = new List<int>();
            Scribe_Collections.Look(ref personaBadActionLastTick, "personaBadActionLastTick", LookMode.Reference, LookMode.Value, ref personaBadKeys, ref personaBadValues);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && personaBadActionLastTick == null)
            {
                personaBadActionLastTick = new Dictionary<Pawn, int>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && personaBadActionLastTick != null)
            {
                var toRemove = personaBadActionLastTick.Keys.Where(k => k == null).ToList();
                for (int i = 0; i < toRemove.Count; i++)
                {
                    personaBadActionLastTick.Remove(toRemove[i]);
                }
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && pawnPersonas != null)
            {
                var logicDef = HediffDef.Named("Mia_PersonaLogic");
                if (logicDef != null)
                {
                    foreach (var kvp in pawnPersonas)
                    {
                        Pawn p = kvp.Key;
                        if (p != null && p.health != null && !p.health.hediffSet.HasHediff(logicDef))
                        {
                            p.health.AddHediff(logicDef);
                        }
                    }
                }
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                int ticksNow = Find.TickManager?.TicksGame ?? 0;
                if (lastFireCheckTick <= 0) lastFireCheckTick = ticksNow;
                if (lastRiskCheckTick <= 0) lastRiskCheckTick = ticksNow;
                if (lastKidnapCheckTick <= 0) lastKidnapCheckTick = ticksNow;
                postLoadIncidentGraceUntilTick = ticksNow + PostLoadIncidentGraceTicks;
                if (isFuryMode && lastFuryEventTick == 0) lastFuryEventTick = ticksNow;
                if (isCrazyMode && lastCrazyAttackTick == 0) lastCrazyAttackTick = ticksNow;
                if (!isFuryMode && !isCrazyMode && CurrentStage == InterestStage.Zoomies)
                {
                    if (ShouldRestartZoomiesSession(ticksNow))
                    {
                        StartZoomiesSession(ticksNow);
                    }
                    else
                    {
                        if (zoomiesSchedule == null) zoomiesSchedule = new List<ZoomiesScheduledAttack>();
                        if (zoomiesSchedule.Count == 0 && zoomiesPlannedRemainingRaids <= 0)
                        {
                            BuildZoomiesSchedule();
                        }
                        if (zoomiesPlannedRemainingRaids > zoomiesPlannedTotalRaids)
                        {
                            zoomiesPlannedRemainingRaids = zoomiesPlannedTotalRaids;
                        }
                        if (zoomiesPlannedRemainingRaids < 0)
                        {
                            zoomiesPlannedRemainingRaids = 0;
                        }
                        if (zoomiesQueuedRaids <= 0)
                        {
                            zoomiesNextConsecutiveRaidTick = -1;
                        }
                    }
                }
                if (zoomiesTimeoutReached && zoomiesStartTick < 0)
                {
                    zoomiesTimeoutReached = false;
                }
            }
        }
        public void AddMiaAvatarToken()
        {
            if (miaAvatarJoined) return;
            miaAvatarTokens++;
            if (miaAvatarTokens >= 5)
            {
                TriggerMiaAvatarJoin();
            }
            else
            {
                Messages.Message("Mia_TokenCollected".Translate(miaAvatarTokens), MessageTypeDefOf.PositiveEvent);
            }
        }
        public void TriggerMiaAvatarJoin()
        {
            if (miaAvatarJoined) return;
            if (!TryGetAnyPlayerHomeMap(out Map map)) return;
            MiaAvatarDef def = DefDatabase<MiaAvatarDef>.GetNamed("Mia_TheAvatar");
            if (def == null)
            {
                Log.Error("Could not find MiaAvatarDef!");
                return;
            }
            MiaAvatarSpawner.SpawnMia(map, def);
            miaAvatarJoined = true;
        }
    }
}
