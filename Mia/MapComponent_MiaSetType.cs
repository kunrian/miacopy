using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using Verse.Sound;
namespace Mia
{
    public class MapComponent_MiaSetType : MapComponent
    {
        public class ComedyCupidPair : IExposable
        {
            public Pawn first;
            public Pawn second;
            public int endTick = -1;
            public ComedyCupidPair()
            {
            }
            public ComedyCupidPair(Pawn first, Pawn second, int endTick)
            {
                this.first = first;
                this.second = second;
                this.endTick = endTick;
            }
            public bool IsValid => first != null && second != null && first != second;
            public void ExposeData()
            {
                Scribe_References.Look(ref first, "first");
                Scribe_References.Look(ref second, "second");
                Scribe_Values.Look(ref endTick, "endTick", -1);
            }
        }
        public MiaSetType currentSetType = MiaSetType.Standard;
        public int setStartTick = 0;
        public int setDurationTicks = 60000 * 15; 
        public bool anomalyFiredInCurrentHorrorSet = false;
        public string lastSetEventName;
        public int setEventCount = 0; // Tracks events triggered in current set
        private int nextSetEventCheckTick = -1;
        private int lastSetEventTick = -1;
        private float setEventChanceCurrent = 0f;
        private int whosThereEndTick = -1;
        private int whosThereNextToggleTick = -1;
        private List<Pawn> nightOfDeadPawns = new List<Pawn>();
        private int nightOfDeadNextBurnTick = -1;
        private int nightOfDeadNextCleanupTick = -1;
        private bool nightOfDeadPending = false;
        private int preparationPauseLastTick = -1;
        private int nextPawnFlyerCleanupTick = -1;
        private Pawn animeDanceRabbitPawn;
        private Pawn animeDanceTalkerPawn;
        private bool animeDancePendingDialogue = false;
        private int animeDanceDialogueExpireTick = -1;
        private int animeDanceTalkNextCheckTick = -1;
        private int animeDanceEndTick = -1;
        private int animeDanceNextPulseTick = -1;
        private Pawn animeDoraCatPawn;
        private Pawn animeDoraTalkerPawn;
        private bool animeDoraPendingDialogue = false;
        private int animeDoraDialogueExpireTick = -1;
        private int animeDoraTalkNextCheckTick = -1;
        private int animeNpcNextHintTick = -1;
        private readonly Dictionary<int, Mote_PulsingEmoji> animeNpcHintMoteByPawnId = new Dictionary<int, Mote_PulsingEmoji>();
        private List<Pawn> animeJourneyWestPawns = new List<Pawn>();
        private Pawn animeJourneyWestLeaderPawn;
        private IntVec3 animeJourneyWestTargetCell = IntVec3.Invalid;
        private int animeJourneyWestSpawnTick = -1;
        private int animeJourneyWestNextActionTick = -1;
        private Sustainer animeDanceMusicSustainer;
        private Pawn comedyPainSpherePawn;
        private IntVec3 comedyPainSphereTargetCell = IntVec3.Invalid;
        private int comedyPainSphereNextMoveTick = -1;
        private int comedyPainSphereSpawnTick = -1;
        private float comedyPainSphereLastActivityLevel = -1f;
        private int comedyPainSphereSuppressingTicks = 0;
        private int comedySlipEndTick = -1;
        private int comedySlipNextCheckTick = -1;
        private bool comedySlipTriggered = false;
        private Pawn comedySlipSlidingPawn;
        private IntVec3 comedySlipSlideDirection = IntVec3.Invalid;
        private int comedySlipSlideRemainingSteps = 0;
        private int comedySlipSlideNextTick = -1;
        private int comedySlipSpinStep = 0;
        private int comedyToeStubEndTick = -1;
        private int comedyToeStubNextCheckTick = -1;
        private int comedyIronChefEndTick = -1;
        private int comedyIronChefNextCheckTick = -1;
        private Pawn comedyFoodPiratePawn;
        private Thing comedyFoodPirateTargetFood;
        private IntVec3 comedyFoodPirateTargetCell = IntVec3.Invalid;
        private bool comedyFoodPirateFleeing = false;
        private int comedyFoodPirateSpawnTick = -1;
        private int comedyFoodPirateNextActionTick = -1;
        private int comedyFoodPirateNextEatTick = -1;
        private int comedyFoodPirateNextDodgeFxTick = -1;
        private float comedyFoodPirateConsumedNutrition = 0f;
        private int comedyFoodPirateEatAnimEndTick = -1;
        private List<ComedyCupidPair> comedyCupidPairs = new List<ComedyCupidPair>();
        private const int ComedyEventDurationTicks = 15000; // 6 hours
        private const float ComedyReactionChance = 0.2f;
        private const int ComedyCupidDurationTicks = 180000; // 3 days
        private const int ComedyPainSphereMoveIntervalTicks = 75;
        private const float ComedyPainSphereStrideRadius = 4f;
        private const float ComedyPainSpherePhaseRadius = 12f;
        private const int ComedyPainSphereSuppressTriggerTicks = 180; // 3 seconds
        private const int ComedySlipTriggerWindowTicks = 900;
        private const int ComedySlipCheckIntervalTicks = 15;
        private const int ComedySlipSlideStepIntervalTicks = 3;
        private const int ComedySlipSlideCollisionStunTicks = 90;
        private const float ComedySlipSlideCollisionDamage = 2f;
        private const int ComedySlipFixedDistance = 15;
        private const int ComedyFoodPirateActionIntervalTicks = 45;
        private const int ComedyFoodPirateEatBaseCooldownTicks = 90;
        private const float ComedyFoodPirateEatSpeedMultiplier = 1f;
        private const int ComedyFoodPirateEatCooldownTicks = (int)(ComedyFoodPirateEatBaseCooldownTicks / ComedyFoodPirateEatSpeedMultiplier);
        private const int ComedyFoodPirateMaxDurationTicks = 90000;
        private const float ComedyFoodPirateEatBaseNutritionPerBite = 0.28f;
        private const float ComedyFoodPirateLeaveNutritionThreshold = 20f;
        private const int ComedyFoodPirateEatAnimationTicks = 24;
        private const int AnimeJourneyWestActionIntervalTicks = 45;
        private const int AnimeJourneyWestMaxDurationTicks = 90000;
        public const float AnimeJourneyWestMoveSpeed = 5f;
        public const float StoryFoodPirateMoveSpeed = 8f;
        private const int AnimeDanceDurationTicks = 1800; // 30 seconds
        private const int AnimeDanceDialogueTimeoutTicks = 180000; // 3 days
        private const int AnimeDanceTalkCheckIntervalTicks = 15;
        private const int AnimeDoraDialogueTimeoutTicks = 180000; // 3 days
        private const int AnimeDoraTalkCheckIntervalTicks = 15;
        private const int AnimeDancePulseTicks = 6;
        private const int AnimeNpcHintIntervalTicks = 1;
        private const string AnimeDanceAnimationDefName = "Mia_Anime_GreenLightDanceLoop";
        private const string AnimeQuestionMoteDefName = "Mia_Mote_QuestionEmoji";
        private const string StoryFoodPirateEatJobDefName = "Mia_Job_StoryFoodPirateEat";
        public const int StoryFoodPirateEatJobTicks = ComedyFoodPirateEatCooldownTicks;
        private static readonly Color FoodPirateShirtColor = new Color(0.85f, 0.18f, 0.18f);
        private static readonly Color FoodPiratePantsColor = new Color(0.2f, 0.35f, 0.85f);
        private static readonly Color FoodPirateHatColor = new Color(1f, 0.83f, 0.1f);
        private static AnimationDef animeDanceAnimationDefCached;
        private static readonly IntVec3[] AnimeDanceFacingPattern =
        {
            IntVec3.East,
            IntVec3.North,
            IntVec3.West,
            IntVec3.South,
            IntVec3.West,
            IntVec3.North,
            IntVec3.East,
            IntVec3.South
        };
        private static readonly IntVec3[] AnimeJourneyWestFollowOffsets =
        {
            new IntVec3(1, 0, 0),
            new IntVec3(2, 0, 0),
            new IntVec3(1, 0, 1),
            new IntVec3(1, 0, -1),
            new IntVec3(2, 0, 1),
            new IntVec3(2, 0, -1)
        };
        public MapComponent_MiaSetType(Map map) : base(map)
        {
        }
        private LookTargets MapCenterLookTargets()
        {
            return map != null ? new LookTargets(new TargetInfo(map.Center, map)) : LookTargets.Invalid;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref currentSetType, "currentSetType", MiaSetType.Standard);
            Scribe_Values.Look(ref setStartTick, "setStartTick", 0);
            Scribe_Values.Look(ref setDurationTicks, "setDurationTicks", 60000 * 15);
            Scribe_Values.Look(ref anomalyFiredInCurrentHorrorSet, "anomalyFiredInCurrentHorrorSet", false);
            Scribe_Values.Look(ref lastSetEventName, "lastSetEventName");
            Scribe_Values.Look(ref setEventCount, "setEventCount", 0);
            Scribe_Values.Look(ref nextSetEventCheckTick, "nextSetEventCheckTick", -1);
            Scribe_Values.Look(ref lastSetEventTick, "lastSetEventTick", -1);
            Scribe_Values.Look(ref setEventChanceCurrent, "setEventChanceCurrent", 0f);
            Scribe_Values.Look(ref whosThereEndTick, "whosThereEndTick", -1);
            Scribe_Values.Look(ref whosThereNextToggleTick, "whosThereNextToggleTick", -1);
            Scribe_Collections.Look(ref nightOfDeadPawns, "nightOfDeadPawns", LookMode.Reference);
            Scribe_Values.Look(ref nightOfDeadNextBurnTick, "nightOfDeadNextBurnTick", -1);
            Scribe_Values.Look(ref nightOfDeadNextCleanupTick, "nightOfDeadNextCleanupTick", -1);
            Scribe_Values.Look(ref nightOfDeadPending, "nightOfDeadPending", false);
            Scribe_Values.Look(ref preparationPauseLastTick, "preparationPauseLastTick", -1);
            Scribe_Values.Look(ref nextPawnFlyerCleanupTick, "nextPawnFlyerCleanupTick", -1);
            Scribe_References.Look(ref animeDanceRabbitPawn, "animeDanceRabbitPawn");
            Scribe_References.Look(ref animeDanceTalkerPawn, "animeDanceTalkerPawn");
            Scribe_Values.Look(ref animeDancePendingDialogue, "animeDancePendingDialogue", false);
            Scribe_Values.Look(ref animeDanceDialogueExpireTick, "animeDanceDialogueExpireTick", -1);
            Scribe_Values.Look(ref animeDanceTalkNextCheckTick, "animeDanceTalkNextCheckTick", -1);
            Scribe_Values.Look(ref animeDanceEndTick, "animeDanceEndTick", -1);
            Scribe_Values.Look(ref animeDanceNextPulseTick, "animeDanceNextPulseTick", -1);
            Scribe_References.Look(ref animeDoraCatPawn, "animeDoraCatPawn");
            Scribe_References.Look(ref animeDoraTalkerPawn, "animeDoraTalkerPawn");
            Scribe_Values.Look(ref animeDoraPendingDialogue, "animeDoraPendingDialogue", false);
            Scribe_Values.Look(ref animeDoraDialogueExpireTick, "animeDoraDialogueExpireTick", -1);
            Scribe_Values.Look(ref animeDoraTalkNextCheckTick, "animeDoraTalkNextCheckTick", -1);
            Scribe_Values.Look(ref animeNpcNextHintTick, "animeNpcNextHintTick", -1);
            Scribe_Collections.Look(ref animeJourneyWestPawns, "animeJourneyWestPawns", LookMode.Reference);
            Scribe_References.Look(ref animeJourneyWestLeaderPawn, "animeJourneyWestLeaderPawn");
            Scribe_Values.Look(ref animeJourneyWestTargetCell, "animeJourneyWestTargetCell", IntVec3.Invalid);
            Scribe_Values.Look(ref animeJourneyWestSpawnTick, "animeJourneyWestSpawnTick", -1);
            Scribe_Values.Look(ref animeJourneyWestNextActionTick, "animeJourneyWestNextActionTick", -1);
            Scribe_References.Look(ref comedyPainSpherePawn, "comedyPainSpherePawn");
            Scribe_Values.Look(ref comedyPainSphereTargetCell, "comedyPainSphereTargetCell", IntVec3.Invalid);
            Scribe_Values.Look(ref comedyPainSphereNextMoveTick, "comedyPainSphereNextMoveTick", -1);
            Scribe_Values.Look(ref comedyPainSphereSpawnTick, "comedyPainSphereSpawnTick", -1);
            Scribe_Values.Look(ref comedyPainSphereLastActivityLevel, "comedyPainSphereLastActivityLevel", -1f);
            Scribe_Values.Look(ref comedyPainSphereSuppressingTicks, "comedyPainSphereSuppressingTicks", 0);
            Scribe_Values.Look(ref comedySlipEndTick, "comedySlipEndTick", -1);
            Scribe_Values.Look(ref comedySlipNextCheckTick, "comedySlipNextCheckTick", -1);
            Scribe_Values.Look(ref comedySlipTriggered, "comedySlipTriggered", false);
            Scribe_References.Look(ref comedySlipSlidingPawn, "comedySlipSlidingPawn");
            Scribe_Values.Look(ref comedySlipSlideDirection, "comedySlipSlideDirection", IntVec3.Invalid);
            Scribe_Values.Look(ref comedySlipSlideRemainingSteps, "comedySlipSlideRemainingSteps", 0);
            Scribe_Values.Look(ref comedySlipSlideNextTick, "comedySlipSlideNextTick", -1);
            Scribe_Values.Look(ref comedySlipSpinStep, "comedySlipSpinStep", 0);
            Scribe_Values.Look(ref comedyToeStubEndTick, "comedyToeStubEndTick", -1);
            Scribe_Values.Look(ref comedyToeStubNextCheckTick, "comedyToeStubNextCheckTick", -1);
            Scribe_Values.Look(ref comedyIronChefEndTick, "comedyIronChefEndTick", -1);
            Scribe_Values.Look(ref comedyIronChefNextCheckTick, "comedyIronChefNextCheckTick", -1);
            Scribe_References.Look(ref comedyFoodPiratePawn, "comedyFoodPiratePawn");
            Scribe_References.Look(ref comedyFoodPirateTargetFood, "comedyFoodPirateTargetFood");
            Scribe_Values.Look(ref comedyFoodPirateTargetCell, "comedyFoodPirateTargetCell", IntVec3.Invalid);
            Scribe_Values.Look(ref comedyFoodPirateFleeing, "comedyFoodPirateFleeing", false);
            Scribe_Values.Look(ref comedyFoodPirateSpawnTick, "comedyFoodPirateSpawnTick", -1);
            Scribe_Values.Look(ref comedyFoodPirateNextActionTick, "comedyFoodPirateNextActionTick", -1);
            Scribe_Values.Look(ref comedyFoodPirateNextEatTick, "comedyFoodPirateNextEatTick", -1);
            Scribe_Values.Look(ref comedyFoodPirateNextDodgeFxTick, "comedyFoodPirateNextDodgeFxTick", -1);
            Scribe_Values.Look(ref comedyFoodPirateConsumedNutrition, "comedyFoodPirateConsumedNutrition", 0f);
            Scribe_Values.Look(ref comedyFoodPirateEatAnimEndTick, "comedyFoodPirateEatAnimEndTick", -1);
            Scribe_Collections.Look(ref comedyCupidPairs, "comedyCupidPairs", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && nightOfDeadPawns == null)
            {
                nightOfDeadPawns = new List<Pawn>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && nightOfDeadPawns != null)
            {
                nightOfDeadPawns.RemoveAll(p => p == null);
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && (comedyPainSpherePawn == null || comedyPainSpherePawn.Destroyed || comedyPainSpherePawn.Map != map))
            {
                comedyPainSpherePawn = null;
                comedyPainSphereTargetCell = IntVec3.Invalid;
                comedyPainSphereNextMoveTick = -1;
                comedyPainSphereSpawnTick = -1;
                comedyPainSphereLastActivityLevel = -1f;
                comedyPainSphereSuppressingTicks = 0;
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (comedySlipSlidingPawn != null &&
                    (comedySlipSlidingPawn.Destroyed || comedySlipSlidingPawn.Dead || comedySlipSlidingPawn.Map != map || !comedySlipSlidingPawn.Spawned))
                {
                    ResetComedySlipSlideState();
                }
                else if (comedySlipSlideRemainingSteps <= 0)
                {
                    ResetComedySlipSlideState();
                }
                if (comedySlipEndTick <= 0)
                {
                    comedySlipTriggered = false;
                }
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && (comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed || comedyFoodPiratePawn.Map != map))
            {
                ResetStoryFoodPirateState();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (animeDanceRabbitPawn != null && (animeDanceRabbitPawn.Destroyed || animeDanceRabbitPawn.Dead || animeDanceRabbitPawn.Map != map))
                {
                    animeDanceRabbitPawn = null;
                }
                if (animeDanceTalkerPawn != null && (animeDanceTalkerPawn.Destroyed || animeDanceTalkerPawn.Dead || animeDanceTalkerPawn.Map != map))
                {
                    animeDanceTalkerPawn = null;
                    animeDanceTalkNextCheckTick = -1;
                }
                if (!animeDancePendingDialogue)
                {
                    animeDanceTalkerPawn = null;
                    animeDanceTalkNextCheckTick = -1;
                    animeDanceDialogueExpireTick = -1;
                }
                else if (animeDanceDialogueExpireTick <= 0)
                {
                    animeDanceDialogueExpireTick = (Find.TickManager?.TicksGame ?? 0) + AnimeDanceDialogueTimeoutTicks;
                }
                if (animeDanceEndTick > 0 && animeDanceNextPulseTick <= 0)
                {
                    animeDanceNextPulseTick = Find.TickManager?.TicksGame ?? 0;
                }
                if (animeDoraCatPawn != null && (animeDoraCatPawn.Destroyed || animeDoraCatPawn.Dead || animeDoraCatPawn.Map != map))
                {
                    animeDoraCatPawn = null;
                }
                if (animeDoraTalkerPawn != null && (animeDoraTalkerPawn.Destroyed || animeDoraTalkerPawn.Dead || animeDoraTalkerPawn.Map != map))
                {
                    animeDoraTalkerPawn = null;
                    animeDoraTalkNextCheckTick = -1;
                }
                if (!animeDoraPendingDialogue)
                {
                    animeDoraTalkerPawn = null;
                    animeDoraTalkNextCheckTick = -1;
                    animeDoraDialogueExpireTick = -1;
                }
                else if (animeDoraDialogueExpireTick <= 0)
                {
                    animeDoraDialogueExpireTick = (Find.TickManager?.TicksGame ?? 0) + AnimeDoraDialogueTimeoutTicks;
                }
                if (animeJourneyWestPawns == null)
                {
                    animeJourneyWestPawns = new List<Pawn>();
                }
                else
                {
                    animeJourneyWestPawns.RemoveAll(p => p == null || p.Destroyed || p.Map != map);
                }
                if (animeJourneyWestLeaderPawn != null &&
                    (animeJourneyWestLeaderPawn.Destroyed || animeJourneyWestLeaderPawn.Dead || animeJourneyWestLeaderPawn.Map != map || !animeJourneyWestPawns.Contains(animeJourneyWestLeaderPawn)))
                {
                    animeJourneyWestLeaderPawn = null;
                }
                if (animeJourneyWestPawns.Count > 0 && animeJourneyWestLeaderPawn == null)
                {
                    animeJourneyWestLeaderPawn = ResolveAnimeJourneyWestLeader();
                }
                if (animeJourneyWestPawns.Count == 0)
                {
                    animeJourneyWestLeaderPawn = null;
                    animeJourneyWestTargetCell = IntVec3.Invalid;
                    animeJourneyWestSpawnTick = -1;
                    animeJourneyWestNextActionTick = -1;
                }
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && comedyCupidPairs == null)
            {
                comedyCupidPairs = new List<ComedyCupidPair>();
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && comedyCupidPairs != null)
            {
                int ticksNow = Find.TickManager?.TicksGame ?? 0;
                comedyCupidPairs.RemoveAll(p =>
                    p == null ||
                    !p.IsValid ||
                    p.endTick <= ticksNow ||
                    p.first.Destroyed ||
                    p.second.Destroyed ||
                    p.first.Dead ||
                    p.second.Dead);
            }
        }
        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (Find.Storyteller == null || Find.Storyteller.def == null || Find.Storyteller.def.defName != "Mia") return;
            var interestComp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            if (interestComp != null && interestComp.isPreparationMode)
            {
                int ticksNow = Find.TickManager?.TicksGame ?? 0;
                if (preparationPauseLastTick < 0)
                {
                    preparationPauseLastTick = ticksNow;
                }
                else
                {
                    int pauseDelta = ticksNow - preparationPauseLastTick;
                    if (pauseDelta > 0)
                    {
                        setStartTick += pauseDelta;
                        if (nextSetEventCheckTick > 0) nextSetEventCheckTick += pauseDelta;
                        if (lastSetEventTick > 0) lastSetEventTick += pauseDelta;
                        if (whosThereEndTick > 0) whosThereEndTick += pauseDelta;
                        if (whosThereNextToggleTick > 0) whosThereNextToggleTick += pauseDelta;
                        if (nightOfDeadNextBurnTick > 0) nightOfDeadNextBurnTick += pauseDelta;
                        if (nightOfDeadNextCleanupTick > 0) nightOfDeadNextCleanupTick += pauseDelta;
                        if (nextPawnFlyerCleanupTick > 0) nextPawnFlyerCleanupTick += pauseDelta;
                        if (animeDanceEndTick > 0) animeDanceEndTick += pauseDelta;
                        if (animeDanceNextPulseTick > 0) animeDanceNextPulseTick += pauseDelta;
                        if (animeDanceDialogueExpireTick > 0) animeDanceDialogueExpireTick += pauseDelta;
                        if (animeDanceTalkNextCheckTick > 0) animeDanceTalkNextCheckTick += pauseDelta;
                        if (animeDoraDialogueExpireTick > 0) animeDoraDialogueExpireTick += pauseDelta;
                        if (animeDoraTalkNextCheckTick > 0) animeDoraTalkNextCheckTick += pauseDelta;
                        if (animeJourneyWestSpawnTick > 0) animeJourneyWestSpawnTick += pauseDelta;
                        if (animeJourneyWestNextActionTick > 0) animeJourneyWestNextActionTick += pauseDelta;
                        if (comedySlipEndTick > 0) comedySlipEndTick += pauseDelta;
                        if (comedySlipNextCheckTick > 0) comedySlipNextCheckTick += pauseDelta;
                        if (comedySlipSlideNextTick > 0) comedySlipSlideNextTick += pauseDelta;
                        if (comedyFoodPirateSpawnTick > 0) comedyFoodPirateSpawnTick += pauseDelta;
                        if (comedyFoodPirateNextActionTick > 0) comedyFoodPirateNextActionTick += pauseDelta;
                        if (comedyFoodPirateNextEatTick > 0) comedyFoodPirateNextEatTick += pauseDelta;
                        if (comedyFoodPirateNextDodgeFxTick > 0) comedyFoodPirateNextDodgeFxTick += pauseDelta;
                        if (comedyFoodPirateEatAnimEndTick > 0) comedyFoodPirateEatAnimEndTick += pauseDelta;
                        if (comedyCupidPairs != null)
                        {
                            for (int i = 0; i < comedyCupidPairs.Count; i++)
                            {
                                if (comedyCupidPairs[i] != null && comedyCupidPairs[i].endTick > 0)
                                {
                                    comedyCupidPairs[i].endTick += pauseDelta;
                                }
                            }
                        }
                    }
                    preparationPauseLastTick = ticksNow;
                }
                return;
            }
            preparationPauseLastTick = -1;
            if (setStartTick == 0) setStartTick = Find.TickManager.TicksGame;
            UpdateWhosThereEvent();
            UpdateNightOfDeadEvent();
            CleanupBrokenPawnFlyers();
            UpdateAnimeDanceEvent();
            UpdateAnimeDoraTradeEvent();
            UpdateAnimeNpcHintEffects();
            UpdateAnimeJourneyWestEvent();
            UpdateComedyPainSphereEvent();
            UpdateComedyChaosEvents();
            UpdateStoryFoodPirateEvent();
            if (Find.TickManager.TicksGame % 2500 == 0)
            {
                CheckSetTypeSwitch();
            }
            CheckSetTypeEvent();
            if (currentSetType == MiaSetType.Horror)
            {
                if (Find.TickManager.TicksGame % 250 == 0)
                {
                    EnforceHorrorAtmosphere();
                }
                CheckHorrorAnomaly();
            }
        }
        private void CheckSetTypeSwitch()
        {
            if (Find.TickManager.TicksGame - setStartTick >= setDurationTicks)
            {
                AutoSwitchSetType();
            }
        }
        public void AutoSwitchSetType()
        {
            if (Current.Game == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            MiaSetType newType = comp.PickWeightedSetType(currentSetType);
            SwitchSetType(newType, false);
        }
        public void ManualSwitchSetType(MiaSetType targetType)
        {
            if (Current.Game == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            if (comp.TryPaySilver(MiaSettings.setTypeSwitchCost, map))
            {
                SwitchSetType(targetType, true);
            }
            else
            {
                Messages.Message("Mia_SetType_NotEnoughSilver".Translate(MiaSettings.setTypeSwitchCost), MessageTypeDefOf.RejectInput, false);
            }
        }
        private void SwitchSetType(MiaSetType newType, bool manual)
        {
            if (Current.Game == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null) return;
            MiaSetType oldType = currentSetType;
            currentSetType = newType;
            setStartTick = Find.TickManager.TicksGame;
            anomalyFiredInCurrentHorrorSet = false;
            setEventCount = 0; // Reset event count for new set
            nextSetEventCheckTick = -1;
            lastSetEventTick = -1;
            setEventChanceCurrent = 0f;
            var config = comp.GetSetTypeConfig(newType);
            setDurationTicks = Rand.RangeInclusive(config.minDays, config.maxDays) * 60000;
            string label = "Mia_SetType_SwitchLabel".Translate();
            string text = "Mia_SetType_SwitchAuto".Translate(comp.GetSetTypeLabel(newType), map.Parent.Label, comp.GetSetTypeDescription(newType));
            if (manual)
            {
                text = "Mia_SetType_SwitchManual".Translate(comp.GetSetTypeLabel(newType), comp.GetSetTypeDescription(newType));
            }
            Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.NeutralEvent, MapCenterLookTargets());
            if (oldType == MiaSetType.Horror && newType != MiaSetType.Horror)
            {
                ClearHorrorAtmosphere();
            }
        }
        private void EnforceHorrorAtmosphere()
        {
            if (!MiaSettings.enableHorrorWeather) return;
            string targetWeatherName = "Fog";
            if (ModsConfig.AnomalyActive)
            {
                targetWeatherName = "GrayPall";
            }
            if (map.weatherManager.curWeather.defName != targetWeatherName && map.weatherManager.curWeather.defName != "Rain")
            {
                WeatherDef weather = DefDatabase<WeatherDef>.GetNamed(targetWeatherName, false);
                if (weather != null)
                {
                    map.weatherManager.TransitionTo(weather);
                }
            }
        }
        private void ClearHorrorAtmosphere()
        {
            if (!MiaSettings.enableHorrorWeather) return;
            if (IsAnomalyWeatherActive()) return;
            string current = map?.weatherManager?.curWeather?.defName;
            if (current == "Fog" || current == "GrayPall")
            {
                WeatherDef clear = WeatherDefOf.Clear ?? DefDatabase<WeatherDef>.GetNamed("Clear", false);
                if (clear != null)
                {
                    map.weatherManager.TransitionTo(clear);
                }
            }
        }
        private bool IsAnomalyWeatherActive()
        {
            if (!ModsConfig.AnomalyActive) return false;
            WeatherDef current = map?.weatherManager?.curWeather;
            if (current?.modContentPack == null) return false;
            string pid = current.modContentPack.PackageIdPlayerFacing;
            return !pid.NullOrEmpty() && pid.ToLowerInvariant().Contains("anomaly");
        }
        private void CheckHorrorAnomaly()
        {
            if (!ModsConfig.AnomalyActive) return;
            if (anomalyFiredInCurrentHorrorSet) return;
            int ticksNow = Find.TickManager.TicksGame;
            int ticksRemaining = (setStartTick + setDurationTicks) - ticksNow;
            if (ticksRemaining < 120000 && ticksRemaining > 0)
            {
                if (ticksNow % 2500 == 0)
                {
                    float chance = 1f - (ticksRemaining / 120000f);
                    if (Rand.Value < chance)
                    {
                        var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                        if (comp != null)
                        {
                            comp.TryForceAnomalyEvent(map, this);
                        }
                    }
                }
            }
        }
        private void CheckSetTypeEvent()
        {
            if (Current.Game == null) return;
            var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
            if (comp == null || comp.isFuryMode || comp.isCrazyMode) return;

            int ticksNow = Find.TickManager.TicksGame;
            if (nextSetEventCheckTick < 0)
            {
                nextSetEventCheckTick = GetNextDailyCheckTick(ticksNow);
            }
            if (ticksNow < nextSetEventCheckTick) return;
            nextSetEventCheckTick = GetNextDailyCheckTick(ticksNow);

            int maxEvents = GetSetEventMaxCount();
            if (maxEvents > 0 && setEventCount >= maxEvents) return;

            int minDaysBetween = GetSetEventMinDaysBetween();
            bool canTrigger = lastSetEventTick <= 0 || minDaysBetween <= 0
                || ticksNow - lastSetEventTick >= minDaysBetween * 60000;

            // Daily roll with stacking chance: 0% -> 5% -> 10% -> 15% -> 20% (cap)
            float chance = Mathf.Clamp(setEventChanceCurrent, 0f, 0.2f);
            if (canTrigger && Rand.Value <= chance)
            {
                setEventCount++;
                lastSetEventTick = ticksNow;
                setEventChanceCurrent = 0f;

                switch (currentSetType)
                {
                    case MiaSetType.Standard:
                        TriggerStandardEvent();
                        break;
                    case MiaSetType.Action:
                        TriggerActionEvent();
                        break;
                    case MiaSetType.Horror:
                        TriggerHorrorEvent();
                        break;
                    case MiaSetType.Romance:
                        TriggerRomanceEvent();
                        break;
                    case MiaSetType.SciFi:
                        TriggerSciFiEvent();
                        break;
                    case MiaSetType.Anime:
                        TriggerAnimeEvent();
                        break;
                    case MiaSetType.Comedy:
                        TriggerComedyEvent();
                        break;
                }
            }
            else
            {
                setEventChanceCurrent = Mathf.Min(0.20f, chance + 0.05f);
            }
        }

        private int GetSetEventMaxCount()
        {
            switch (currentSetType)
            {
                case MiaSetType.Standard:
                    return 5;
                case MiaSetType.Action:
                    return 2;
                case MiaSetType.Horror:
                    return 1;
                case MiaSetType.Romance:
                    return 3;
                case MiaSetType.SciFi:
                    return 3;
                case MiaSetType.Anime:
                    return 3;
                case MiaSetType.Comedy:
                    return 4;
                default:
                    return 0;
            }
        }

        private int GetSetEventMinDaysBetween()
        {
            switch (currentSetType)
            {
                case MiaSetType.Standard:
                    return 3;
                case MiaSetType.Action:
                    return 5;
                case MiaSetType.Romance:
                    return 3;
                case MiaSetType.SciFi:
                    return 3;
                case MiaSetType.Anime:
                    return 2;
                case MiaSetType.Comedy:
                    return 2;
                case MiaSetType.Horror:
                    return 0;
                default:
                    return 0;
            }
        }
        private static int GetNextDailyCheckTick(int ticksNow)
        {
            int dayStart = (ticksNow / 60000) * 60000;
            int candidate = dayStart + Rand.RangeInclusive(0, 59999);
            if (candidate <= ticksNow)
            {
                candidate = dayStart + 60000 + Rand.RangeInclusive(0, 59999);
            }
            return candidate;
        }
        public void DebugForceSetEvent()
        {
             switch (currentSetType)
             {
                 case MiaSetType.Standard:
                     TriggerStandardEvent();
                     break;
                 case MiaSetType.Action:
                     TriggerActionEvent();
                     break;
                 case MiaSetType.Horror:
                     TriggerHorrorEvent();
                     break;
                case MiaSetType.Romance:
                    TriggerRomanceEvent();
                    break;
                case MiaSetType.SciFi:
                    TriggerSciFiEvent();
                    break;
                case MiaSetType.Anime:
                    TriggerAnimeEvent();
                    break;
                case MiaSetType.Comedy:
                    TriggerComedyEvent();
                    break;
             }
        }
        private void TriggerStandardEvent()
        {
            // Logic to choose between Migration, Gift, Fire Fading, and Harvest Festival
            // Ensure we don't repeat same event immediately if possible
            string[] candidates = { "Standard_Migration", "Standard_Gift", "Standard_FireFading", "Standard_HarvestFestival" };
            string chosen = candidates.RandomElement();
            
            // Retry once if same as last
            if (chosen == lastSetEventName) chosen = candidates.RandomElement();

            if (chosen == "Standard_Migration")
            {
                TriggerStandardMigration();
            }
            else if (chosen == "Standard_FireFading")
            {
                // Fire Fading is special, maybe lower chance? Let's keep it equal for now or 30%
                TriggerStandardFireFading();
            }
            else if (chosen == "Standard_HarvestFestival")
            {
                TriggerStandardHarvestFestival();
            }
            else
            {
                // Gift logic inline or extracted?
                // The original code had gift logic inline. Let's extract it to reuse or keep it here.
                // Reverting to inline gift logic as fallback
                TriggerStandardGift();
            }
        }
        private void TriggerStandardHarvestFestival()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_HarvestFestival");
            if (def == null) return;
            
            int duration = Mathf.RoundToInt(Rand.Range(1.5f, 3.0f) * 60000);
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);

            Find.LetterStack.ReceiveLetter("Mia_Event_Standard_Harvest".Translate(), "Mia_Event_Standard_HarvestDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            lastSetEventName = "Standard_HarvestFestival";
        }

        private void TriggerStandardGift()
        {
            List<ThingDef> gifts = new List<ThingDef> 
            { 
                ThingDefOf.Silver, 
                ThingDefOf.Gold, 
                ThingDefOf.Steel,
                ThingDefOf.Plasteel,
                ThingDefOf.Uranium,
                DefDatabase<ThingDef>.GetNamedSilentFail("Jade"),
                ThingDefOf.Cloth,
                ThingDefOf.WoodLog,
                ThingDefOf.MedicineHerbal
            };
            gifts.RemoveAll(x => x == null);
            var validGifts = gifts.Where(d => MiaRewardWorker.IsItemAllowed(d)).ToList();
            if (validGifts.Count == 0) return;
            ThingDef gift = validGifts.RandomElement();
            int amount = Mathf.RoundToInt(250f / gift.BaseMarketValue * Rand.Range(0.8f, 1.2f));
            amount = Mathf.Max(1, amount);
            Thing t = ThingMaker.MakeThing(gift);
            t.stackCount = amount;
            IntVec3 dropSpot = DropSafetyUtility.GetSafeDropCenter(map);
            DropPodUtility.DropThingsNear(dropSpot, map, new List<Thing> { t });
            Find.LetterStack.ReceiveLetter("Mia_Event_Standard".Translate(), "Mia_Event_StandardDesc".Translate(t.LabelCap), LetterDefOf.PositiveEvent, new LookTargets(t));
            lastSetEventName = "Standard_Gift";
        }
        private void TriggerStandardFireFading()
        {
            var def = IncidentDef.Named("Mia_Incident_FireFading");
            var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            parms.forced = true;
            if (def.Worker.TryExecute(parms))
            {
                lastSetEventName = "Standard_FireFading";
            }
        }
        private void TriggerStandardMigration()
        {
            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("HerdMigration") ?? DefDatabase<IncidentDef>.GetNamedSilentFail("AnimalMigration");
            if (def == null) return;
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            parms.forced = true;
            if (def.Worker.TryExecute(parms))
            {
                Find.LetterStack.ReceiveLetter("Mia_Event_Standard_Migration".Translate(), "Mia_Event_Standard_MigrationDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            }
        }
        private void TriggerActionEvent()
        {
            string[] candidates = { "Action_Training", "Action_Threat", "Action_HighNoon", "Action_NotYet", "Action_ArtExplosion", "Action_BulletTime", "Action_FamilyHero", "Action_OneShot" };
            string chosen = candidates.RandomElement();
            for (int i = 0; i < 3; i++)
            {
                chosen = candidates.RandomElement();
                if (chosen != lastSetEventName) break;
            }
            if (chosen == "Action_Training")
            {
                TriggerTrainingRangeEvent();
                lastSetEventName = "Action_Training";
                return;
            }
            if (chosen == "Action_HighNoon")
            {
                if (TriggerActionHighNoon())
                {
                    lastSetEventName = "Action_HighNoon";
                    return;
                }
                chosen = "Action_Threat";
            }
            if (chosen == "Action_NotYet")
            {
                if (TriggerActionNotYet())
                {
                    lastSetEventName = "Action_NotYet";
                    return;
                }
                chosen = "Action_Threat";
            }
            if (chosen == "Action_ArtExplosion")
            {
                if (TriggerActionArtExplosion())
                {
                    lastSetEventName = "Action_ArtExplosion";
                    return;
                }
                chosen = "Action_Threat";
            }
            if (chosen == "Action_BulletTime")
            {
                if (TriggerActionBulletTime())
                {
                    lastSetEventName = "Action_BulletTime";
                    return;
                }
                chosen = "Action_Threat";
            }
            if (chosen == "Action_FamilyHero")
            {
                if (TriggerActionFamilyHero())
                {
                    lastSetEventName = "Action_FamilyHero";
                    return;
                }
                chosen = "Action_Threat";
            }
            if (chosen == "Action_OneShot")
            {
                if (TriggerActionOneShot())
                {
                    lastSetEventName = "Action_OneShot";
                    return;
                }
                chosen = "Action_Threat";
            }
            if (TriggerActionThreatEvent())
            {
                lastSetEventName = "Action_Threat";
            }
        }
        private IEnumerable<Pawn> AdultsOnly => map.mapPawns.FreeColonists.Where(p => (p.DevelopmentalStage & (DevelopmentalStage.Baby | DevelopmentalStage.Newborn)) == 0);
        private void TriggerTrainingRangeEvent()
        {
            if (map?.mapPawns?.FreeColonists == null || map.mapPawns.FreeColonists.Count == 0) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_TrainingRangeBoost");
            if (def == null) return;
            foreach (var p in AdultsOnly)
            {
                if (p?.health == null) continue;
                var existing = p.health.hediffSet.GetFirstHediffOfDef(def);
                if (existing != null) p.health.RemoveHediff(existing);
                p.health.AddHediff(def);
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_Training".Translate(), "Mia_Event_Action_TrainingDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
        }
        private bool TriggerActionThreatEvent()
        {
            if (map == null) return false;

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatSmall, map);
            parms.forced = true;
            parms.points = Mathf.Max(parms.points * 0.5f, 100f);
            IncidentDef def = IncidentDefOf.RaidEnemy;
            if (Rand.Value < 0.3f) def = IncidentDefOf.ManhunterPack;
            if (def.Worker.TryExecute(parms))
            {
                Find.LetterStack.ReceiveLetter("Mia_Event_Action".Translate(), "Mia_Event_ActionDesc".Translate(), LetterDefOf.ThreatSmall, LookTargets.Invalid);
                return true;
            }
            return false;
        }
        private bool TriggerActionHighNoon()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_HighNoon");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            GameConditionDef conflict = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_NotYet");
            if (conflict != null && map.gameConditionManager.ConditionIsActive(conflict)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_HighNoon".Translate(), "Mia_Event_Action_HighNoonDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerActionNotYet()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_NotYet");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            GameConditionDef conflict = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_HighNoon");
            if (conflict != null && map.gameConditionManager.ConditionIsActive(conflict)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_NotYet".Translate(), "Mia_Event_Action_NotYetDesc".Translate(), LetterDefOf.NegativeEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerActionArtExplosion()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_ArtExplosion");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_ArtExplosion".Translate(), "Mia_Event_Action_ArtExplosionDesc".Translate(), LetterDefOf.NegativeEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerActionBulletTime()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_BulletTime");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_BulletTime".Translate(), "Mia_Event_Action_BulletTimeDesc".Translate(), LetterDefOf.NeutralEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerActionFamilyHero()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_FamilyHero");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 30000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_FamilyHero".Translate(), "Mia_Event_Action_FamilyHeroDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerActionOneShot()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_OneShot");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 15000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Action_OneShot".Translate(), "Mia_Event_Action_OneShotDesc".Translate(), LetterDefOf.ThreatBig, LookTargets.Invalid);
            return true;
        }
        private void TriggerSciFiEvent()
        {
            // Candidates: Threat, Wreck, Terrazine, Psychic Storm, Dyson Eclipse, Obelisk Arrival
            string[] candidates = { "SciFi_Threat", "SciFi_Wreck", "SciFi_Terrazine", "SciFi_PsychicStorm", "SciFi_DysonEclipse", "SciFi_ObeliskArrival" };
            string chosen = candidates.RandomElement();
            
            if (chosen == lastSetEventName) chosen = candidates.RandomElement();

            if (chosen == "SciFi_Wreck")
            {
                TriggerSciFiWreckEvent();
                lastSetEventName = "SciFi_Wreck";
            }
            else if (chosen == "SciFi_Terrazine")
            {
                TriggerSciFiTerrazineEvent();
                lastSetEventName = "SciFi_Terrazine";
            }
            else if (chosen == "SciFi_DysonEclipse")
            {
                if (TriggerSciFiDysonEclipseEvent())
                {
                    lastSetEventName = "SciFi_DysonEclipse";
                }
            }
            else if (chosen == "SciFi_ObeliskArrival")
            {
                if (TriggerSciFiObeliskArrivalEvent())
                {
                    lastSetEventName = "SciFi_ObeliskArrival";
                }
            }
            else if (chosen == "SciFi_PsychicStorm")
            {
                if (TriggerSciFiPsychicStormEvent())
                {
                    lastSetEventName = "SciFi_PsychicStorm";
                }
            }
            else
            {
                TriggerSciFiThreatEvent();
                lastSetEventName = "SciFi_Threat";
            }
        }

        private void TriggerSciFiTerrazineEvent()
        {
            var def = IncidentDef.Named("Mia_Incident_TerrazineEruption");
            var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            parms.forced = true;
            if (def.Worker.TryExecute(parms))
            {
                Find.LetterStack.ReceiveLetter("Mia_Event_SciFi_Terrazine".Translate(), "Mia_Event_SciFi_TerrazineDesc".Translate(), LetterDefOf.ThreatSmall, MapCenterLookTargets());
            }
        }

        private bool TriggerSciFiDysonEclipseEvent()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_DysonEclipse");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = Mathf.RoundToInt(Rand.Range(0.8f, 1.6f) * 60000);
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);

            Find.LetterStack.ReceiveLetter(
                "Mia_Event_SciFi_DysonEclipse".Translate(),
                "Mia_Event_SciFi_DysonEclipseDesc".Translate(),
                LetterDefOf.NeutralEvent,
                LookTargets.Invalid);
            return true;
        }

        private bool TriggerSciFiObeliskArrivalEvent()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_ObeliskArrival");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 3 * 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            return true;
        }

        private void TriggerSciFiThreatEvent()
        {
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatSmall, map);
            parms.forced = true;
            parms.faction = Faction.OfMechanoids;
            if (parms.faction == null) return;
            IncidentDef def = IncidentDefOf.RaidEnemy;
            if (def.Worker.TryExecute(parms))
            {
                Find.LetterStack.ReceiveLetter("Mia_Event_SciFi_Threat".Translate(), "Mia_Event_SciFi_ThreatDesc".Translate(), LetterDefOf.ThreatSmall, LookTargets.Invalid);
            }
        }
        private void TriggerSciFiWreckEvent()
        {
            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("ShipChunkDrop");
            if (def != null)
            {
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
                parms.forced = true;
                def.Worker.TryExecute(parms);
            }
            HediffDef boost = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_SciFiResearchBoost");
            if (boost != null && map?.mapPawns?.FreeColonists != null)
            {
                foreach (var p in AdultsOnly)
                {
                    if (p?.health == null) continue;
                    var existing = p.health.hediffSet.GetFirstHediffOfDef(boost);
                    if (existing != null) p.health.RemoveHediff(existing);
                    p.health.AddHediff(boost);
                }
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_SciFi_Wreck".Translate(), "Mia_Event_SciFi_WreckDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
        }
        private bool TriggerSciFiPsychicStormEvent()
        {
            if (map == null) return false;
            var pawns = map.mapPawns?.AllPawnsSpawned
                .Where(p => (p.IsColonist || p.IsSlaveOfColony) && (p.DevelopmentalStage & (DevelopmentalStage.Baby | DevelopmentalStage.Newborn)) == 0)
                .ToList();
            if (pawns == null || pawns.Count == 0) return false;
            HediffDef boost = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_PsychicStormBoost");
            HediffDef shock = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_PsychicStormShock");
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p?.health == null) continue;
                if (boost != null)
                {
                    var existing = p.health.hediffSet.GetFirstHediffOfDef(boost);
                    if (existing != null) p.health.RemoveHediff(existing);
                    p.health.AddHediff(boost);
                }
                if (shock != null)
                {
                    float sensitivity = p.GetStatValue(StatDefOf.PsychicSensitivity);
                    if (sensitivity < 1f)
                    {
                        var existingShock = p.health.hediffSet.GetFirstHediffOfDef(shock);
                        if (existingShock != null) p.health.RemoveHediff(existingShock);
                        p.health.AddHediff(shock);
                    }
                }
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_SciFi_PsychicStorm".Translate(), "Mia_Event_SciFi_PsychicStormDesc".Translate(), LetterDefOf.NegativeEvent, LookTargets.Invalid);
            return true;
        }
        private void TriggerAnimeEvent()
        {
            var candidates = new List<string> { "Anime_DoraCat", "Anime_LettuceRaid", "Anime_GreenLightDance", "Anime_FoodPirate", "Anime_JourneyWest" };
            if (!lastSetEventName.NullOrEmpty())
            {
                candidates.Remove(lastSetEventName);
                if (candidates.Count == 0)
                {
                    candidates.Add("Anime_DoraCat");
                    candidates.Add("Anime_LettuceRaid");
                    candidates.Add("Anime_GreenLightDance");
                    candidates.Add("Anime_FoodPirate");
                    candidates.Add("Anime_JourneyWest");
                }
            }
            while (candidates.Count > 0)
            {
                string chosen = candidates.RandomElement();
                bool success = false;
                if (chosen == "Anime_DoraCat")
                {
                    success = TriggerAnimeDoraCatEvent();
                }
                else if (chosen == "Anime_LettuceRaid")
                {
                    success = TriggerAnimeLettuceRaidEvent();
                }
                else if (chosen == "Anime_GreenLightDance")
                {
                    success = TriggerAnimeGreenLightDanceEvent();
                }
                else if (chosen == "Anime_FoodPirate")
                {
                    success = TriggerStoryFoodPirateEvent();
                }
                else if (chosen == "Anime_JourneyWest")
                {
                    success = TriggerAnimeJourneyWestEvent();
                }
                if (success)
                {
                    lastSetEventName = chosen;
                    return;
                }
                candidates.Remove(chosen);
            }
        }
        private bool TriggerAnimeDoraCatEvent()
        {
            if (map == null) return false;
            if (animeDoraPendingDialogue && animeDoraCatPawn != null && !animeDoraCatPawn.Destroyed && !animeDoraCatPawn.Dead && animeDoraCatPawn.Map == map)
            {
                return false;
            }
            PawnKindDef catKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Mia_Anime_BlueTradeCat");
            if (catKind == null)
            {
                catKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Cat");
            }
            if (catKind == null) return false;
            if (!TryFindAnimeVisitorSpawnCell(out IntVec3 cell))
            {
                return false;
            }
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: catKind,
                faction: null,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false
            );
            Pawn catPawn = PawnGenerator.GeneratePawn(req);
            if (catPawn == null) return false;
            catPawn.Name = new NameSingle("Mia_Anime_Trade_CatName".Translate().Resolve());
            GenSpawn.Spawn(catPawn, cell, map);
            TryMoveAnimeVisitorTowardColony(catPawn);
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            ShowAnimeHintQuestion(catPawn);
            animeDoraCatPawn = catPawn;
            animeDoraTalkerPawn = null;
            animeDoraPendingDialogue = true;
            animeDoraDialogueExpireTick = ticksNow + AnimeDoraDialogueTimeoutTicks;
            animeDoraTalkNextCheckTick = -1;

            ChoiceLetter_MiaAnimeCatTrade letter = new ChoiceLetter_MiaAnimeCatTrade
            {
                ID = MiaLetterIdUtility.GetNextRuntimeLetterId(),
                def = LetterDefOf.NeutralEvent,
                Label = "Mia_Event_Anime_Dora".Translate(),
                title = "Mia_Event_Anime_Dora".Translate(),
                Text = "Mia_Event_Anime_DoraDesc".Translate(catPawn.LabelShort),
                lookTargets = new LookTargets(catPawn),
                relatedFaction = catPawn.Faction != null && !catPawn.Faction.IsPlayer ? catPawn.Faction : null,
                map = map,
                catPawn = catPawn
            };
            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }
        private bool TriggerAnimeLettuceRaidEvent()
        {
            IncidentDef def = DefDatabase<IncidentDef>.GetNamedSilentFail("Mia_Incident_AnimeLettuceRaid");
            if (def == null) return false;
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            parms.forced = true;
            if (!def.Worker.TryExecute(parms))
            {
                return false;
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_Anime_LettuceRaid".Translate(), "Mia_Event_Anime_LettuceRaidDesc".Translate(), LetterDefOf.ThreatBig, LookTargets.Invalid);
            return true;
        }
        private void ShowAnimeHintQuestion(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.MapHeld == null) return;
            int pawnId = pawn.thingIDNumber;
            if (animeNpcHintMoteByPawnId.TryGetValue(pawnId, out Mote_PulsingEmoji existingMote))
            {
                if (existingMote != null && !existingMote.Destroyed)
                {
                    existingMote.AttachTo(pawn, Vector3.zero);
                    return;
                }
                animeNpcHintMoteByPawnId.Remove(pawnId);
            }
            ThingDef moteDef = DefDatabase<ThingDef>.GetNamedSilentFail(AnimeQuestionMoteDefName);
            if (moteDef == null) return;
            Mote mote = MoteMaker.MakeStaticMote(pawn.TrueCenter(), pawn.MapHeld, moteDef);
            if (mote is Mote_PulsingEmoji pulsingEmoji)
            {
                pulsingEmoji.AttachTo(pawn, Vector3.zero);
                animeNpcHintMoteByPawnId[pawnId] = pulsingEmoji;
            }
        }
        private void UpdateAnimeNpcHintEffects()
        {
            if (map?.mapPawns?.AllPawnsSpawned == null) return;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (animeNpcNextHintTick > ticksNow) return;

            animeNpcNextHintTick = ticksNow + AnimeNpcHintIntervalTicks;
            HashSet<int> activeNpcIds = new HashSet<int>();
            for (int i = 0; i < map.mapPawns.AllPawnsSpawned.Count; i++)
            {
                Pawn pawn = map.mapPawns.AllPawnsSpawned[i];
                if (pawn == null || pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;
                if (!AnimeSetUtility.IsAnimeInteractionNpc(pawn)) continue;
                activeNpcIds.Add(pawn.thingIDNumber);
                ShowAnimeHintQuestion(pawn);
            }

            if (animeNpcHintMoteByPawnId.Count > 0)
            {
                List<int> stalePawnIds = null;
                foreach (KeyValuePair<int, Mote_PulsingEmoji> kv in animeNpcHintMoteByPawnId)
                {
                    bool moteInvalid = kv.Value == null || kv.Value.Destroyed;
                    bool npcMissing = !activeNpcIds.Contains(kv.Key);
                    if (moteInvalid || npcMissing)
                    {
                        if (!moteInvalid && kv.Value != null && !kv.Value.Destroyed)
                        {
                            kv.Value.Destroy(DestroyMode.Vanish);
                        }
                        stalePawnIds ??= new List<int>();
                        stalePawnIds.Add(kv.Key);
                    }
                }
                if (stalePawnIds != null)
                {
                    for (int i = 0; i < stalePawnIds.Count; i++)
                    {
                        animeNpcHintMoteByPawnId.Remove(stalePawnIds[i]);
                    }
                }
            }
        }
        private bool TriggerAnimeJourneyWestEvent()
        {
            if (map == null) return false;
            if (animeJourneyWestPawns == null)
            {
                animeJourneyWestPawns = new List<Pawn>();
            }
            else
            {
                animeJourneyWestPawns.RemoveAll(p => p == null || p.Destroyed || p.Map != map);
            }
            if (animeJourneyWestPawns.Count > 0) return false;
            if (!TryFindEastEdgeCell(out IntVec3 eastCell)) return false;
            if (!TryFindWestEdgeCell(out IntVec3 westCell)) return false;

            Pawn monk = GenerateAnimeJourneyMonkPawn();
            Pawn monkey = GenerateAnimeJourneyAnimalPawn(new[] { "Monkey", "Baboon" }, "Mia_Event_Anime_JourneyWest_MonkeyName");
            Pawn horse = GenerateAnimeJourneyAnimalPawn(new[] { "Horse" }, "Mia_Event_Anime_JourneyWest_HorseName", forceWhite: true);
            Pawn pig = GenerateAnimeJourneyAnimalPawn(new[] { "Pig", "Boar" }, "Mia_Event_Anime_JourneyWest_PigName");
            Pawn turtle = GenerateAnimeJourneyAnimalPawn(new[] { "Tortoise", "Turtle" }, "Mia_Event_Anime_JourneyWest_TurtleName");
            List<Pawn> party = new List<Pawn> { monk, monkey, horse, pig, turtle };
            if (party.Any(p => p == null))
            {
                for (int i = 0; i < party.Count; i++)
                {
                    Pawn pawn = party[i];
                    if (pawn != null && !pawn.Destroyed)
                    {
                        pawn.Destroy(DestroyMode.Vanish);
                    }
                }
                return false;
            }

            HashSet<IntVec3> usedCells = new HashSet<IntVec3>();
            for (int i = 0; i < party.Count; i++)
            {
                Pawn pawn = party[i];
                if (!TryFindJourneyWestSpawnCell(eastCell, usedCells, out IntVec3 spawnCell))
                {
                    for (int j = 0; j < party.Count; j++)
                    {
                        Pawn created = party[j];
                        if (created == null || created.Destroyed) continue;
                        if (created.Corpse != null && !created.Corpse.Destroyed)
                        {
                            created.Corpse.Destroy(DestroyMode.Vanish);
                        }
                        created.Destroy(DestroyMode.Vanish);
                    }
                    return false;
                }

                GenSpawn.Spawn(pawn, spawnCell, map);
                usedCells.Add(spawnCell);
            }

            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            animeJourneyWestPawns = party;
            animeJourneyWestLeaderPawn = monkey ?? monk ?? animeJourneyWestPawns.FirstOrDefault();
            animeJourneyWestTargetCell = westCell;
            animeJourneyWestSpawnTick = ticksNow;
            animeJourneyWestNextActionTick = ticksNow;
            for (int i = 0; i < animeJourneyWestPawns.Count; i++)
            {
                Pawn pawn = animeJourneyWestPawns[i];
                MaintainAnimeJourneyWestPassive(pawn);
                IntVec3 moveTarget = ResolveAnimeJourneyWestMoveTarget(pawn, animeJourneyWestLeaderPawn);
                MoveAnimeJourneyWestPawnToward(pawn, moveTarget, LocomotionUrgency.Sprint);
            }

            Find.LetterStack.ReceiveLetter(
                "Mia_Event_Anime_JourneyWest".Translate(),
                "Mia_Event_Anime_JourneyWestDesc".Translate(),
                LetterDefOf.NeutralEvent,
                new LookTargets(monk ?? animeJourneyWestPawns[0]));
            return true;
        }
        private void UpdateAnimeJourneyWestEvent()
        {
            if (animeJourneyWestPawns == null || animeJourneyWestPawns.Count == 0) return;
            animeJourneyWestPawns.RemoveAll(p => p == null || p.Destroyed || p.Map != map);
            if (animeJourneyWestPawns.Count == 0)
            {
                ResetAnimeJourneyWestState();
                return;
            }

            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (animeJourneyWestSpawnTick > 0 && ticksNow - animeJourneyWestSpawnTick > AnimeJourneyWestMaxDurationTicks)
            {
                for (int i = 0; i < animeJourneyWestPawns.Count; i++)
                {
                    Pawn pawn = animeJourneyWestPawns[i];
                    if (pawn == null || pawn.Destroyed) continue;
                    if (pawn.Corpse != null && !pawn.Corpse.Destroyed)
                    {
                        pawn.Corpse.Destroy(DestroyMode.Vanish);
                    }
                    pawn.Destroy(DestroyMode.Vanish);
                }
                ResetAnimeJourneyWestState();
                return;
            }

            if (animeJourneyWestNextActionTick > ticksNow) return;
            animeJourneyWestNextActionTick = ticksNow + AnimeJourneyWestActionIntervalTicks;

            if (!animeJourneyWestTargetCell.IsValid || !animeJourneyWestTargetCell.InBounds(map) || animeJourneyWestTargetCell.x > 2)
            {
                if (!TryFindWestEdgeCell(out animeJourneyWestTargetCell))
                {
                    animeJourneyWestTargetCell = new IntVec3(0, 0, map.Center.z);
                }
            }

            Pawn leader = ResolveAnimeJourneyWestLeader();
            for (int i = animeJourneyWestPawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = animeJourneyWestPawns[i];
                if (pawn == null || pawn.Destroyed || pawn.Map != map)
                {
                    if (pawn == animeJourneyWestLeaderPawn)
                    {
                        animeJourneyWestLeaderPawn = null;
                        leader = null;
                    }
                    animeJourneyWestPawns.RemoveAt(i);
                    continue;
                }
                if (pawn.Dead)
                {
                    if (pawn.Corpse != null && !pawn.Corpse.Destroyed)
                    {
                        pawn.Corpse.Destroy(DestroyMode.Vanish);
                    }
                    pawn.Destroy(DestroyMode.Vanish);
                    if (pawn == animeJourneyWestLeaderPawn)
                    {
                        animeJourneyWestLeaderPawn = null;
                        leader = null;
                    }
                    animeJourneyWestPawns.RemoveAt(i);
                    continue;
                }

                if (pawn.Position.InHorDistOf(animeJourneyWestTargetCell, 1.2f) || (pawn.Position.OnEdge(map) && pawn.Position.x <= 1))
                {
                    pawn.Destroy(DestroyMode.Vanish);
                    if (pawn == animeJourneyWestLeaderPawn)
                    {
                        animeJourneyWestLeaderPawn = null;
                        leader = null;
                    }
                    animeJourneyWestPawns.RemoveAt(i);
                    continue;
                }

                MaintainAnimeJourneyWestPassive(pawn);
                if (leader == null || leader.Destroyed || leader.Dead || leader.Map != map || !animeJourneyWestPawns.Contains(leader))
                {
                    leader = ResolveAnimeJourneyWestLeader();
                }
                IntVec3 moveTarget = ResolveAnimeJourneyWestMoveTarget(pawn, leader);
                if (leader != null && pawn != leader && pawn.Position.InHorDistOf(moveTarget, 1.2f))
                {
                    continue;
                }
                MoveAnimeJourneyWestPawnToward(pawn, moveTarget, LocomotionUrgency.Sprint);
            }

            if (animeJourneyWestPawns.Count == 0)
            {
                ResetAnimeJourneyWestState();
            }
        }
        private void MaintainAnimeJourneyWestPassive(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;
            JobDef jobDef = pawn.CurJobDef;
            if (jobDef == JobDefOf.AttackMelee || jobDef == JobDefOf.AttackStatic)
            {
                pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);
            }
            if (pawn.mindState != null)
            {
                pawn.mindState.enemyTarget = null;
                pawn.mindState.meleeThreat = null;
            }
        }
        private void MoveAnimeJourneyWestPawnToward(Pawn pawn, IntVec3 targetCell, LocomotionUrgency urgency)
        {
            if (pawn == null || pawn.Destroyed || !pawn.Spawned || map == null) return;
            if (!targetCell.IsValid || !targetCell.InBounds(map)) return;

            OpenDoorsNearCell(pawn.Position, pawn);
            Job currentJob = pawn.CurJob;
            bool needsNewJob = currentJob == null
                || currentJob.def != JobDefOf.Goto
                || !currentJob.targetA.IsValid
                || currentJob.targetA.Cell != targetCell;
            if (!needsNewJob && pawn.pather?.MovingNow == true) return;

            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, targetCell);
            gotoJob.expiryInterval = 300;
            gotoJob.locomotionUrgency = urgency;
            pawn.jobs?.TryTakeOrderedJob(gotoJob, JobTag.Misc);
        }
        private Pawn ResolveAnimeJourneyWestLeader()
        {
            if (animeJourneyWestPawns == null || animeJourneyWestPawns.Count == 0)
            {
                animeJourneyWestLeaderPawn = null;
                return null;
            }
            if (animeJourneyWestLeaderPawn != null &&
                !animeJourneyWestLeaderPawn.Destroyed &&
                !animeJourneyWestLeaderPawn.Dead &&
                animeJourneyWestLeaderPawn.Map == map &&
                animeJourneyWestPawns.Contains(animeJourneyWestLeaderPawn))
            {
                return animeJourneyWestLeaderPawn;
            }

            string leaderName = "Mia_Event_Anime_JourneyWest_MonkeyName".Translate().Resolve();
            if (!leaderName.NullOrEmpty())
            {
                Pawn namedLeader = animeJourneyWestPawns.FirstOrDefault(p =>
                    p != null &&
                    !p.Destroyed &&
                    !p.Dead &&
                    p.Map == map &&
                    p.Name != null &&
                    p.Name.ToStringShort == leaderName);
                if (namedLeader != null)
                {
                    animeJourneyWestLeaderPawn = namedLeader;
                    return animeJourneyWestLeaderPawn;
                }
            }

            animeJourneyWestLeaderPawn = animeJourneyWestPawns.FirstOrDefault(p =>
                p != null &&
                !p.Destroyed &&
                !p.Dead &&
                p.Map == map);
            return animeJourneyWestLeaderPawn;
        }
        private IntVec3 ResolveAnimeJourneyWestMoveTarget(Pawn pawn, Pawn leader)
        {
            if (pawn == null || map == null)
            {
                return animeJourneyWestTargetCell;
            }
            if (leader == null || leader == pawn || leader.Destroyed || leader.Dead || !leader.Spawned || leader.Map != map)
            {
                return animeJourneyWestTargetCell;
            }

            IntVec3 leaderCell = leader.Position;
            if (!leaderCell.IsValid || !leaderCell.InBounds(map))
            {
                return animeJourneyWestTargetCell;
            }

            IntVec3 offset = AnimeJourneyWestFollowOffsets[Mathf.Abs(pawn.thingIDNumber) % AnimeJourneyWestFollowOffsets.Length];
            IntVec3 followCell = leaderCell + offset;
            if (followCell.InBounds(map) && followCell.Standable(map))
            {
                return followCell;
            }
            if (leaderCell.Standable(map))
            {
                return leaderCell;
            }
            return animeJourneyWestTargetCell;
        }
        private static void ForceJourneyWestMonkGenieXenotype(Pawn monk)
        {
            if (monk == null || monk.Destroyed || !ModsConfig.BiotechActive) return;
            if (monk.genes == null) return;

            XenotypeDef xenotype = DefDatabase<XenotypeDef>.GetNamedSilentFail("Genie");
            if (xenotype == null)
            {
                xenotype = DefDatabase<XenotypeDef>.AllDefsListForReading.FirstOrDefault(x =>
                    x != null &&
                    !x.label.NullOrEmpty() &&
                    (x.label.Equals("智灵种", StringComparison.OrdinalIgnoreCase) || x.label.Equals("Genie", StringComparison.OrdinalIgnoreCase)));
            }
            if (xenotype == null) return;

            try
            {
                monk.genes.SetXenotype(xenotype);
            }
            catch
            {
            }
        }
        public bool IsAnimeJourneyWestPawn(Pawn pawn)
        {
            return pawn != null && animeJourneyWestPawns != null && animeJourneyWestPawns.Contains(pawn);
        }
        public static bool IsJourneyWestPawnActive(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead) return false;
            Map map = pawn.MapHeld;
            if (map == null) return false;
            MapComponent_MiaSetType comp = map.GetComponent<MapComponent_MiaSetType>();
            return comp != null && comp.IsAnimeJourneyWestPawn(pawn);
        }
        private void ResetAnimeJourneyWestState()
        {
            if (animeJourneyWestPawns == null)
            {
                animeJourneyWestPawns = new List<Pawn>();
            }
            else
            {
                animeJourneyWestPawns.Clear();
            }
            animeJourneyWestLeaderPawn = null;
            animeJourneyWestTargetCell = IntVec3.Invalid;
            animeJourneyWestSpawnTick = -1;
            animeJourneyWestNextActionTick = -1;
        }
        private bool TryFindJourneyWestSpawnCell(IntVec3 eastCell, HashSet<IntVec3> usedCells, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;

            int minX = Mathf.Max(0, map.Size.x - 8);
            if (CellFinder.TryFindRandomCellNear(
                    eastCell,
                    map,
                    8,
                    c => c.Standable(map)
                        && !c.Fogged(map)
                        && c.x >= minX
                        && (usedCells == null || !usedCells.Contains(c))
                        && !c.GetThingList(map).Any(t => t is Pawn),
                    out cell))
            {
                return true;
            }

            if (eastCell.IsValid
                && eastCell.InBounds(map)
                && eastCell.Standable(map)
                && !eastCell.Fogged(map)
                && (usedCells == null || !usedCells.Contains(eastCell))
                && !eastCell.GetThingList(map).Any(t => t is Pawn))
            {
                cell = eastCell;
                return true;
            }
            return false;
        }
        private bool TryFindEastEdgeCell(out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;

            int eastX = map.Size.x - 1;
            if (CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map) && c.x >= eastX, map, 0f, out cell))
            {
                return true;
            }
            int nearEastX = Mathf.Max(0, eastX - 1);
            if (CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map) && c.x >= nearEastX, map, 0f, out cell))
            {
                return true;
            }
            return CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out cell);
        }
        private bool TryFindWestEdgeCell(out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;

            if (CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map) && c.x <= 0, map, 0f, out cell))
            {
                return true;
            }
            if (CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map) && c.x <= 1, map, 0f, out cell))
            {
                return true;
            }
            return CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out cell);
        }
        private Pawn GenerateAnimeJourneyMonkPawn()
        {
            PawnKindDef monkKind = FindFirstPawnKindDef("Villager", "SpaceRefugee", "Colonist");
            if (monkKind == null) return null;

            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: monkKind,
                faction: null,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false);
            Pawn monk = PawnGenerator.GeneratePawn(req);
            if (monk == null) return null;

            monk.Name = new NameSingle("Mia_Event_Anime_JourneyWest_MonkName".Translate().Resolve());
            ForceJourneyWestMonkGenieXenotype(monk);
            monk.equipment?.DestroyAllEquipment();
            if (monk.story != null)
            {
                HairDef bald = DefDatabase<HairDef>.GetNamedSilentFail("Bald");
                if (bald != null)
                {
                    monk.story.hairDef = bald;
                }
                monk.Drawer?.renderer?.SetAllGraphicsDirty();
            }
            return monk;
        }
        private Pawn GenerateAnimeJourneyAnimalPawn(string[] preferredPawnKinds, string pawnNameKey, bool forceWhite = false)
        {
            PawnKindDef kind = FindFirstPawnKindDef(preferredPawnKinds);
            if (kind == null) return null;

            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: kind,
                faction: null,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false);
            Pawn pawn = PawnGenerator.GeneratePawn(req);
            if (pawn == null) return null;

            pawn.Name = new NameSingle(pawnNameKey.Translate().Resolve());
            pawn.equipment?.DestroyAllEquipment();
            if (forceWhite)
            {
                ApplyJourneyWestWhiteHorseAppearance(pawn);
            }
            return pawn;
        }
        private void ApplyJourneyWestWhiteHorseAppearance(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;

            if (pawn.story != null)
            {
                pawn.story.skinColorOverride = Color.white;
            }

            pawn.SetColor(Color.white, reportFailure: false);
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }
        private static PawnKindDef FindFirstPawnKindDef(params string[] defNames)
        {
            if (defNames == null || defNames.Length == 0) return null;
            for (int i = 0; i < defNames.Length; i++)
            {
                string defName = defNames[i];
                if (defName.NullOrEmpty()) continue;
                PawnKindDef found = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
        private bool TryFindAnimeVisitorSpawnCell(out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;

            if (CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out cell))
            {
                return true;
            }

            if (TryFindAnimeVisitorApproachCell(out cell))
            {
                return true;
            }

            return CellFinder.TryFindRandomCell(map, c => c.Standable(map) && !c.Fogged(map), out cell);
        }
        private bool TryFindAnimeVisitorApproachCell(out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null) return false;

            IntVec3 anchor = GetAnimeVisitorAnchorCell();
            if (!anchor.IsValid || !anchor.InBounds(map))
            {
                return false;
            }

            if (CellFinder.TryFindRandomCellNear(anchor, map, 12, c => c.Standable(map) && !c.Fogged(map), out cell))
            {
                return true;
            }
            if (anchor.Standable(map) && !anchor.Fogged(map))
            {
                cell = anchor;
                return true;
            }

            return false;
        }
        private void TryMoveAnimeVisitorTowardColony(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map != map) return;
            if (!TryFindAnimeVisitorApproachCell(out IntVec3 targetCell)) return;
            if (!targetCell.IsValid || !targetCell.InBounds(map)) return;
            if (!pawn.CanReach(targetCell, PathEndMode.OnCell, Danger.Deadly)) return;

            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, targetCell);
            gotoJob.expiryInterval = 1200;
            gotoJob.locomotionUrgency = LocomotionUrgency.Jog;
            gotoJob.checkOverrideOnExpire = true;
            pawn.jobs?.TryTakeOrderedJob(gotoJob, JobTag.Misc);
        }
        private IntVec3 GetAnimeVisitorAnchorCell()
        {
            if (map == null) return IntVec3.Invalid;

            List<Pawn> colonists = map.mapPawns?.FreeColonistsSpawned;
            if (colonists != null && colonists.Count > 0)
            {
                int sumX = 0;
                int sumZ = 0;
                int count = 0;
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn pawn = colonists[i];
                    if (pawn == null || !pawn.Spawned || pawn.Map != map) continue;
                    sumX += pawn.Position.x;
                    sumZ += pawn.Position.z;
                    count++;
                }

                if (count > 0)
                {
                    IntVec3 average = new IntVec3(
                        Mathf.RoundToInt(sumX / (float)count),
                        0,
                        Mathf.RoundToInt(sumZ / (float)count));
                    if (average.InBounds(map))
                    {
                        return average;
                    }
                }
            }

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
            if (dropSpot.IsValid && dropSpot.InBounds(map))
            {
                return dropSpot;
            }

            return map.Center;
        }
        private bool TriggerAnimeGreenLightDanceEvent()
        {
            if (map == null) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (animeDancePendingDialogue && (animeDanceRabbitPawn == null || animeDanceRabbitPawn.Destroyed || animeDanceRabbitPawn.Dead || animeDanceRabbitPawn.Map != map))
            {
                animeDancePendingDialogue = false;
                animeDanceRabbitPawn = null;
            }
            if (animeDancePendingDialogue) return false;
            if (animeDanceEndTick > ticksNow) return false;

            PawnKindDef rabbitKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Mia_Anime_GreenLegendRabbit")
                ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("Hare")
                ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("Rabbit");
            if (rabbitKind == null) return false;
            if (!TryFindAnimeVisitorSpawnCell(out IntVec3 cell))
            {
                return false;
            }

            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: rabbitKind,
                faction: null,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false
            );
            Pawn rabbit = PawnGenerator.GeneratePawn(req);
            if (rabbit == null) return false;

            rabbit.Name = new NameSingle("Mia_Event_Anime_GreenLightDance_RabbitName".Translate());
            GenSpawn.Spawn(rabbit, cell, map);
            TryMoveAnimeVisitorTowardColony(rabbit);
            ShowAnimeHintQuestion(rabbit);
            animeDanceRabbitPawn = rabbit;
            animeDanceTalkerPawn = null;
            animeDancePendingDialogue = true;
            animeDanceDialogueExpireTick = ticksNow + AnimeDanceDialogueTimeoutTicks;
            animeDanceTalkNextCheckTick = -1;
            animeDanceEndTick = -1;
            animeDanceNextPulseTick = -1;

            ChoiceLetter_MiaAnimeDanceParty letter = new ChoiceLetter_MiaAnimeDanceParty
            {
                ID = MiaLetterIdUtility.GetNextRuntimeLetterId(),
                def = LetterDefOf.NeutralEvent,
                Label = "Mia_Event_Anime_GreenLightDance".Translate(),
                title = "Mia_Event_Anime_GreenLightDance".Translate(),
                Text = "Mia_Event_Anime_GreenLightDanceDesc".Translate(),
                lookTargets = new LookTargets(rabbit),
                relatedFaction = rabbit.Faction != null && !rabbit.Faction.IsPlayer ? rabbit.Faction : null,
                map = map,
                rabbitPawn = rabbit
            };
            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }
        public bool CanStartAnimeGreenLightDance(Pawn rabbitPawn, out string failReason)
        {
            if (map == null || rabbitPawn == null || rabbitPawn.Destroyed || rabbitPawn.Dead || !rabbitPawn.Spawned || rabbitPawn.Map != map)
            {
                failReason = "Mia_Event_Anime_GreenLightDance_Unavailable".Translate();
                return false;
            }
            if (!animeDancePendingDialogue || animeDanceRabbitPawn != rabbitPawn)
            {
                failReason = "Mia_Event_Anime_GreenLightDance_Unavailable".Translate();
                return false;
            }
            if (animeDanceEndTick > (Find.TickManager?.TicksGame ?? 0))
            {
                failReason = "Mia_Event_Anime_GreenLightDance_AlreadyStarted".Translate();
                return false;
            }
            failReason = null;
            return true;
        }
        public bool CanQueueAnimeGreenLightDanceTalk(Pawn rabbitPawn, Pawn preferredTalker, out string failReason)
        {
            if (!CanStartAnimeGreenLightDance(rabbitPawn, out failReason))
            {
                return false;
            }

            if (animeDanceTalkerPawn != null &&
                !animeDanceTalkerPawn.Destroyed &&
                !animeDanceTalkerPawn.Dead &&
                animeDanceTalkerPawn.Spawned &&
                animeDanceTalkerPawn.Map == map)
            {
                failReason = "Mia_Event_Anime_GreenLightDance_TalkInProgress".Translate();
                return false;
            }

            Pawn talker = ResolveAnimeDanceTalker(rabbitPawn, preferredTalker);
            if (talker == null)
            {
                failReason = "Mia_Event_Anime_GreenLightDance_NoTalker".Translate();
                return false;
            }

            if (!talker.CanReach(rabbitPawn, PathEndMode.Touch, Danger.Deadly))
            {
                failReason = "NoPath".Translate().CapitalizeFirst();
                return false;
            }

            failReason = null;
            return true;
        }
        public bool TryQueueAnimeGreenLightDanceTalk(Pawn rabbitPawn, Pawn preferredTalker = null, bool showMessage = false)
        {
            if (!CanQueueAnimeGreenLightDanceTalk(rabbitPawn, preferredTalker, out string failReason))
            {
                if (showMessage && !failReason.NullOrEmpty())
                {
                    Messages.Message(failReason, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            Pawn talker = ResolveAnimeDanceTalker(rabbitPawn, preferredTalker);
            if (talker == null)
            {
                if (showMessage)
                {
                    Messages.Message("Mia_Event_Anime_GreenLightDance_NoTalker".Translate(), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            if (!IssueAnimeDanceTalkJob(talker, rabbitPawn))
            {
                if (showMessage)
                {
                    Messages.Message("NoPath".Translate().CapitalizeFirst(), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            animeDanceTalkerPawn = talker;
            animeDanceTalkNextCheckTick = Find.TickManager?.TicksGame ?? 0;
            if (showMessage)
            {
                Messages.Message("Mia_Event_Anime_GreenLightDance_TalkQueued".Translate(talker.LabelShort, rabbitPawn.LabelShort), talker, MessageTypeDefOf.NeutralEvent, false);
            }
            return true;
        }
        public bool TryStartAnimeGreenLightDance(Pawn rabbitPawn, Pawn talkerPawn = null)
        {
            if (!CanStartAnimeGreenLightDance(rabbitPawn, out _))
            {
                return false;
            }
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            animeDancePendingDialogue = false;
            animeDanceTalkerPawn = null;
            animeDanceDialogueExpireTick = -1;
            animeDanceTalkNextCheckTick = -1;
            animeDanceEndTick = ticksNow + AnimeDanceDurationTicks;
            animeDanceNextPulseTick = ticksNow;
            if (animeDanceRabbitPawn == null || animeDanceRabbitPawn.Destroyed)
            {
                animeDanceRabbitPawn = rabbitPawn;
            }

            Messages.Message("Mia_Event_Anime_GreenLightDance_StartLine".Translate(), rabbitPawn, MessageTypeDefOf.PositiveEvent, false);
            ShowAnimeDanceStartPopup(talkerPawn ?? rabbitPawn);
            StartAnimeDanceMusic();
            return true;
        }
        private Pawn ResolveAnimeDanceTalker(Pawn rabbitPawn, Pawn preferredTalker = null)
        {
            if (IsAnimeDanceTalkerValid(preferredTalker, rabbitPawn))
            {
                return preferredTalker;
            }
            if (map?.mapPawns?.FreeColonistsSpawned == null)
            {
                return null;
            }

            return map.mapPawns.FreeColonistsSpawned
                .Where(p => IsAnimeDanceTalkerValid(p, rabbitPawn))
                .OrderByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0)
                .ThenByDescending(p => p.GetStatValue(StatDefOf.MoveSpeed, true))
                .FirstOrDefault();
        }
        private bool IsAnimeDanceTalkerValid(Pawn talker, Pawn rabbitPawn)
        {
            if (map == null || talker == null || rabbitPawn == null) return false;
            if (talker.Destroyed || talker.Dead || talker.Downed || !talker.Spawned || talker.Map != map) return false;
            if (!talker.RaceProps.Humanlike || talker.Faction != Faction.OfPlayer) return false;
            if (rabbitPawn.Destroyed || rabbitPawn.Dead || !rabbitPawn.Spawned || rabbitPawn.Map != map) return false;
            return talker.CanReach(rabbitPawn, PathEndMode.Touch, Danger.Deadly);
        }
        private bool IssueAnimeDanceTalkJob(Pawn talker, Pawn rabbitPawn)
        {
            if (!IsAnimeDanceTalkerValid(talker, rabbitPawn)) return false;
            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, rabbitPawn);
            gotoJob.expiryInterval = 1800;
            gotoJob.locomotionUrgency = LocomotionUrgency.Jog;
            talker.jobs?.TryTakeOrderedJob(gotoJob, JobTag.Misc);
            return true;
        }
        private void UpdateAnimeDanceTalkApproach(int ticksNow)
        {
            if (!animeDancePendingDialogue)
            {
                animeDanceTalkerPawn = null;
                animeDanceTalkNextCheckTick = -1;
                return;
            }
            if (animeDanceTalkerPawn == null || animeDanceTalkerPawn.Destroyed || animeDanceTalkerPawn.Dead || !animeDanceTalkerPawn.Spawned || animeDanceTalkerPawn.Map != map)
            {
                animeDanceTalkerPawn = null;
                animeDanceTalkNextCheckTick = -1;
                return;
            }
            if (animeDanceRabbitPawn == null || animeDanceRabbitPawn.Destroyed || animeDanceRabbitPawn.Dead || !animeDanceRabbitPawn.Spawned || animeDanceRabbitPawn.Map != map)
            {
                animeDanceTalkerPawn = null;
                animeDanceTalkNextCheckTick = -1;
                return;
            }
            if (animeDanceTalkNextCheckTick > ticksNow) return;

            animeDanceTalkNextCheckTick = ticksNow + AnimeDanceTalkCheckIntervalTicks;
            if (animeDanceTalkerPawn.Position.InHorDistOf(animeDanceRabbitPawn.Position, 1.42f))
            {
                TryStartAnimeGreenLightDance(animeDanceRabbitPawn, animeDanceTalkerPawn);
                return;
            }

            Job curJob = animeDanceTalkerPawn.CurJob;
            bool hasTalkJob = curJob != null
                && curJob.def == JobDefOf.Goto
                && curJob.targetA.IsValid
                && curJob.targetA.HasThing
                && curJob.targetA.Thing == animeDanceRabbitPawn;
            if (!hasTalkJob && animeDanceTalkerPawn.pather?.MovingNow != true)
            {
                IssueAnimeDanceTalkJob(animeDanceTalkerPawn, animeDanceRabbitPawn);
            }
        }
        private void ShowAnimeDanceStartPopup(Pawn focusPawn)
        {
            ChoiceLetter_MiaAnimeDanceStartNotice letter = new ChoiceLetter_MiaAnimeDanceStartNotice
            {
                ID = MiaLetterIdUtility.GetNextRuntimeLetterId(),
                def = LetterDefOf.PositiveEvent,
                Label = "Mia_Event_Anime_GreenLightDance".Translate(),
                title = "Mia_Event_Anime_GreenLightDance".Translate(),
                Text = "Mia_Event_Anime_GreenLightDance_StartPopup".Translate("Mia_Event_Anime_GreenLightDance_StartLine".Translate()),
                lookTargets = focusPawn != null ? new LookTargets(focusPawn) : LookTargets.Invalid,
                relatedFaction = focusPawn?.Faction != null && !focusPawn.Faction.IsPlayer ? focusPawn.Faction : null,
                map = map,
                focusPawn = focusPawn
            };
            Find.LetterStack.ReceiveLetter(letter);
        }
        public void CancelAnimeGreenLightDance(Pawn rabbitPawn)
        {
            if (animeDanceEndTick > 0) return;
            if (rabbitPawn != null && animeDanceRabbitPawn != null && rabbitPawn != animeDanceRabbitPawn) return;
            DismissAnimeDanceRabbit();
            ResetAnimeDanceState();
        }
        public bool CanQueueAnimeDoraTradeTalk(Pawn catPawn, Pawn preferredTalker, out string failReason)
        {
            if (map == null || catPawn == null || catPawn.Destroyed || catPawn.Dead || !catPawn.Spawned || catPawn.Map != map || !AnimeSetUtility.IsDoraTradeCat(catPawn))
            {
                failReason = "Mia_Anime_Trade_CatUnavailable".Translate();
                return false;
            }
            if (!animeDoraPendingDialogue || animeDoraCatPawn != catPawn)
            {
                failReason = "Mia_Anime_Trade_Unavailable".Translate();
                return false;
            }

            if (animeDoraTalkerPawn != null &&
                !animeDoraTalkerPawn.Destroyed &&
                !animeDoraTalkerPawn.Dead &&
                animeDoraTalkerPawn.Spawned &&
                animeDoraTalkerPawn.Map == map)
            {
                failReason = "Mia_Anime_Trade_TalkInProgress".Translate();
                return false;
            }

            Pawn talker = ResolveAnimeDoraTalker(catPawn, preferredTalker);
            if (talker == null)
            {
                failReason = "Mia_Anime_Trade_NoNegotiator".Translate();
                return false;
            }

            if (!talker.CanReach(catPawn, PathEndMode.Touch, Danger.Deadly))
            {
                failReason = "NoPath".Translate().CapitalizeFirst();
                return false;
            }

            failReason = null;
            return true;
        }
        public bool TryQueueAnimeDoraTradeTalk(Pawn catPawn, Pawn preferredTalker = null, bool showMessage = false)
        {
            if (!CanQueueAnimeDoraTradeTalk(catPawn, preferredTalker, out string failReason))
            {
                if (showMessage && !failReason.NullOrEmpty())
                {
                    Messages.Message(failReason, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            Pawn talker = ResolveAnimeDoraTalker(catPawn, preferredTalker);
            if (talker == null)
            {
                if (showMessage)
                {
                    Messages.Message("Mia_Anime_Trade_NoNegotiator".Translate(), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            if (!IssueAnimeDoraTalkJob(talker, catPawn))
            {
                if (showMessage)
                {
                    Messages.Message("NoPath".Translate().CapitalizeFirst(), MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            animeDoraTalkerPawn = talker;
            animeDoraTalkNextCheckTick = Find.TickManager?.TicksGame ?? 0;
            if (showMessage)
            {
                Messages.Message("Mia_Anime_Trade_TalkQueued".Translate(talker.LabelShort, catPawn.LabelShort), talker, MessageTypeDefOf.NeutralEvent, false);
            }
            return true;
        }
        private Pawn ResolveAnimeDoraTalker(Pawn catPawn, Pawn preferredTalker = null)
        {
            if (IsAnimeDoraTalkerValid(preferredTalker, catPawn))
            {
                return preferredTalker;
            }
            if (map?.mapPawns?.FreeColonistsSpawned == null)
            {
                return null;
            }

            return map.mapPawns.FreeColonistsSpawned
                .Where(p => IsAnimeDoraTalkerValid(p, catPawn))
                .OrderByDescending(p => p.GetStatValue(StatDefOf.TradePriceImprovement, true))
                .ThenByDescending(p => p.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0)
                .FirstOrDefault();
        }
        private bool IsAnimeDoraTalkerValid(Pawn talker, Pawn catPawn)
        {
            if (map == null || talker == null || catPawn == null) return false;
            if (talker.Destroyed || talker.Dead || talker.Downed || !talker.Spawned || talker.Map != map) return false;
            if (!talker.RaceProps.Humanlike || talker.Faction != Faction.OfPlayer) return false;
            if (catPawn.Destroyed || catPawn.Dead || !catPawn.Spawned || catPawn.Map != map) return false;
            if (!AnimeSetUtility.IsDoraTradeCat(catPawn)) return false;
            return talker.CanReach(catPawn, PathEndMode.Touch, Danger.Deadly);
        }
        private bool IssueAnimeDoraTalkJob(Pawn talker, Pawn catPawn)
        {
            if (!IsAnimeDoraTalkerValid(talker, catPawn)) return false;
            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, catPawn);
            gotoJob.expiryInterval = 1800;
            gotoJob.locomotionUrgency = LocomotionUrgency.Jog;
            talker.jobs?.TryTakeOrderedJob(gotoJob, JobTag.Misc);
            return true;
        }
        private void UpdateAnimeDoraTalkApproach(int ticksNow)
        {
            if (!animeDoraPendingDialogue)
            {
                animeDoraTalkerPawn = null;
                animeDoraTalkNextCheckTick = -1;
                return;
            }
            if (animeDoraTalkerPawn == null || animeDoraTalkerPawn.Destroyed || animeDoraTalkerPawn.Dead || !animeDoraTalkerPawn.Spawned || animeDoraTalkerPawn.Map != map)
            {
                animeDoraTalkerPawn = null;
                animeDoraTalkNextCheckTick = -1;
                return;
            }
            if (animeDoraCatPawn == null || animeDoraCatPawn.Destroyed || animeDoraCatPawn.Dead || !animeDoraCatPawn.Spawned || animeDoraCatPawn.Map != map)
            {
                animeDoraTalkerPawn = null;
                animeDoraTalkNextCheckTick = -1;
                return;
            }
            if (animeDoraTalkNextCheckTick > ticksNow) return;

            animeDoraTalkNextCheckTick = ticksNow + AnimeDoraTalkCheckIntervalTicks;
            if (animeDoraTalkerPawn.Position.InHorDistOf(animeDoraCatPawn.Position, 1.42f))
            {
                TryStartAnimeDoraTrade(animeDoraCatPawn, animeDoraTalkerPawn);
                return;
            }

            Job curJob = animeDoraTalkerPawn.CurJob;
            bool hasTalkJob = curJob != null
                && curJob.def == JobDefOf.Goto
                && curJob.targetA.IsValid
                && curJob.targetA.HasThing
                && curJob.targetA.Thing == animeDoraCatPawn;
            if (!hasTalkJob && animeDoraTalkerPawn.pather?.MovingNow != true)
            {
                IssueAnimeDoraTalkJob(animeDoraTalkerPawn, animeDoraCatPawn);
            }
        }
        private bool TryStartAnimeDoraTrade(Pawn catPawn, Pawn talkerPawn = null)
        {
            if (map == null || catPawn == null)
            {
                return false;
            }
            if (!animeDoraPendingDialogue || animeDoraCatPawn != catPawn)
            {
                return false;
            }

            Pawn talker = ResolveAnimeDoraTalker(catPawn, talkerPawn);
            if (talker == null)
            {
                return false;
            }

            animeDoraTalkerPawn = null;
            animeDoraTalkNextCheckTick = -1;
            bool opened = AnimeSetUtility.TryOpenDoraTradeDialog(map, catPawn, talker);
            if (!opened)
            {
                if (animeDoraCatPawn != null && !animeDoraCatPawn.Destroyed && !animeDoraCatPawn.Dead && animeDoraCatPawn.Spawned && animeDoraCatPawn.Map == map)
                {
                    animeDoraPendingDialogue = true;
                    if (animeDoraDialogueExpireTick <= 0)
                    {
                        animeDoraDialogueExpireTick = (Find.TickManager?.TicksGame ?? 0) + AnimeDoraDialogueTimeoutTicks;
                    }
                }
                return false;
            }
            animeDoraPendingDialogue = true;
            if (animeDoraDialogueExpireTick <= 0)
            {
                animeDoraDialogueExpireTick = (Find.TickManager?.TicksGame ?? 0) + AnimeDoraDialogueTimeoutTicks;
            }

            if (Find.LetterStack != null && catPawn != null)
            {
                List<Letter> letters = Find.LetterStack.LettersListForReading;
                for (int i = letters.Count - 1; i >= 0; i--)
                {
                    if (letters[i] is ChoiceLetter_MiaAnimeCatTrade doraLetter && doraLetter.catPawn == catPawn)
                    {
                        Find.LetterStack.RemoveLetter(letters[i]);
                    }
                }
            }
            return true;
        }
        private void UpdateAnimeDoraTradeEvent()
        {
            if (map == null) return;

            if (animeDoraCatPawn != null && (animeDoraCatPawn.Destroyed || animeDoraCatPawn.Dead || animeDoraCatPawn.Map != map))
            {
                animeDoraCatPawn = null;
                animeDoraTalkerPawn = null;
                animeDoraPendingDialogue = false;
                animeDoraDialogueExpireTick = -1;
                animeDoraTalkNextCheckTick = -1;
                return;
            }

            if (!animeDoraPendingDialogue)
            {
                return;
            }

            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (animeDoraDialogueExpireTick > 0 && ticksNow >= animeDoraDialogueExpireTick)
            {
                string catLabel = animeDoraCatPawn?.LabelShort ?? "Mia_Anime_Trade_CatName".Translate();
                Messages.Message("Mia_Anime_Trade_TimeoutLeave".Translate(catLabel), MessageTypeDefOf.NeutralEvent, false);
                DismissAnimeDoraCat();
                ResetAnimeDoraTradeState();
                return;
            }

            UpdateAnimeDoraTalkApproach(ticksNow);
        }
        private void DismissAnimeDoraCat()
        {
            if (animeDoraCatPawn == null || animeDoraCatPawn.Destroyed) return;
            TrySendAnimeVisitorExitMap(animeDoraCatPawn);
        }
        private void ResetAnimeDoraTradeState()
        {
            animeDoraPendingDialogue = false;
            animeDoraTalkerPawn = null;
            animeDoraDialogueExpireTick = -1;
            animeDoraTalkNextCheckTick = -1;
            animeDoraCatPawn = null;
        }
        public bool CanDismissAnimeNpc(Pawn pawn, out string failReason)
        {
            if (map == null || pawn == null || pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map != map || !AnimeSetUtility.IsAnimeInteractionNpc(pawn))
            {
                failReason = "Mia_Anime_Npc_Unavailable".Translate();
                return false;
            }

            failReason = null;
            return true;
        }
        public bool TryDismissAnimeNpc(Pawn pawn, bool showMessage = false)
        {
            if (!CanDismissAnimeNpc(pawn, out string failReason))
            {
                if (showMessage && !failReason.NullOrEmpty())
                {
                    Messages.Message(failReason, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }

            string pawnLabel = pawn.LabelShortCap;
            if (pawn == animeDanceRabbitPawn)
            {
                DismissAnimeDanceRabbit();
                ResetAnimeDanceState();
            }
            else if (pawn == animeDoraCatPawn)
            {
                DismissAnimeDoraCat();
                ResetAnimeDoraTradeState();
            }
            else
            {
                TrySendAnimeVisitorExitMap(pawn);
            }

            if (showMessage)
            {
                Messages.Message("Mia_Anime_Npc_SentAway".Translate(pawnLabel), MessageTypeDefOf.NeutralEvent, false);
            }

            return true;
        }
        private void UpdateAnimeDanceEvent()
        {
            if (map == null) return;
            if (animeDancePendingDialogue && (animeDanceRabbitPawn == null || animeDanceRabbitPawn.Destroyed || animeDanceRabbitPawn.Dead || animeDanceRabbitPawn.Map != map))
            {
                animeDancePendingDialogue = false;
                animeDanceRabbitPawn = null;
                animeDanceTalkerPawn = null;
                animeDanceDialogueExpireTick = -1;
                animeDanceTalkNextCheckTick = -1;
            }
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (animeDancePendingDialogue)
            {
                if (animeDanceDialogueExpireTick > 0 && ticksNow >= animeDanceDialogueExpireTick)
                {
                    string rabbitLabel = animeDanceRabbitPawn?.LabelShort ?? "Mia_Event_Anime_GreenLightDance_RabbitName".Translate();
                    Messages.Message("Mia_Event_Anime_GreenLightDance_TimeoutLeave".Translate(rabbitLabel), MessageTypeDefOf.NeutralEvent, false);
                    DismissAnimeDanceRabbit();
                    ResetAnimeDanceState();
                    return;
                }
                UpdateAnimeDanceTalkApproach(ticksNow);
            }
            if (animeDanceEndTick <= 0 || ticksNow > animeDanceEndTick)
            {
                if (animeDanceEndTick > 0)
                {
                    CompleteAnimeDanceEvent();
                }
                return;
            }
            MaintainAnimeDanceMusic();
            if (animeDanceNextPulseTick > ticksNow) return;

            animeDanceNextPulseTick = ticksNow + AnimeDancePulseTicks;
            PerformAnimeDancePulse(ticksNow);
        }
        private void CleanupBrokenPawnFlyers()
        {
            if (map?.listerThings == null) return;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (nextPawnFlyerCleanupTick > ticksNow) return;

            nextPawnFlyerCleanupTick = ticksNow + 30;
            ThingDef pawnFlyerDef = DefDatabase<ThingDef>.GetNamedSilentFail("PawnFlyer");
            if (pawnFlyerDef == null) return;

            List<Thing> flyers = map.listerThings.ThingsOfDef(pawnFlyerDef);
            if (flyers == null || flyers.Count == 0) return;
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                if (flyers[i] is PawnFlyer flyer && flyer.FlyingPawn == null)
                {
                    flyer.Destroy(DestroyMode.Vanish);
                }
            }
        }
        private void PerformAnimeDancePulse(int ticksNow)
        {
            if (map?.mapPawns?.AllPawnsSpawned == null) return;
            int pulse = ticksNow / AnimeDancePulseTicks;
            AnimationDef danceAnim = GetAnimeDanceAnimationDef();
            List<Pawn> dancers = map.mapPawns.AllPawnsSpawned
                .Where(p => p != null && !p.Dead && !p.Downed && p.Spawned && p.Map == map)
                .ToList();
            for (int i = 0; i < dancers.Count; i++)
            {
                Pawn pawn = dancers[i];
                int seed = pawn.thingIDNumber;
                IntVec3 faceDir = AnimeDanceFacingPattern[(pulse + seed) % AnimeDanceFacingPattern.Length];
                pawn.rotationTracker?.FaceCell(pawn.Position + faceDir);
                pawn.pather?.StopDead();
                TryApplyAnimeDanceAnimation(pawn, danceAnim);

                FleckMaker.ThrowAirPuffUp(pawn.DrawPos, map);
                float dustSize = 0.35f + (((pulse + seed) & 3) * 0.08f);
                FleckMaker.ThrowDustPuffThick(pawn.DrawPos, map, dustSize, new Color(0.95f, 0.95f, 1f));
            }
        }
        private static AnimationDef GetAnimeDanceAnimationDef()
        {
            if (animeDanceAnimationDefCached == null)
            {
                animeDanceAnimationDefCached = DefDatabase<AnimationDef>.GetNamedSilentFail(AnimeDanceAnimationDefName);
            }
            return animeDanceAnimationDefCached;
        }
        private static void TryApplyAnimeDanceAnimation(Pawn pawn, AnimationDef danceAnim)
        {
            if (pawn?.Drawer?.renderer == null || danceAnim == null) return;
            AnimationDef current = pawn.Drawer.renderer.CurAnimation;
            if (current == danceAnim) return;
            if (current != null && current != danceAnim) return;
            pawn.Drawer.renderer.SetAnimation(danceAnim);
        }
        private void StopAnimeDanceVisuals()
        {
            if (map?.mapPawns?.AllPawnsSpawned == null) return;
            for (int i = 0; i < map.mapPawns.AllPawnsSpawned.Count; i++)
            {
                Pawn pawn = map.mapPawns.AllPawnsSpawned[i];
                if (pawn?.Drawer?.renderer == null) continue;
                AnimationDef current = pawn.Drawer.renderer.CurAnimation;
                if (current != null && current.defName == AnimeDanceAnimationDefName)
                {
                    pawn.Drawer.renderer.SetAnimation(null);
                    TryResumePawnAfterAnimeDance(pawn);
                }
            }
        }
        private void TryResumePawnAfterAnimeDance(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map != map)
            {
                return;
            }
            if (pawn.Drafted || pawn.jobs == null)
            {
                return;
            }

            // Kick AI once so pawns don't remain in a stale post-dance path state.
            if (pawn.jobs.curJob == null)
            {
                pawn.jobs.CheckForJobOverride(0f, ignoreQueue: false);
                return;
            }

            pawn.jobs.CheckForJobOverride(0f, ignoreQueue: false);
            if (pawn.jobs.curJob == null || pawn.pather?.MovingNow == true)
            {
                return;
            }

            string curToil = pawn.jobs.curDriver?.CurToilString ?? string.Empty;
            bool looksLikeGotoToil = curToil.IndexOf("Goto", StringComparison.OrdinalIgnoreCase) >= 0;
            string curJobDefName = pawn.jobs.curJob.def?.defName;
            bool isGotoOrWaitJob = curJobDefName == "Goto" || curJobDefName == "Wait_Combat" || curJobDefName == "Wait_MaintainPosture";

            if (looksLikeGotoToil || isGotoOrWaitJob)
            {
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, startNewJob: true, canReturnToPool: false);
            }
        }
        private void CompleteAnimeDanceEvent()
        {
            if (map == null)
            {
                ResetAnimeDanceState();
                return;
            }

            ThoughtDef danceMood = DefDatabase<ThoughtDef>.GetNamedSilentFail("Mia_AnimeDanceFloorStar");
            if (danceMood != null && map.mapPawns?.FreeColonistsSpawned != null)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                {
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(danceMood);
                }
            }

            ForceHostileRetreatAfterDance();
            string endLine = Rand.Bool
                ? "Mia_Event_Anime_GreenLightDance_EndLine1".Translate()
                : "Mia_Event_Anime_GreenLightDance_EndLine2".Translate();
            Messages.Message(endLine, MessageTypeDefOf.PositiveEvent, false);
            DismissAnimeDanceRabbit();
            ResetAnimeDanceState();
        }
        private void ForceHostileRetreatAfterDance()
        {
            if (map?.mapPawns?.AllPawnsSpawned == null) return;
            List<Pawn> hostilePawns = map.mapPawns.AllPawnsSpawned
                .Where(p => p != null
                    && !p.Dead
                    && !p.Downed
                    && p.Spawned
                    && p.Map == map
                    && p.HostileTo(Faction.OfPlayer))
                .ToList();
            if (hostilePawns.Count == 0) return;
            Dictionary<Faction, List<Pawn>> byFaction = new Dictionary<Faction, List<Pawn>>();
            List<Pawn> noFaction = new List<Pawn>();

            for (int i = 0; i < hostilePawns.Count; i++)
            {
                Pawn pawn = hostilePawns[i];
                if (pawn == null) continue;

                Lord oldLord = pawn.GetLord();
                if (oldLord != null)
                {
                    oldLord.Notify_PawnLost(pawn, PawnLostCondition.ForcedToJoinOtherLord);
                    if (pawn.GetLord() == oldLord)
                    {
                        oldLord.RemovePawn(pawn);
                    }
                }

                if (pawn.jobs?.curJob != null)
                {
                    pawn.jobs.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);
                }

                if (pawn.Faction == null)
                {
                    noFaction.Add(pawn);
                    continue;
                }

                if (!byFaction.TryGetValue(pawn.Faction, out List<Pawn> list))
                {
                    list = new List<Pawn>();
                    byFaction.Add(pawn.Faction, list);
                }
                list.Add(pawn);
            }

            foreach (KeyValuePair<Faction, List<Pawn>> pair in byFaction)
            {
                List<Pawn> valid = pair.Value
                    .Where(p => p != null
                        && !p.Dead
                        && !p.Downed
                        && p.Spawned
                        && p.Map == map
                        && p.GetLord() == null)
                    .ToList();
                if (valid.Count == 0) continue;
                LordMaker.MakeNewLord(pair.Key, new LordJob_ExitMapBest(LocomotionUrgency.Sprint, canDig: true, canDefendSelf: true), map, valid);
            }

            for (int i = 0; i < noFaction.Count; i++)
            {
                Pawn pawn = noFaction[i];
                if (pawn == null || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map != map) continue;
                if (pawn.GetLord() == null)
                {
                    LordMaker.MakeNewLord(null, new LordJob_ExitMapBest(LocomotionUrgency.Sprint, canDig: true, canDefendSelf: true), map, new List<Pawn> { pawn });
                }
                if (pawn.GetLord() == null)
                {
                    PawnDuty duty = new PawnDuty(DutyDefOf.ExitMapBest)
                    {
                        locomotion = LocomotionUrgency.Sprint,
                        canDig = true
                    };
                    pawn.mindState.duty = duty;
                }
            }
        }
        private void DismissAnimeDanceRabbit()
        {
            if (animeDanceRabbitPawn == null || animeDanceRabbitPawn.Destroyed) return;
            TrySendAnimeVisitorExitMap(animeDanceRabbitPawn);
        }
        private void TrySendAnimeVisitorExitMap(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;

            if (pawn.Dead || !pawn.Spawned || pawn.Map != map)
            {
                if (pawn.Corpse != null && !pawn.Corpse.Destroyed)
                {
                    pawn.Corpse.Destroy(DestroyMode.Vanish);
                }
                pawn.Destroy(DestroyMode.Vanish);
                return;
            }

            Lord oldLord = pawn.GetLord();
            if (oldLord != null)
            {
                oldLord.Notify_PawnLost(pawn, PawnLostCondition.ForcedToJoinOtherLord);
                if (pawn.GetLord() == oldLord)
                {
                    oldLord.RemovePawn(pawn);
                }
            }

            pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);

            if (pawn.GetLord() == null)
            {
                LordMaker.MakeNewLord(
                    pawn.Faction,
                    new LordJob_ExitMapBest(LocomotionUrgency.Jog, canDig: true, canDefendSelf: false),
                    map,
                    new List<Pawn> { pawn });
            }

            if (pawn.GetLord() == null)
            {
                PawnDuty duty = new PawnDuty(DutyDefOf.ExitMapBest)
                {
                    locomotion = LocomotionUrgency.Jog,
                    canDig = true
                };
                pawn.mindState.duty = duty;
            }
        }
        private void ResetAnimeDanceState()
        {
            StopAnimeDanceMusic();
            StopAnimeDanceVisuals();
            animeDancePendingDialogue = false;
            animeDanceTalkerPawn = null;
            animeDanceDialogueExpireTick = -1;
            animeDanceTalkNextCheckTick = -1;
            animeDanceEndTick = -1;
            animeDanceNextPulseTick = -1;
            animeDanceRabbitPawn = null;
        }
        private void StartAnimeDanceMusic()
        {
            StopAnimeDanceMusic();

            SoundDef musicDef = null;
            if (HasLocalAnimeDanceClip())
            {
                musicDef = DefDatabase<SoundDef>.GetNamedSilentFail("Mia_Anime_GreenLightDanceMusic");
            }
            musicDef ??= DefDatabase<SoundDef>.GetNamedSilentFail("DanceParty_NoMusic");
            if (musicDef == null || !musicDef.sustain) return;

            SoundInfo info = SoundInfo.OnCamera(MaintenanceType.PerTick);
            info.forcedPlayOnCamera = true;
            animeDanceMusicSustainer = musicDef.TrySpawnSustainer(info);
            animeDanceMusicSustainer?.Maintain();
        }
        private void MaintainAnimeDanceMusic()
        {
            if (animeDanceEndTick <= 0 || map == null || Find.CurrentMap != map)
            {
                StopAnimeDanceMusic();
                return;
            }

            if (animeDanceMusicSustainer == null || animeDanceMusicSustainer.Ended)
            {
                StartAnimeDanceMusic();
                return;
            }

            animeDanceMusicSustainer.Maintain();
        }
        private void StopAnimeDanceMusic()
        {
            if (animeDanceMusicSustainer == null) return;
            if (!animeDanceMusicSustainer.Ended)
            {
                animeDanceMusicSustainer.End();
            }
            animeDanceMusicSustainer = null;
        }
        private static bool HasLocalAnimeDanceClip()
        {
            try
            {
                string assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (assemblyDir.NullOrEmpty()) return false;
                string clipBase = Path.GetFullPath(Path.Combine(assemblyDir, "..", "Sounds", "Mia", "Anime", "GreenLightDance"));
                return File.Exists(clipBase + ".ogg")
                    || File.Exists(clipBase + ".wav")
                    || File.Exists(clipBase + ".mp3");
            }
            catch
            {
                return false;
            }
        }
        private void TriggerComedyEvent()
        {
            List<string> candidates = new List<string>
            {
                "Comedy_PainSphere",
                "Comedy_Slip",
                "Comedy_ToeStub",
                "Comedy_IronChef",
                "Comedy_CupidNight"
            };

            if (!lastSetEventName.NullOrEmpty())
            {
                candidates.Remove(lastSetEventName);
                if (candidates.Count == 0)
                {
                    candidates.Add("Comedy_PainSphere");
                    candidates.Add("Comedy_Slip");
                    candidates.Add("Comedy_ToeStub");
                    candidates.Add("Comedy_IronChef");
                    candidates.Add("Comedy_CupidNight");
                }
            }

            for (int i = 0; i < 5 && candidates.Count > 0; i++)
            {
                string chosen = candidates.RandomElement();
                bool success = chosen switch
                {
                    "Comedy_PainSphere" => TriggerComedyPainSphereEvent(),
                    "Comedy_Slip" => TriggerComedySlipEvent(),
                    "Comedy_ToeStub" => TriggerComedyToeStubEvent(),
                    "Comedy_IronChef" => TriggerComedyIronChefEvent(),
                    "Comedy_CupidNight" => TriggerComedyCupidNightEvent(),
                    _ => false
                };
                if (success)
                {
                    lastSetEventName = chosen;
                    return;
                }
                candidates.Remove(chosen);
            }
        }
        private bool TriggerComedySlipEvent()
        {
            if (map == null) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (comedySlipEndTick > ticksNow || comedySlipSlideRemainingSteps > 0) return false;

            ResetComedySlipSlideState();
            comedySlipTriggered = false;
            comedySlipEndTick = ticksNow + ComedySlipTriggerWindowTicks;
            comedySlipNextCheckTick = ticksNow + Rand.RangeInclusive(15, 45);
            return true;
        }
        private bool TriggerComedyToeStubEvent()
        {
            if (map == null) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (comedyToeStubEndTick > ticksNow) return false;

            comedyToeStubEndTick = ticksNow + ComedyEventDurationTicks;
            comedyToeStubNextCheckTick = ticksNow + Rand.RangeInclusive(30, 90);
            return true;
        }
        private bool TriggerComedyIronChefEvent()
        {
            if (map == null) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (comedyIronChefEndTick > ticksNow) return false;

            comedyIronChefEndTick = ticksNow + ComedyEventDurationTicks;
            comedyIronChefNextCheckTick = ticksNow + Rand.RangeInclusive(45, 120);
            return true;
        }
        private bool TriggerComedyCupidNightEvent()
        {
            if (map == null) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            UpdateComedyCupidPairs(ticksNow);
            List<Pawn> candidates = GetComedyColonists()
                .Where(p => p.needs?.mood?.thoughts?.memories != null)
                .InRandomOrder()
                .ToList();
            if (candidates.Count < 2) return false;

            Pawn first = null;
            Pawn second = null;
            for (int i = 0; i < candidates.Count - 1 && first == null; i++)
            {
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    Pawn a = candidates[i];
                    Pawn b = candidates[j];
                    if (!HasActiveCupidPair(a, b, ticksNow))
                    {
                        first = a;
                        second = b;
                        break;
                    }
                }
            }
            if (first == null || second == null)
            {
                first = candidates[0];
                second = candidates[1];
            }

            int endTick = ticksNow + ComedyCupidDurationTicks;
            AddOrRefreshComedyCupidPair(first, second, endTick);
            ApplyComedyCupidMemory(first, second);
            ApplyComedyCupidMemory(second, first);
            ThrowCupidBubbleEffect(first);
            ThrowCupidBubbleEffect(second);

            string durationDays = (ComedyCupidDurationTicks / 60000f).ToString("0.#");
            Find.LetterStack.ReceiveLetter(
                "Mia_Event_Comedy_CupidNight".Translate(),
                "Mia_Event_Comedy_CupidNightDesc".Translate(first.LabelShort, second.LabelShort, durationDays),
                LetterDefOf.PositiveEvent,
                LookTargets.Invalid);
            return true;
        }
        private bool TriggerComedyPainSphereEvent()
        {
            if (map == null) return false;
            if (comedyPainSpherePawn != null && !comedyPainSpherePawn.Destroyed && comedyPainSpherePawn.Map == map) return false;

            PawnKindDef pawnKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Nociosphere");
            if (pawnKind == null) return false;

            Faction faction = Find.FactionManager?.FirstFactionOfDef(FactionDefOf.Entities)
                ?? (pawnKind.defaultFactionDef != null ? Find.FactionManager?.FirstFactionOfDef(pawnKind.defaultFactionDef) : null);
            if (faction == null) return false;
            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: pawnKind,
                faction: faction,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false
            );
            Pawn pawn = PawnGenerator.GeneratePawn(req);
            if (pawn == null) return false;

            if (!TryFindComedyPainSphereSpawnCell(pawn, out IntVec3 spawnCell))
            {
                pawn.Destroy(DestroyMode.Vanish);
                return false;
            }

            pawn.Name = new NameSingle("Mia_Event_Comedy_PainSphere_PawnName".Translate().Resolve());
            GenSpawn.Spawn(pawn, spawnCell, map);
            comedyPainSpherePawn = pawn;
            comedyPainSphereTargetCell = IntVec3.Invalid;
            comedyPainSphereSpawnTick = Find.TickManager?.TicksGame ?? 0;
            comedyPainSphereNextMoveTick = -1;
            CompActivity activityComp = comedyPainSpherePawn.TryGetComp<CompActivity>();
            comedyPainSphereLastActivityLevel = activityComp?.ActivityLevel ?? -1f;
            comedyPainSphereSuppressingTicks = 0;
            MaintainComedyPainSphereInvincible(comedyPainSpherePawn);
            MaintainComedyPainSpherePassive(comedyPainSpherePawn);
            OpenDoorsNearCell(comedyPainSpherePawn.Position, comedyPainSpherePawn);
            Find.LetterStack.ReceiveLetter(
                "Mia_Event_Comedy_PainSphere".Translate(),
                "Mia_Event_Comedy_PainSphereArrivalDesc".Translate(),
                LetterDefOf.ThreatBig,
                new LookTargets(pawn));
            return true;
        }
        private bool TriggerStoryFoodPirateEvent()
        {
            if (map == null) return false;
            if (comedyFoodPiratePawn != null && !comedyFoodPiratePawn.Destroyed && comedyFoodPiratePawn.Map == map) return false;

            PawnKindDef pawnKind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Villager")
                ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("SpaceRefugee")
                ?? DefDatabase<PawnKindDef>.GetNamedSilentFail("Colonist");
            if (pawnKind == null) return false;
            if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out IntVec3 spawnCell))
            {
                return false;
            }

            PawnGenerationRequest req = new PawnGenerationRequest(
                kind: pawnKind,
                faction: null,
                context: PawnGenerationContext.NonPlayer,
                tile: map.Tile,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                canGeneratePawnRelations: false,
                fixedGender: Gender.Male
            );
            Pawn pawn = PawnGenerator.GeneratePawn(req);
            if (pawn == null) return false;

            pawn.Name = new NameSingle("Mia_Event_Story_MeatSmell_PawnName".Translate().Resolve());
            try
            {
                pawn.equipment?.DestroyAllEquipment();
                pawn.apparel?.DestroyAll();
                ApplyFoodPirateLegendOutfit(pawn);
            }
            catch
            {
            }
            GenSpawn.Spawn(pawn, spawnCell, map);

            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            comedyFoodPiratePawn = pawn;
            comedyFoodPirateTargetFood = FindBestFoodForPirate(spawnCell);
            comedyFoodPirateTargetCell = comedyFoodPirateTargetFood?.Position ?? GetAnimeVisitorAnchorCell();
            comedyFoodPirateFleeing = false;
            comedyFoodPirateSpawnTick = ticksNow;
            comedyFoodPirateNextActionTick = ticksNow;
            comedyFoodPirateNextEatTick = ticksNow;
            comedyFoodPirateNextDodgeFxTick = -1;
            comedyFoodPirateConsumedNutrition = 0f;
            comedyFoodPirateEatAnimEndTick = -1;

            Find.LetterStack.ReceiveLetter(
                "Mia_Event_Story_MeatSmell".Translate(),
                "Mia_Event_Story_MeatSmellDesc".Translate(),
                LetterDefOf.NegativeEvent,
                new LookTargets(pawn));
            return true;
        }
        private void ApplyFoodPirateLegendOutfit(Pawn pawn)
        {
            if (pawn?.apparel == null) return;
            TryWearColoredApparel(pawn, new[] { "Apparel_CollarShirt", "Apparel_ButtonDownShirt", "Apparel_Shirt" }, FoodPirateShirtColor);
            TryWearColoredApparel(pawn, new[] { "Apparel_Pants", "Apparel_FormalPants", "Apparel_PantsSimple" }, FoodPiratePantsColor);
            TryWearColoredApparel(pawn, new[] { "Apparel_CowboyHat", "Apparel_BowlerHat", "Apparel_Tuque" }, FoodPirateHatColor);
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }
        private bool TryWearColoredApparel(Pawn pawn, string[] preferredDefs, Color color)
        {
            if (pawn?.apparel == null || preferredDefs == null || preferredDefs.Length == 0) return false;
            ThingDef apparelDef = null;
            for (int i = 0; i < preferredDefs.Length; i++)
            {
                string defName = preferredDefs[i];
                if (defName.NullOrEmpty()) continue;
                apparelDef = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (apparelDef != null) break;
            }
            if (apparelDef == null) return false;

            try
            {
                ThingDef stuff = null;
                if (apparelDef.MadeFromStuff)
                {
                    stuff = GenStuff.DefaultStuffFor(apparelDef)
                        ?? ThingDefOf.Cloth
                        ?? DefDatabase<ThingDef>.GetNamedSilentFail("Leather_Plain");
                }

                Apparel apparel = ThingMaker.MakeThing(apparelDef, stuff) as Apparel;
                if (apparel == null) return false;
                apparel.SetColor(color, reportFailure: false);
                pawn.apparel.Wear(apparel, false);
                apparel.SetColor(color, reportFailure: false);
                return true;
            }
            catch
            {
                return false;
            }
        }
        private void UpdateStoryFoodPirateEvent()
        {
            if (comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed || comedyFoodPiratePawn.Map != map)
            {
                ResetStoryFoodPirateState();
                return;
            }

            if (comedyFoodPiratePawn.Dead)
            {
                if (comedyFoodPiratePawn.Corpse != null && !comedyFoodPiratePawn.Corpse.Destroyed)
                {
                    comedyFoodPiratePawn.Corpse.Destroy(DestroyMode.Vanish);
                }
                comedyFoodPiratePawn.Destroy(DestroyMode.Vanish);
                ResetStoryFoodPirateState();
                return;
            }

            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            MaintainStoryFoodPiratePassive(comedyFoodPiratePawn);
            UpdateStoryFoodPirateEatAnimation(ticksNow);

            if (comedyFoodPirateSpawnTick > 0 && ticksNow - comedyFoodPirateSpawnTick > ComedyFoodPirateMaxDurationTicks)
            {
                StartStoryFoodPirateFlee();
            }

            if (comedyFoodPirateNextActionTick > ticksNow) return;
            comedyFoodPirateNextActionTick = ticksNow + ComedyFoodPirateActionIntervalTicks;

            if (comedyFoodPirateFleeing)
            {
                if (comedyFoodPiratePawn.Position.OnEdge(map))
                {
                    comedyFoodPiratePawn.Destroy(DestroyMode.Vanish);
                    ResetStoryFoodPirateState();
                    return;
                }

                if (!comedyFoodPirateTargetCell.IsValid || !comedyFoodPirateTargetCell.InBounds(map) || comedyFoodPiratePawn.Position.InHorDistOf(comedyFoodPirateTargetCell, 1.2f))
                {
                    if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map), map, 0f, out comedyFoodPirateTargetCell))
                    {
                        comedyFoodPirateTargetCell = comedyFoodPiratePawn.Position;
                    }
                }

                MoveStoryFoodPirateToward(comedyFoodPirateTargetCell, LocomotionUrgency.Sprint);
                return;
            }

            if (!IsFoodPirateFoodValid(comedyFoodPirateTargetFood))
            {
                comedyFoodPirateTargetFood = FindBestFoodForPirate(comedyFoodPiratePawn.Position);
                comedyFoodPirateTargetCell = comedyFoodPirateTargetFood?.Position ?? GetAnimeVisitorAnchorCell();
            }

            if (comedyFoodPirateTargetFood == null)
            {
                StartStoryFoodPirateFlee();
                return;
            }

            comedyFoodPirateTargetCell = comedyFoodPirateTargetFood.Position;
            if (comedyFoodPiratePawn.Position.InHorDistOf(comedyFoodPirateTargetCell, 1.42f))
            {
                if (IsStoryFoodPirateEatingJobActive(comedyFoodPirateTargetFood))
                {
                    return;
                }

                if (ticksNow >= comedyFoodPirateNextEatTick)
                {
                    if (!TryStartStoryFoodPirateEat(comedyFoodPirateTargetFood))
                    {
                        float consumedNutrition = TryConsumeFoodForPirate(comedyFoodPirateTargetFood);
                        if (consumedNutrition > 0f)
                        {
                            comedyFoodPirateNextEatTick = ticksNow + ComedyFoodPirateEatCooldownTicks;
                            if (!comedyFoodPirateFleeing)
                            {
                                comedyFoodPirateTargetFood = FindBestFoodForPirate(comedyFoodPiratePawn.Position);
                                comedyFoodPirateTargetCell = comedyFoodPirateTargetFood?.Position ?? GetAnimeVisitorAnchorCell();
                            }
                        }
                    }
                }
                return;
            }

            MoveStoryFoodPirateToward(comedyFoodPirateTargetCell, LocomotionUrgency.Jog);
        }
        public bool IsStoryFoodPiratePawn(Pawn pawn)
        {
            return pawn != null && comedyFoodPiratePawn != null && pawn == comedyFoodPiratePawn && !pawn.Destroyed;
        }
        public void NotifyStoryFoodPirateRangedDodge(Pawn pawn)
        {
            if (!IsStoryFoodPiratePawn(pawn) || map == null) return;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            if (comedyFoodPirateNextDodgeFxTick > ticksNow) return;

            comedyFoodPirateNextDodgeFxTick = ticksNow + 8;
            FleckMaker.ThrowAirPuffUp(pawn.DrawPos, map);
        }
        public void NotifyStoryFoodPirateMeleeHit(Pawn pawn)
        {
            if (!IsStoryFoodPiratePawn(pawn)) return;
            StartStoryFoodPirateFlee("Mia_Event_Story_MeatSmell_Flee");
        }
        private void StartStoryFoodPirateFlee(string messageKey = null)
        {
            if (comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed || comedyFoodPiratePawn.Map != map) return;
            bool wasFleeing = comedyFoodPirateFleeing;
            comedyFoodPirateFleeing = true;
            comedyFoodPirateTargetFood = null;
            comedyFoodPirateEatAnimEndTick = -1;

            if (animeDanceEndTick <= 0 && comedyFoodPiratePawn.Drawer?.renderer != null)
            {
                AnimationDef current = comedyFoodPiratePawn.Drawer.renderer.CurAnimation;
                if (current != null && current.defName == AnimeDanceAnimationDefName)
                {
                    comedyFoodPiratePawn.Drawer.renderer.SetAnimation(null);
                }
            }

            if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map), map, 0f, out comedyFoodPirateTargetCell))
            {
                comedyFoodPirateTargetCell = comedyFoodPiratePawn.Position;
            }

            if (!wasFleeing && !messageKey.NullOrEmpty())
            {
                Messages.Message(messageKey.Translate(comedyFoodPiratePawn.LabelShort), comedyFoodPiratePawn, MessageTypeDefOf.NeutralEvent, false);
            }

            Lord oldLord = comedyFoodPiratePawn.GetLord();
            if (oldLord != null)
            {
                oldLord.Notify_PawnLost(comedyFoodPiratePawn, PawnLostCondition.ForcedToJoinOtherLord);
                if (comedyFoodPiratePawn.GetLord() == oldLord)
                {
                    oldLord.RemovePawn(comedyFoodPiratePawn);
                }
            }
            if (comedyFoodPiratePawn.GetLord() == null)
            {
                LordMaker.MakeNewLord(
                    comedyFoodPiratePawn.Faction,
                    new LordJob_ExitMapBest(LocomotionUrgency.Sprint, canDig: true, canDefendSelf: false),
                    map,
                    new List<Pawn> { comedyFoodPiratePawn });
            }

            MoveStoryFoodPirateToward(comedyFoodPirateTargetCell, LocomotionUrgency.Sprint);
        }
        private void MoveStoryFoodPirateToward(IntVec3 targetCell, LocomotionUrgency urgency)
        {
            if (comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed || !comedyFoodPiratePawn.Spawned || map == null) return;
            if (!targetCell.IsValid || !targetCell.InBounds(map)) return;

            OpenDoorsNearCell(comedyFoodPiratePawn.Position, comedyFoodPiratePawn);
            Job currentJob = comedyFoodPiratePawn.CurJob;
            bool needsNewJob = currentJob == null
                || currentJob.def != JobDefOf.Goto
                || !currentJob.targetA.IsValid
                || currentJob.targetA.Cell != targetCell;
            if (!needsNewJob && comedyFoodPiratePawn.pather?.MovingNow == true) return;

            Job gotoJob = JobMaker.MakeJob(JobDefOf.Goto, targetCell);
            gotoJob.expiryInterval = 300;
            gotoJob.locomotionUrgency = urgency;
            comedyFoodPiratePawn.jobs?.TryTakeOrderedJob(gotoJob, JobTag.Misc);
        }
        private bool IsStoryFoodPirateEatingJobActive(Thing expectedFood = null)
        {
            if (comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed)
            {
                return false;
            }

            Job curJob = comedyFoodPiratePawn.CurJob;
            if (curJob == null)
            {
                return false;
            }

            JobDef eatJobDef = DefDatabase<JobDef>.GetNamedSilentFail(StoryFoodPirateEatJobDefName);
            if (eatJobDef == null || curJob.def != eatJobDef)
            {
                return false;
            }

            if (expectedFood == null)
            {
                return true;
            }

            return curJob.targetA.IsValid && curJob.targetA.HasThing && curJob.targetA.Thing == expectedFood;
        }
        private bool TryStartStoryFoodPirateEat(Thing food)
        {
            if (!IsFoodPirateFoodValid(food) || comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed || !comedyFoodPiratePawn.Spawned || comedyFoodPiratePawn.Map != map)
            {
                return false;
            }

            if (IsStoryFoodPirateEatingJobActive(food))
            {
                return true;
            }

            JobDef eatJobDef = DefDatabase<JobDef>.GetNamedSilentFail(StoryFoodPirateEatJobDefName);
            if (eatJobDef == null)
            {
                return false;
            }

            Job eatJob = JobMaker.MakeJob(eatJobDef, food);
            eatJob.targetB = comedyFoodPiratePawn;
            eatJob.expiryInterval = StoryFoodPirateEatJobTicks + 60;
            comedyFoodPiratePawn.jobs?.TryTakeOrderedJob(eatJob, JobTag.Misc);
            return IsStoryFoodPirateEatingJobActive(food);
        }
        public void NotifyStoryFoodPirateEatCompleted(Pawn pawn, Thing food)
        {
            if (pawn == null || pawn.Destroyed || pawn != comedyFoodPiratePawn || !IsStoryFoodPiratePawn(pawn) || comedyFoodPirateFleeing)
            {
                return;
            }

            float consumedNutrition = TryConsumeFoodForPirate(food);
            if (consumedNutrition > 0f)
            {
                comedyFoodPirateNextEatTick = (Find.TickManager?.TicksGame ?? 0) + ComedyFoodPirateEatCooldownTicks;
            }
        }
        private static void MaintainStoryFoodPiratePassive(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;
            JobDef jobDef = pawn.CurJobDef;
            if (jobDef == JobDefOf.AttackMelee || jobDef == JobDefOf.AttackStatic)
            {
                pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced, startNewJob: false);
            }

            if (pawn.mindState != null)
            {
                pawn.mindState.enemyTarget = null;
                pawn.mindState.meleeThreat = null;
            }
        }
        private void UpdateStoryFoodPirateEatAnimation(int ticksNow)
        {
            if (comedyFoodPirateEatAnimEndTick <= 0 || comedyFoodPiratePawn?.Drawer?.renderer == null)
            {
                return;
            }
            if (ticksNow <= comedyFoodPirateEatAnimEndTick)
            {
                return;
            }

            comedyFoodPirateEatAnimEndTick = -1;
            if (animeDanceEndTick > 0)
            {
                return;
            }

            AnimationDef current = comedyFoodPiratePawn.Drawer.renderer.CurAnimation;
            if (current != null && current.defName == AnimeDanceAnimationDefName)
            {
                comedyFoodPiratePawn.Drawer.renderer.SetAnimation(null);
            }
        }
        private void PlayStoryFoodPirateEatAnimation(int ticksNow)
        {
            if (comedyFoodPiratePawn == null || comedyFoodPiratePawn.Destroyed || !comedyFoodPiratePawn.Spawned || comedyFoodPiratePawn.Map != map)
            {
                return;
            }

            IntVec3 faceDir = AnimeDanceFacingPattern[(ticksNow + comedyFoodPiratePawn.thingIDNumber) % AnimeDanceFacingPattern.Length];
            comedyFoodPiratePawn.rotationTracker?.FaceCell(comedyFoodPiratePawn.Position + faceDir);
            TryApplyAnimeDanceAnimation(comedyFoodPiratePawn, GetAnimeDanceAnimationDef());
            comedyFoodPirateEatAnimEndTick = ticksNow + ComedyFoodPirateEatAnimationTicks;
            FleckMaker.ThrowAirPuffUp(comedyFoodPiratePawn.DrawPos, map);
            FleckMaker.ThrowDustPuffThick(comedyFoodPiratePawn.DrawPos, map, 0.42f, new Color(1f, 0.95f, 0.9f));
        }
        private float TryConsumeFoodForPirate(Thing food)
        {
            if (!IsFoodPirateFoodValid(food)) return 0f;

            float nutrition = Mathf.Max(0.01f, food.def.ingestible?.CachedNutrition ?? 0.1f);
            float targetNutrition = ComedyFoodPirateEatBaseNutritionPerBite;
            int count = Mathf.Clamp(Mathf.CeilToInt(targetNutrition / nutrition), 1, Mathf.Max(1, food.stackCount));
            count = Mathf.Min(count, food.stackCount);

            Thing eaten = count == food.stackCount ? food : food.SplitOff(count);
            int eatenCount = eaten?.stackCount ?? 0;
            if (eatenCount <= 0)
            {
                return 0f;
            }
            eaten?.Destroy(DestroyMode.Vanish);
            if (comedyFoodPiratePawn?.needs?.food != null)
            {
                comedyFoodPiratePawn.needs.food.CurLevelPercentage = 1f;
            }

            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            PlayStoryFoodPirateEatAnimation(ticksNow);
            float consumedNutrition = nutrition * eatenCount;
            comedyFoodPirateConsumedNutrition += consumedNutrition;
            if (!comedyFoodPirateFleeing && comedyFoodPirateConsumedNutrition >= ComedyFoodPirateLeaveNutritionThreshold)
            {
                StartStoryFoodPirateFlee("Mia_Event_Story_MeatSmell_FullLeave");
            }
            return consumedNutrition;
        }
        private Thing FindBestFoodForPirate(IntVec3 from)
        {
            if (map?.listerThings == null) return null;

            Thing best = null;
            float bestScore = float.MinValue;
            Area home = map.areaManager?.Home;
            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (!IsFoodPirateFoodValid(thing)) continue;
                float score = -from.DistanceToSquared(thing.Position);
                if (home != null && thing.Position.InBounds(map) && home[thing.Position])
                {
                    score += 140f;
                }
                score += Mathf.Min(80f, thing.stackCount * 3f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = thing;
                }
            }
            return best;
        }
        private bool IsFoodPirateFoodValid(Thing thing)
        {
            if (thing == null || thing.Destroyed || !thing.Spawned || thing.Map != map || thing.stackCount <= 0) return false;
            if (thing.def == null || thing.def.ingestible == null || !thing.def.IsNutritionGivingIngestible) return false;
            if (!thing.def.ingestible.HumanEdible) return false;
            Area home = map?.areaManager?.Home;
            if (home != null && home.TrueCount > 0 && thing.Position.InBounds(map) && !home[thing.Position]) return false;
            return !thing.IsForbidden(Faction.OfPlayer);
        }
        private void ResetStoryFoodPirateState()
        {
            comedyFoodPiratePawn = null;
            comedyFoodPirateTargetFood = null;
            comedyFoodPirateTargetCell = IntVec3.Invalid;
            comedyFoodPirateFleeing = false;
            comedyFoodPirateSpawnTick = -1;
            comedyFoodPirateNextActionTick = -1;
            comedyFoodPirateNextEatTick = -1;
            comedyFoodPirateNextDodgeFxTick = -1;
            comedyFoodPirateConsumedNutrition = 0f;
            comedyFoodPirateEatAnimEndTick = -1;
        }
        private void UpdateComedyPainSphereEvent()
        {
            if (comedyPainSpherePawn == null || comedyPainSpherePawn.Destroyed || comedyPainSpherePawn.Map != map)
            {
                comedyPainSpherePawn = null;
                comedyPainSphereTargetCell = IntVec3.Invalid;
                comedyPainSphereNextMoveTick = -1;
                comedyPainSphereSpawnTick = -1;
                comedyPainSphereLastActivityLevel = -1f;
                comedyPainSphereSuppressingTicks = 0;
                return;
            }

            MaintainComedyPainSphereInvincible(comedyPainSpherePawn);
            MaintainComedyPainSpherePassive(comedyPainSpherePawn);

            CompActivity activityComp = comedyPainSpherePawn.TryGetComp<CompActivity>();
            if (activityComp == null)
            {
                comedyPainSphereLastActivityLevel = -1f;
                comedyPainSphereSuppressingTicks = 0;
                return;
            }

            float currentActivity = activityComp.ActivityLevel;
            if (comedyPainSphereLastActivityLevel < 0f)
            {
                comedyPainSphereLastActivityLevel = currentActivity;
                comedyPainSphereSuppressingTicks = 0;
                return;
            }

            if (IsComedyPainSphereBeingSuppressed())
            {
                comedyPainSphereSuppressingTicks++;
                if (comedyPainSphereSuppressingTicks >= ComedyPainSphereSuppressTriggerTicks)
                {
                    CompleteComedyPainSphereEvent();
                    return;
                }
            }
            else
            {
                comedyPainSphereSuppressingTicks = 0;
            }

            comedyPainSphereLastActivityLevel = currentActivity;
        }
        private void UpdateComedyChaosEvents()
        {
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            UpdateComedyCupidPairs(ticksNow);
            UpdateComedySlipEvent(ticksNow);
            UpdateComedyToeStubEvent(ticksNow);
            UpdateComedyIronChefEvent(ticksNow);
        }
        private void UpdateComedyCupidPairs(int ticksNow)
        {
            if (comedyCupidPairs == null || comedyCupidPairs.Count == 0) return;
            for (int i = comedyCupidPairs.Count - 1; i >= 0; i--)
            {
                ComedyCupidPair pair = comedyCupidPairs[i];
                if (pair == null ||
                    !pair.IsValid ||
                    pair.endTick <= ticksNow ||
                    pair.first.Destroyed ||
                    pair.second.Destroyed ||
                    pair.first.Dead ||
                    pair.second.Dead)
                {
                    comedyCupidPairs.RemoveAt(i);
                }
            }
        }
        private void UpdateComedySlipEvent(int ticksNow)
        {
            UpdateComedySlipSlide(ticksNow);

            if (comedySlipEndTick <= 0 || ticksNow > comedySlipEndTick)
            {
                comedySlipEndTick = -1;
                comedySlipNextCheckTick = -1;
                comedySlipTriggered = false;
                return;
            }
            if (comedySlipTriggered) return;
            if (comedySlipNextCheckTick > ticksNow) return;

            comedySlipNextCheckTick = ticksNow + ComedySlipCheckIntervalTicks;
            if (!Rand.Chance(ComedyReactionChance)) return;
            List<Pawn> candidates = GetComedyColonists()
                .Where(p => p.pather?.MovingNow == true && p != comedySlipSlidingPawn)
                .ToList();
            if (candidates.Count == 0) return;
            Pawn pawn = candidates.RandomElementByWeight(p => Mathf.Max(0.1f, p.GetStatValue(StatDefOf.MoveSpeed, true)));
            if (pawn == null) return;

            IntVec3 dir = pawn.pather.nextCell - pawn.Position;
            if (dir.x == 0 && dir.z == 0)
            {
                IntVec3 fallback = pawn.CurJob?.targetA.IsValid == true ? pawn.CurJob.targetA.Cell - pawn.Position : IntVec3.Invalid;
                if (fallback.IsValid)
                {
                    dir = fallback;
                }
            }
            if (dir.x == 0 && dir.z == 0) return;

            int slideDist = ComedySlipFixedDistance;
            IntVec3 step = new IntVec3(Math.Sign(dir.x), 0, Math.Sign(dir.z));
            if (step.x == 0 && step.z == 0) return;

            try
            {
                pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced);
            }
            catch
            {
            }

            StartComedySlipSlide(pawn, step, slideDist, ticksNow);
            comedySlipTriggered = true;
            comedySlipEndTick = -1;
            comedySlipNextCheckTick = -1;
            Messages.Message("Mia_Event_Comedy_SlipTriggered".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.NeutralEvent, false);
        }
        private void UpdateComedyToeStubEvent(int ticksNow)
        {
            if (comedyToeStubEndTick <= 0 || ticksNow > comedyToeStubEndTick)
            {
                comedyToeStubEndTick = -1;
                comedyToeStubNextCheckTick = -1;
                return;
            }
            if (comedyToeStubNextCheckTick > ticksNow) return;

            comedyToeStubNextCheckTick = ticksNow + 45;
            if (!Rand.Chance(ComedyReactionChance)) return;
            List<Pawn> candidates = GetComedyColonists()
                .Where(p => p.pather?.MovingNow == true)
                .InRandomOrder()
                .ToList();
            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn pawn = candidates[i];
                if (!TryFindToeStubFurnitureNear(pawn, out Building furniture)) continue;

                furniture.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 10f, instigator: pawn));
                pawn.stances?.stunner?.StunFor(600, pawn);
                ApplyComedyToePain(pawn);

                ThoughtDef toePain = DefDatabase<ThoughtDef>.GetNamedSilentFail("StubbedToe");
                if (toePain != null)
                {
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(toePain);
                }

                Messages.Message("Mia_Event_Comedy_ToeStubTriggered".Translate(pawn.LabelShort, furniture.LabelNoCount), pawn, MessageTypeDefOf.NegativeEvent, false);
                return;
            }
        }
        private void UpdateComedyIronChefEvent(int ticksNow)
        {
            if (comedyIronChefEndTick <= 0 || ticksNow > comedyIronChefEndTick)
            {
                comedyIronChefEndTick = -1;
                comedyIronChefNextCheckTick = -1;
                return;
            }
            if (comedyIronChefNextCheckTick > ticksNow) return;

            comedyIronChefNextCheckTick = ticksNow + 60;
            if (!Rand.Chance(ComedyReactionChance)) return;
            List<Pawn> candidates = GetComedyColonists()
                .Where(IsCookingNow)
                .InRandomOrder()
                .ToList();
            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn pawn = candidates[i];
                IntVec3 fireCell = pawn.Position;
                Thing billGiver = pawn.CurJob?.targetA.Thing;
                if (billGiver != null && billGiver.Spawned && billGiver.Map == map)
                {
                    fireCell = billGiver.Position;
                }

                bool started = FireUtility.TryStartFireIn(fireCell, map, Rand.Range(0.35f, 0.75f), pawn);
                if (!started)
                {
                    for (int j = 0; j < GenAdj.CardinalDirections.Length; j++)
                    {
                        IntVec3 alt = fireCell + GenAdj.CardinalDirections[j];
                        if (!alt.InBounds(map)) continue;
                        if (FireUtility.TryStartFireIn(alt, map, Rand.Range(0.35f, 0.75f), pawn))
                        {
                            started = true;
                            break;
                        }
                    }
                }
                if (!started) continue;

                Messages.Message("Mia_Event_Comedy_IronChefTriggered".Translate(pawn.LabelShort), pawn, MessageTypeDefOf.NegativeEvent, false);
                return;
            }
        }
        private IEnumerable<Pawn> GetComedyColonists()
        {
            if (map?.mapPawns?.FreeColonistsSpawned == null)
            {
                return Enumerable.Empty<Pawn>();
            }
            return map.mapPawns.FreeColonistsSpawned.Where(IsComedyPawnEligible);
        }
        private bool HasActiveCupidPair(Pawn first, Pawn second, int ticksNow)
        {
            if (first == null || second == null || first == second || comedyCupidPairs == null) return false;
            for (int i = 0; i < comedyCupidPairs.Count; i++)
            {
                ComedyCupidPair pair = comedyCupidPairs[i];
                if (pair == null || pair.endTick <= ticksNow || !pair.IsValid) continue;
                if ((pair.first == first && pair.second == second) || (pair.first == second && pair.second == first))
                {
                    return true;
                }
            }
            return false;
        }
        private void AddOrRefreshComedyCupidPair(Pawn first, Pawn second, int endTick)
        {
            if (first == null || second == null || first == second) return;
            if (comedyCupidPairs == null)
            {
                comedyCupidPairs = new List<ComedyCupidPair>();
            }
            for (int i = 0; i < comedyCupidPairs.Count; i++)
            {
                ComedyCupidPair pair = comedyCupidPairs[i];
                if (pair == null || !pair.IsValid) continue;
                if ((pair.first == first && pair.second == second) || (pair.first == second && pair.second == first))
                {
                    pair.endTick = Mathf.Max(pair.endTick, endTick);
                    return;
                }
            }
            comedyCupidPairs.Add(new ComedyCupidPair(first, second, endTick));
        }
        private bool IsComedyPawnEligible(Pawn pawn)
        {
            return pawn != null
                && pawn.Spawned
                && pawn.Map == map
                && pawn.RaceProps?.Humanlike == true
                && !pawn.Dead
                && !pawn.Downed
                && !(pawn.stances?.stunner?.Stunned ?? false);
        }
        private bool IsCookingNow(Pawn pawn)
        {
            Job job = pawn?.CurJob;
            if (job == null || job.def != JobDefOf.DoBill) return false;
            SkillDef workSkill = job.bill?.recipe?.workSkill;
            return workSkill == SkillDefOf.Cooking || workSkill?.defName == "Cooking";
        }
        private bool TryFindToeStubFurnitureNear(Pawn pawn, out Building furniture)
        {
            furniture = null;
            if (pawn == null || !pawn.Spawned || map == null) return false;

            List<IntVec3> bases = new List<IntVec3> { pawn.Position };
            if (pawn.pather != null && pawn.pather.nextCell.IsValid)
            {
                bases.Add(pawn.pather.nextCell);
            }

            for (int i = 0; i < bases.Count; i++)
            {
                IntVec3 baseCell = bases[i];
                for (int j = 0; j < GenAdj.AdjacentCellsAndInside.Length; j++)
                {
                    IntVec3 cell = baseCell + GenAdj.AdjacentCellsAndInside[j];
                    if (!cell.InBounds(map)) continue;
                    List<Thing> things = cell.GetThingList(map);
                    for (int k = 0; k < things.Count; k++)
                    {
                        if (things[k] is Building b && IsToeStubFurniture(b))
                        {
                            furniture = b;
                            return true;
                        }
                    }
                }
            }
            return false;
        }
        private void ResetComedySlipSlideState()
        {
            comedySlipSlidingPawn = null;
            comedySlipSlideDirection = IntVec3.Invalid;
            comedySlipSlideRemainingSteps = 0;
            comedySlipSlideNextTick = -1;
            comedySlipSpinStep = 0;
        }
        private void StartComedySlipSlide(Pawn pawn, IntVec3 step, int slideDist, int ticksNow)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map != map)
            {
                return;
            }
            if ((step.x == 0 && step.z == 0) || slideDist <= 0)
            {
                return;
            }

            comedySlipSlidingPawn = pawn;
            comedySlipSlideDirection = step;
            comedySlipSlideRemainingSteps = slideDist;
            comedySlipSlideNextTick = ticksNow;
            comedySlipSpinStep = 0;
            ApplyComedySlipSpin(pawn);
        }
        private void UpdateComedySlipSlide(int ticksNow)
        {
            if (comedySlipSlidingPawn == null) return;
            if (comedySlipSlidingPawn.Destroyed || comedySlipSlidingPawn.Dead || !comedySlipSlidingPawn.Spawned || comedySlipSlidingPawn.Map != map)
            {
                ResetComedySlipSlideState();
                return;
            }
            if (comedySlipSlideNextTick > ticksNow) return;
            if (comedySlipSlideRemainingSteps <= 0)
            {
                ResetComedySlipSlideState();
                return;
            }

            comedySlipSlideNextTick = ticksNow + ComedySlipSlideStepIntervalTicks;
            Pawn pawn = comedySlipSlidingPawn;
            IntVec3 next = pawn.Position + comedySlipSlideDirection;
            if (!CanComedySlipSlideThrough(pawn, next))
            {
                FinishComedySlipSlide(pawn, collided: true);
                return;
            }

            pawn.Position = next;
            pawn.Notify_Teleported(endCurrentJob: false);
            pawn.pather?.StopDead();
            ApplyComedySlipSpin(pawn);
            FleckMaker.ThrowDustPuffThick(pawn.DrawPos, map, 0.34f, new Color(0.9f, 0.9f, 1f));
            comedySlipSlideRemainingSteps--;
            if (comedySlipSlideRemainingSteps <= 0)
            {
                FinishComedySlipSlide(pawn, collided: false);
            }
        }
        private bool CanComedySlipSlideThrough(Pawn pawn, IntVec3 next)
        {
            if (map == null || pawn == null) return false;
            if (!next.InBounds(map) || !next.Walkable(map)) return false;

            List<Thing> things = next.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Pawn otherPawn && otherPawn != pawn && !otherPawn.Destroyed && !otherPawn.Dead)
                {
                    return false;
                }
            }
            return true;
        }
        private void ApplyComedySlipSpin(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;
            IntVec3 forward = comedySlipSlideDirection;
            if (forward.x == 0 && forward.z == 0)
            {
                forward = IntVec3.North;
            }
            IntVec3 backward = new IntVec3(-forward.x, 0, -forward.z);
            IntVec3 lookDir = (comedySlipSpinStep % 2 == 0) ? forward : backward;
            comedySlipSpinStep++;
            pawn.rotationTracker?.FaceCell(pawn.Position + lookDir);
        }
        private void FinishComedySlipSlide(Pawn pawn, bool collided)
        {
            if (pawn != null && !pawn.Destroyed && !pawn.Dead)
            {
                pawn.pather?.StopDead();
                if (collided)
                {
                    pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, ComedySlipSlideCollisionDamage, instigator: pawn));
                    pawn.stances?.stunner?.StunFor(ComedySlipSlideCollisionStunTicks, pawn);
                    FleckMaker.ThrowAirPuffUp(pawn.DrawPos, map);
                }
            }
            ResetComedySlipSlideState();
        }
        private static void ApplyComedyCupidMemory(Pawn pawn, Pawn otherPawn)
        {
            if (pawn == null || otherPawn == null || pawn == otherPawn) return;
            ThoughtDef thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail("Mia_ComedyPerfectMatchMemory");
            if (thoughtDef == null) return;
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thoughtDef, otherPawn);
        }
        private static void ThrowCupidBubbleEffect(Pawn pawn)
        {
            if (pawn?.MapHeld == null) return;
            for (int i = 0; i < 8; i++)
            {
                Vector3 loc = pawn.DrawPos + new Vector3(Rand.Range(-0.5f, 0.5f), 0f, Rand.Range(-0.5f, 0.5f));
                FleckCreationData data = FleckMaker.GetDataStatic(loc, pawn.MapHeld, FleckDefOf.AirPuff, Rand.Range(0.8f, 1.25f));
                data.instanceColor = new Color(1f, 0.5f, 0.78f, 0.9f);
                pawn.MapHeld.flecks.CreateFleck(data);
            }
        }
        private static void ApplyComedyToePain(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;
            HediffDef toePainDef = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_ComedyToePain");
            if (toePainDef == null) return;

            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(toePainDef);
            if (existing != null)
            {
                pawn.health.RemoveHediff(existing);
            }
            pawn.health.AddHediff(toePainDef);
        }
        private static bool IsToeStubFurniture(Building building)
        {
            if (building == null || building.Destroyed) return false;
            if (building is Building_Door) return false;

            ThingDef def = building.def;
            if (def?.building == null || !def.useHitPoints) return false;
            if (def.building.isNaturalRock || def.IsSmoothed) return false;

            if (def.IsBed || def.IsTable || def.building.isSittable) return true;
            string defName = def.defName ?? string.Empty;
            return defName.Contains("Chair")
                   || defName.Contains("Table")
                   || defName.Contains("Stool")
                   || defName.Contains("Dresser")
                   || defName.Contains("Shelf")
                   || defName.Contains("Bed");
        }
        private void CompleteComedyPainSphereEvent()
        {
            if (map == null) return;
            IntVec3 dropCell = comedyPainSpherePawn != null && comedyPainSpherePawn.Spawned
                ? comedyPainSpherePawn.Position
                : comedyPainSphereTargetCell;
            if (!dropCell.IsValid)
            {
                dropCell = DropSafetyUtility.GetSafeDropCenter(map);
            }

            if (comedyPainSpherePawn != null && !comedyPainSpherePawn.Destroyed)
            {
                if (comedyPainSpherePawn.Corpse != null && !comedyPainSpherePawn.Corpse.Destroyed)
                {
                    comedyPainSpherePawn.Corpse.Destroy(DestroyMode.Vanish);
                }
                comedyPainSpherePawn.Destroy(DestroyMode.Vanish);
            }

            comedyPainSpherePawn = null;
            comedyPainSphereTargetCell = IntVec3.Invalid;
            comedyPainSphereNextMoveTick = -1;
            comedyPainSphereSpawnTick = -1;
            comedyPainSphereLastActivityLevel = -1f;
            comedyPainSphereSuppressingTicks = 0;

            GenExplosion.DoExplosion(dropCell, map, 2.2f, DamageDefOf.Bomb, null, damAmount: 0, armorPenetration: 0f, chanceToStartFire: 0f);

            ThingDef chocolateDef = ThingDefOf.Chocolate ?? DefDatabase<ThingDef>.GetNamedSilentFail("Chocolate");
            if (chocolateDef != null)
            {
                Thing chocolate = ThingMaker.MakeThing(chocolateDef);
                chocolate.stackCount = 32;
                GenPlace.TryPlaceThing(chocolate, dropCell, map, ThingPlaceMode.Near);
            }

            Find.LetterStack.ReceiveLetter("Mia_Event_Comedy_PainSphere".Translate(), "Mia_Event_Comedy_PainSphereDesc".Translate(), LetterDefOf.PositiveEvent, MapCenterLookTargets());
            Messages.Message("Mia_Event_Comedy_PainSphereSuccess".Translate(), MessageTypeDefOf.PositiveEvent, false);
        }
        private IntVec3 ResolveComedyPainSphereTargetCell()
        {
            if (map == null) return IntVec3.Invalid;

            var interestComp = Current.Game?.GetComponent<GameComponent_MiaInterest>();
            Pawn favored = interestComp?.favoredPawn;
            if (favored != null && favored.Spawned && favored.Map == map && !favored.Dead)
            {
                return favored.Position;
            }
            if (TryGetHighestValueRoomCell(out IntVec3 roomCell))
            {
                return roomCell;
            }
            return map.Center;
        }
        private bool TryGetHighestValueRoomCell(out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map?.listerThings == null) return false;

            Dictionary<Room, float> roomValues = new Dictionary<Room, float>();
            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (thing == null || !thing.Spawned || thing.Destroyed || thing is Pawn) continue;
                Room room = thing.GetRoom();
                if (room == null || room.PsychologicallyOutdoors || room.TouchesMapEdge) continue;

                float value = Mathf.Max(0f, thing.MarketValue) * Mathf.Max(1, thing.stackCount);
                if (value <= 0.01f) continue;

                if (roomValues.TryGetValue(room, out float existing))
                {
                    roomValues[room] = existing + value;
                }
                else
                {
                    roomValues.Add(room, value);
                }
            }
            if (roomValues.Count == 0) return false;

            Room bestRoom = null;
            float bestValue = -1f;
            foreach (var kvp in roomValues)
            {
                if (kvp.Value > bestValue)
                {
                    bestValue = kvp.Value;
                    bestRoom = kvp.Key;
                }
            }
            if (bestRoom == null) return false;

            foreach (IntVec3 roomCell in bestRoom.Cells)
            {
                if (roomCell.Standable(map) && !roomCell.Fogged(map))
                {
                    cell = roomCell;
                    return true;
                }
            }
            return false;
        }
        private static void MaintainComedyPainSphereInvincible(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;
            if (pawn.Dead)
            {
                try
                {
                    ResurrectionUtility.TryResurrect(pawn);
                }
                catch
                {
                }
                return;
            }

            List<Hediff> hediffs = pawn.health?.hediffSet?.hediffs;
            if (hediffs == null) return;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff hediff = hediffs[i];
                if (hediff is Hediff_Injury injury)
                {
                    injury.Heal(9999f);
                }
                else if (hediff.Bleeding)
                {
                    try
                    {
                        pawn.health.RemoveHediff(hediff);
                    }
                    catch
                    {
                    }
                }
            }
        }
        private static void MaintainComedyPainSpherePassive(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed) return;
            try
            {
                pawn.jobs?.StopAll();
            }
            catch
            {
            }
        }
        private bool MoveComedyPainSphereStep()
        {
            if (comedyPainSpherePawn == null || comedyPainSpherePawn.Destroyed || !comedyPainSpherePawn.Spawned) return false;
            if (!comedyPainSphereTargetCell.IsValid) return false;

            IntVec3 current = comedyPainSpherePawn.Position;
            IntVec3 bestCell = current;
            float bestDist = current.DistanceToSquared(comedyPainSphereTargetCell);

            OpenDoorsNearCell(current, comedyPainSpherePawn);
            if (!TryFindComedyPainSphereStrideCell(current, ref bestCell, ref bestDist) &&
                !TryFindComedyPainSpherePhaseCell(current, out bestCell))
            {
                return false;
            }
            if (bestCell == current) return false;

            comedyPainSpherePawn.DeSpawn();
            GenSpawn.Spawn(comedyPainSpherePawn, bestCell, map);
            OpenDoorsNearCell(bestCell, comedyPainSpherePawn);
            return true;
        }
        private bool TryFindComedyPainSphereStrideCell(IntVec3 current, ref IntVec3 bestCell, ref float bestDist)
        {
            if (map == null || comedyPainSpherePawn == null || comedyPainSpherePawn.Destroyed) return false;
            if (!comedyPainSphereTargetCell.IsValid) return false;

            bool found = false;
            IntVec3 toTarget = comedyPainSphereTargetCell - current;
            int radialCount = GenRadial.NumCellsInRadius(ComedyPainSphereStrideRadius);
            for (int i = 0; i < radialCount; i++)
            {
                IntVec3 candidate = ClampCellForPawnSize(current + GenRadial.RadialPattern[i], comedyPainSpherePawn);
                if (candidate == current) continue;
                if (!CanPlaceComedyPainSphereAt(candidate, comedyPainSpherePawn, requireAllRotations: true)) continue;

                IntVec3 toCandidate = candidate - current;
                int forwardDot = toCandidate.x * toTarget.x + toCandidate.z * toTarget.z;
                if (forwardDot <= 0) continue;

                Building edifice = candidate.GetEdifice(map);
                if (edifice is Building_Door door && !door.Destroyed)
                {
                    TrySetDoorState(door, true, comedyPainSpherePawn);
                }

                float dist = candidate.DistanceToSquared(comedyPainSphereTargetCell);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestCell = candidate;
                    found = true;
                }
            }
            return found;
        }
        private bool TryFindComedyPainSpherePhaseCell(IntVec3 current, out IntVec3 bestCell)
        {
            bestCell = IntVec3.Invalid;
            if (map == null || comedyPainSpherePawn == null || comedyPainSpherePawn.Destroyed) return false;
            if (!comedyPainSphereTargetCell.IsValid) return false;

            float currentDist = current.DistanceToSquared(comedyPainSphereTargetCell);
            float bestDist = currentDist;
            IntVec3 toTarget = comedyPainSphereTargetCell - current;
            int radialCount = GenRadial.NumCellsInRadius(ComedyPainSpherePhaseRadius);

            for (int i = 0; i < radialCount; i++)
            {
                IntVec3 candidate = ClampCellForPawnSize(current + GenRadial.RadialPattern[i], comedyPainSpherePawn);
                if (candidate == current) continue;
                if (!CanPlaceComedyPainSphereAt(candidate, comedyPainSpherePawn, requireAllRotations: true)) continue;

                IntVec3 toCandidate = candidate - current;
                int forwardDot = toCandidate.x * toTarget.x + toCandidate.z * toTarget.z;
                if (forwardDot <= 0) continue;

                float dist = candidate.DistanceToSquared(comedyPainSphereTargetCell);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestCell = candidate;
                }
            }
            return bestCell.IsValid;
        }
        private bool TryFindComedyPainSphereSpawnCell(Pawn pawn, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null || pawn == null) return false;

            if (TryFindComedyPainSphereNearColonists(pawn, out IntVec3 nearColonistCell))
            {
                cell = nearColonistCell;
                return true;
            }

            for (int i = 0; i < 120; i++)
            {
                if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out IntVec3 edgeCell))
                {
                    break;
                }
                IntVec3 adjusted = PushComedyPainSphereInsideFromEdge(edgeCell, pawn);
                if (IsComedyPainSphereOutdoorSpawnCell(adjusted, pawn))
                {
                    cell = adjusted;
                    return true;
                }
            }

            if (CellFinder.TryFindRandomCell(map, c => IsComedyPainSphereOutdoorSpawnCell(c, pawn), out IntVec3 fallback))
            {
                cell = fallback;
                return true;
            }
            return false;
        }
        private bool TryFindComedyPainSphereNearColonists(Pawn pawn, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null || pawn == null) return false;

            IntVec3 anchor = GetAnimeVisitorAnchorCell();
            if (anchor.IsValid && anchor.InBounds(map))
            {
                if (CellFinder.TryFindRandomCellNear(anchor, map, 24, c => IsComedyPainSphereOutdoorSpawnCell(c, pawn), out IntVec3 nearAnchor))
                {
                    cell = nearAnchor;
                    return true;
                }

                IntVec3 clampedAnchor = ClampCellForPawnSize(anchor, pawn);
                if (IsComedyPainSphereOutdoorSpawnCell(clampedAnchor, pawn))
                {
                    cell = clampedAnchor;
                    return true;
                }
            }

            List<Pawn> colonists = map.mapPawns?.FreeColonistsSpawned;
            if (colonists != null && colonists.Count > 0)
            {
                for (int i = 0; i < Mathf.Min(24, colonists.Count * 4); i++)
                {
                    Pawn colonist = colonists.RandomElement();
                    if (colonist == null || !colonist.Spawned || colonist.Map != map) continue;

                    if (CellFinder.TryFindRandomCellNear(colonist.Position, map, 18, c => IsComedyPainSphereOutdoorSpawnCell(c, pawn), out IntVec3 nearPawn))
                    {
                        cell = nearPawn;
                        return true;
                    }
                }
            }

            return false;
        }
        private bool IsComedyPainSphereOutdoorSpawnCell(IntVec3 cell, Pawn pawn)
        {
            if (map == null || pawn == null) return false;
            if (!cell.InBounds(map) || cell.Fogged(map)) return false;
            if (!CanPlaceComedyPainSphereAt(cell, pawn, requireAllRotations: true)) return false;

            for (int i = 0; i < 4; i++)
            {
                CellRect rect = GenAdj.OccupiedRect(cell, new Rot4(i), pawn.def.size);
                foreach (IntVec3 occupiedCell in rect)
                {
                    if (!occupiedCell.InBounds(map)) return false;
                    if (occupiedCell.Roofed(map)) return false;
                    Room room = occupiedCell.GetRoom(map);
                    if (room != null && !room.PsychologicallyOutdoors) return false;
                }
            }

            return true;
        }
        private bool IsComedyPainSphereBeingSuppressed()
        {
            if (map?.mapPawns?.FreeColonistsSpawned == null
                || comedyPainSpherePawn == null
                || comedyPainSpherePawn.Destroyed
                || !comedyPainSpherePawn.Spawned)
            {
                return false;
            }

            CellRect sphereRect = GenAdj.OccupiedRect(comedyPainSpherePawn.Position, comedyPainSpherePawn.Rotation, comedyPainSpherePawn.def.size);
            CellRect suppressionRangeRect = sphereRect.ExpandedBy(1);
            Building_HoldingPlatform heldPlatform = comedyPainSpherePawn.TryGetComp<CompHoldingPlatformTarget>()?.HeldPlatform;

            for (int i = 0; i < map.mapPawns.FreeColonistsSpawned.Count; i++)
            {
                Pawn pawn = map.mapPawns.FreeColonistsSpawned[i];
                if (pawn == null || pawn.Destroyed || pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;

                Job job = pawn?.CurJob;
                if (job?.def == null) continue;

                bool isSuppressionJob = job.def.defName == "ActivitySuppression"
                    || job.def.driverClass?.Name == "JobDriver_ActivitySuppression";
                if (!isSuppressionJob) continue;

                Thing targetA = job.targetA.Thing;
                Thing targetB = job.targetB.Thing;
                Thing targetC = job.targetC.Thing;

                bool targetsPainSphere = targetA == comedyPainSpherePawn || targetB == comedyPainSpherePawn || targetC == comedyPainSpherePawn;
                bool targetsHeldPlatform = heldPlatform != null && (targetA == heldPlatform || targetB == heldPlatform || targetC == heldPlatform);
                if (!targetsPainSphere && !targetsHeldPlatform) continue;

                if (pawn.pather?.MovingNow == true) continue;
                if (!suppressionRangeRect.Contains(pawn.Position)) continue;

                return true;
            }
            return false;
        }
        private IntVec3 ClampCellForPawnSize(IntVec3 cell, Pawn pawn)
        {
            if (map == null || pawn == null) return cell;
            IntVec2 size = pawn.def?.size ?? IntVec2.One;
            int maxX = Mathf.Max(0, map.Size.x - size.x);
            int maxZ = Mathf.Max(0, map.Size.z - size.z);
            int clampedX = Mathf.Clamp(cell.x, 0, maxX);
            int clampedZ = Mathf.Clamp(cell.z, 0, maxZ);
            return new IntVec3(clampedX, 0, clampedZ);
        }
        private IntVec3 PushComedyPainSphereInsideFromEdge(IntVec3 cell, Pawn pawn)
        {
            if (map == null || pawn == null) return cell;
            IntVec2 size = pawn.def?.size ?? IntVec2.One;
            int margin = Mathf.Max(size.x, size.z) / 2;
            int minX = margin;
            int minZ = margin;
            int maxX = map.Size.x - 1 - margin;
            int maxZ = map.Size.z - 1 - margin;
            return new IntVec3(Mathf.Clamp(cell.x, minX, maxX), 0, Mathf.Clamp(cell.z, minZ, maxZ));
        }
        private bool CanPlaceComedyPainSphereAt(IntVec3 cell, Pawn pawn, bool requireAllRotations = false)
        {
            if (map == null || pawn == null) return false;
            if (requireAllRotations)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!CanPlaceComedyPainSphereAtRotation(cell, pawn, new Rot4(i))) return false;
                }
                return true;
            }
            return CanPlaceComedyPainSphereAtRotation(cell, pawn, pawn.Rotation);
        }
        private bool CanPlaceComedyPainSphereAtRotation(IntVec3 cell, Pawn pawn, Rot4 rot)
        {
            if (map == null || pawn == null) return false;
            CellRect rect = GenAdj.OccupiedRect(cell, rot, pawn.def.size);
            if (!rect.InBounds(map)) return false;
            foreach (IntVec3 c in rect.Cells)
            {
                if (!c.Standable(map) || !c.Walkable(map) || c.Fogged(map))
                {
                    return false;
                }
            }
            return true;
        }
        private void OpenDoorsNearCell(IntVec3 center, Pawn opener)
        {
            if (map == null || !center.IsValid || !center.InBounds(map)) return;
            for (int i = 0; i < GenAdj.AdjacentCellsAndInside.Length; i++)
            {
                IntVec3 c = center + GenAdj.AdjacentCellsAndInside[i];
                if (!c.InBounds(map)) continue;
                List<Thing> things = c.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    if (things[j] is Building_Door door && !door.Destroyed)
                    {
                        TrySetDoorState(door, true, opener);
                    }
                }
            }
        }
        private void TriggerHorrorEvent()
        {
            bool allowAnomalyEvents = ModsConfig.AnomalyActive && MiaSettings.enableHorrorAnomaly;
            var candidates = new List<string> { "Horror_MentalBreak", "Horror_Mist", "Horror_WhosThere", "Horror_NightOfDead", "Horror_FleshMutation", "Horror_Abyss" };
            if (!allowAnomalyEvents)
            {
                candidates.Remove("Horror_NightOfDead");
                candidates.Remove("Horror_Abyss");
            }
            if (!lastSetEventName.NullOrEmpty())
            {
                candidates.Remove(lastSetEventName);
                if (candidates.Count == 0)
                {
                    candidates.Add("Horror_MentalBreak");
                    candidates.Add("Horror_Mist");
                    candidates.Add("Horror_WhosThere");
                    if (allowAnomalyEvents) candidates.Add("Horror_NightOfDead");
                    candidates.Add("Horror_FleshMutation");
                    if (allowAnomalyEvents) candidates.Add("Horror_Abyss");
                }
            }
            for (int i = 0; i < 3 && candidates.Count > 0; i++)
            {
                string chosen = candidates.RandomElement();
                if (chosen == "Horror_Mist")
                {
                    TriggerHorrorMistEvent();
                    lastSetEventName = "Horror_Mist";
                    return;
                }
                if (chosen == "Horror_WhosThere")
                {
                    if (TriggerHorrorWhosThereEvent())
                    {
                        lastSetEventName = "Horror_WhosThere";
                        return;
                    }
                    candidates.Remove(chosen);
                    continue;
                }
                if (chosen == "Horror_NightOfDead")
                {
                    if (TriggerHorrorNightOfDeadEvent())
                    {
                        lastSetEventName = "Horror_NightOfDead";
                        return;
                    }
                    candidates.Remove(chosen);
                    continue;
                }
                if (chosen == "Horror_FleshMutation")
                {
                    if (TriggerHorrorFleshMutationEvent())
                    {
                        lastSetEventName = "Horror_FleshMutation";
                        return;
                    }
                    candidates.Remove(chosen);
                    continue;
                }
                if (chosen == "Horror_Abyss")
                {
                    if (TriggerHorrorAbyssEvent())
                    {
                        lastSetEventName = "Horror_Abyss";
                        return;
                    }
                    candidates.Remove(chosen);
                    continue;
                }
                Pawn p = AdultsOnly.RandomElementWithFallback();
                if (p != null && !p.InMentalState)
                {
                    if (!p.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_OwnRoom, "Mia_Event_Horror".Translate(), true, false, false, null, false))
                    {
                        p.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_Sad, "Mia_Event_Horror".Translate(), true, false, false, null, false);
                    }
                    Find.LetterStack.ReceiveLetter("Mia_Event_Horror".Translate(), "Mia_Event_HorrorDesc".Translate(p.LabelShort), LetterDefOf.NegativeEvent, p);
                }
                lastSetEventName = "Horror_MentalBreak";
                return;
            }
        }
        private bool TriggerHorrorMentalBreakEvent()
        {
            Pawn p = AdultsOnly.RandomElementWithFallback();
            if (p == null || p.InMentalState) return false;
            if (!p.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_OwnRoom, "Mia_Event_Horror".Translate(), true, false, false, null, false))
            {
                p.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Wander_Sad, "Mia_Event_Horror".Translate(), true, false, false, null, false);
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_Horror".Translate(), "Mia_Event_HorrorDesc".Translate(p.LabelShort), LetterDefOf.NegativeEvent, p);
            return true;
        }
        private bool TriggerHorrorWhosThereEvent()
        {
            if (map == null) return false;
            List<Building_Door> doors = GetResidentialDoors(map);
            if (doors.Count == 0) return false;
            Pawn pawnFallback = map.mapPawns?.FreeColonistsSpawned?.RandomElementWithFallback()
                ?? map.mapPawns?.AllPawnsSpawned?.RandomElementWithFallback();
            int ticksNow = Find.TickManager.TicksGame;
            whosThereEndTick = ticksNow + Mathf.RoundToInt(3f * 2500f);
            whosThereNextToggleTick = ticksNow;
            ThoughtDef fear = DefDatabase<ThoughtDef>.GetNamedSilentFail("Mia_HorrorWhosThere");
            if (fear != null && map.mapPawns?.FreeColonistsSpawned != null)
            {
                foreach (var p in AdultsOnly)
                {
                    p.needs?.mood?.thoughts?.memories?.TryGainMemory(fear);
                }
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_Horror_WhosThere".Translate(), "Mia_Event_Horror_WhosThereDesc".Translate(), LetterDefOf.NegativeEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerHorrorFleshMutationEvent()
        {
            if (map?.mapPawns?.FreeColonistsSpawned == null || map.mapPawns.FreeColonistsSpawnedCount == 0) return false;
            Pawn target = AdultsOnly.RandomElementWithFallback();
            if (target == null)
            {
                target = map.mapPawns.FreeColonistsSpawned.RandomElementWithFallback();
            }
            if (target?.health?.hediffSet == null) return false;
            HediffDef def = PickHorrorMutationDef(target);
            if (def == null) return false;
            if (!TryApplyMutationHediff(target, def))
            {
                HediffDef fallback = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_Horror_FleshMutation");
                if (fallback == null || !TryApplyMutationHediff(target, fallback)) return false;
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_Horror_FleshMutation".Translate(), "Mia_Event_Horror_FleshMutationDesc".Translate(target.LabelShort), LetterDefOf.NegativeEvent, new LookTargets(target));
            return true;
        }
        private bool TriggerHorrorAbyssEvent()
        {
            if (!ModsConfig.AnomalyActive) return false;
            if (!MiaSettings.enableHorrorAnomaly) return false;
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_AbyssFragment");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 3 * 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            return true;
        }
        private static HediffDef PickHorrorMutationDef(Pawn target)
        {
            if (target?.health?.hediffSet == null) return null;
            if (ModsConfig.AnomalyActive && MiaSettings.enableHorrorAnomaly)
            {
                var options = new List<HediffDef>();
                string[] candidates = { "Tentacle", "FleshWhip", "FleshmassStomach", "FleshmassLung" };
                for (int i = 0; i < candidates.Length; i++)
                {
                    HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(candidates[i]);
                    if (def == null) continue;
                    if (target.health.hediffSet.GetFirstHediffOfDef(def) != null) continue;
                    if (!CanApplyMutationDef(target, def)) continue;
                    options.Add(def);
                }
                if (options.Count > 0)
                {
                    return options.RandomElement();
                }
            }
            return DefDatabase<HediffDef>.GetNamedSilentFail("Mia_Horror_FleshMutation");
        }
        private static bool TryApplyMutationHediff(Pawn target, HediffDef def)
        {
            if (target?.health?.hediffSet == null || def == null) return false;
            Hediff existing = target.health.hediffSet.GetFirstHediffOfDef(def);
            if (existing != null)
            {
                target.health.RemoveHediff(existing);
            }
            if (def.addedPartProps != null || def.defaultInstallPart != null)
            {
                BodyPartRecord part = FindMutationPart(target, def);
                if (part == null) return false;
                target.health.AddHediff(def, part);
                return true;
            }
            target.health.AddHediff(def);
            return true;
        }
        private static bool CanApplyMutationDef(Pawn pawn, HediffDef def)
        {
            if (pawn?.health?.hediffSet == null || def == null) return false;
            if (def.addedPartProps == null && def.defaultInstallPart == null) return true;
            BodyPartDef partDef = def.defaultInstallPart;
            if (partDef == null) return pawn.health.hediffSet.GetNotMissingParts().Any();
            return pawn.health.hediffSet.GetNotMissingParts().Any(p => p.def == partDef);
        }
        private static BodyPartRecord FindMutationPart(Pawn pawn, HediffDef def)
        {
            if (pawn?.health?.hediffSet == null || def == null) return null;
            List<BodyPartRecord> parts = pawn.health.hediffSet.GetNotMissingParts().ToList();
            if (parts.Count == 0) return null;
            BodyPartDef partDef = def.defaultInstallPart;
            if (partDef != null)
            {
                List<BodyPartRecord> matching = parts.Where(p => p.def == partDef).ToList();
                if (matching.Count == 0) return null;
                return matching.RandomElement();
            }
            return parts.RandomElement();
        }
        private void UpdateWhosThereEvent()
        {
            if (whosThereEndTick <= 0) return;
            int ticksNow = Find.TickManager.TicksGame;
            if (ticksNow >= whosThereEndTick)
            {
                whosThereEndTick = -1;
                whosThereNextToggleTick = -1;
                return;
            }
            if (whosThereNextToggleTick < 0 || ticksNow < whosThereNextToggleTick) return;
            List<Building_Door> doors = GetResidentialDoors(map);
            if (doors.Count == 0)
            {
                whosThereNextToggleTick = ticksNow + 250;
                return;
            }
            Pawn pawnFallback = map.mapPawns?.FreeColonistsSpawned?.RandomElementWithFallback()
                ?? map.mapPawns?.AllPawnsSpawned?.RandomElementWithFallback();
            int toggleCount = Mathf.Min(doors.Count, Rand.RangeInclusive(1, 6));
            for (int i = 0; i < toggleCount; i++)
            {
                Building_Door door = doors.RandomElement();
                if (door == null || door.Destroyed) continue;
                bool open = Rand.Value < 0.5f;
                TrySetDoorState(door, open, pawnFallback);
            }
            whosThereNextToggleTick = ticksNow + Rand.RangeInclusive(120, 300);
        }
        public void DebugTriggerHorrorWhosThere()
        {
            TriggerHorrorWhosThereEvent();
        }
        public void DebugTriggerHorrorMist()
        {
            TriggerHorrorMistEvent();
        }
        public void DebugTriggerHorrorMentalBreak()
        {
            TriggerHorrorMentalBreakEvent();
        }
        public void DebugTriggerHorrorFleshMutation()
        {
            TriggerHorrorFleshMutationEvent();
        }
        public void DebugTriggerHorrorAbyss()
        {
            TriggerHorrorAbyssEvent();
        }
        public void DebugTriggerRomanceRainSong()
        {
            TriggerRomanceRainSong();
        }
        public void DebugTriggerRomanceLanternFestival()
        {
            TriggerRomanceLanternFestival();
        }
        public void DebugTriggerRomanceTruthOrDare()
        {
            TriggerRomanceTruthOrDare();
        }
        public void DebugTriggerRomanceLoveLetter()
        {
            TryTriggerLoveLetter();
        }
        public void DebugTriggerRomanceBreakup()
        {
            TryTriggerBreakupDrama();
        }
        public void DebugTriggerRomanceInspiration()
        {
            TriggerInspiration();
        }
        public void DebugTriggerActionTraining()
        {
            TriggerTrainingRangeEvent();
        }
        public void DebugTriggerActionThreat()
        {
            TriggerActionThreatEvent();
        }
        public void DebugTriggerActionHighNoon()
        {
            TriggerActionHighNoon();
        }
        public void DebugTriggerActionNotYet()
        {
            TriggerActionNotYet();
        }
        public void DebugTriggerActionArtExplosion()
        {
            TriggerActionArtExplosion();
        }
        public void DebugTriggerActionBulletTime()
        {
            TriggerActionBulletTime();
        }
        public void DebugTriggerActionFamilyHero()
        {
            TriggerActionFamilyHero();
        }
        public void DebugTriggerActionOneShot()
        {
            TriggerActionOneShot();
        }
        public void DebugTriggerStandardGift()
        {
            TriggerStandardGift();
        }
        public void DebugTriggerStandardHarvestFestival()
        {
            TriggerStandardHarvestFestival();
        }
        public void DebugTriggerStandardMigration()
        {
            TriggerStandardMigration();
        }
        public void DebugTriggerSciFiWreck()
        {
            TriggerSciFiWreckEvent();
        }
        public void DebugTriggerSciFiThreat()
        {
            TriggerSciFiThreatEvent();
        }
        public void DebugTriggerSciFiTerrazine()
        {
            TriggerSciFiTerrazineEvent();
        }
        public void DebugTriggerHorrorNightOfDead()
        {
            TriggerHorrorNightOfDeadEvent();
        }
        public void DebugTriggerSciFiPsychicStorm()
        {
            TriggerSciFiPsychicStormEvent();
        }
        public void DebugTriggerSciFiDysonEclipse()
        {
            TriggerSciFiDysonEclipseEvent();
        }
        public void DebugTriggerSciFiObeliskArrival()
        {
            TriggerSciFiObeliskArrivalEvent();
        }
        public void DebugTriggerAnimeDoraCat()
        {
            TriggerAnimeDoraCatEvent();
        }
        public void DebugTriggerAnimeLettuceRaid()
        {
            TriggerAnimeLettuceRaidEvent();
        }
        public void DebugTriggerAnimeGreenLightDance()
        {
            if (TriggerAnimeGreenLightDanceEvent())
            {
                lastSetEventName = "Anime_GreenLightDance";
            }
        }
        public void DebugTriggerAnimeJourneyWest()
        {
            if (TriggerAnimeJourneyWestEvent())
            {
                lastSetEventName = "Anime_JourneyWest";
            }
        }
        public void DebugTriggerComedyPainSphere()
        {
            if (TriggerComedyPainSphereEvent())
            {
                lastSetEventName = "Comedy_PainSphere";
            }
        }
        public void DebugTriggerComedySlip()
        {
            if (TriggerComedySlipEvent())
            {
                lastSetEventName = "Comedy_Slip";
            }
        }
        public void DebugTriggerComedyToeStub()
        {
            if (TriggerComedyToeStubEvent())
            {
                lastSetEventName = "Comedy_ToeStub";
            }
        }
        public void DebugTriggerComedyIronChef()
        {
            if (TriggerComedyIronChefEvent())
            {
                lastSetEventName = "Comedy_IronChef";
            }
        }
        public void DebugTriggerComedyCupidNight()
        {
            if (TriggerComedyCupidNightEvent())
            {
                lastSetEventName = "Comedy_CupidNight";
            }
        }
        public void DebugTriggerStoryFoodPirate()
        {
            if (TriggerStoryFoodPirateEvent())
            {
                lastSetEventName = "Anime_FoodPirate";
            }
        }
        public static bool IsCupidPairActive(Pawn first, Pawn second)
        {
            if (first == null || second == null || first == second) return false;
            int ticksNow = Find.TickManager?.TicksGame ?? 0;
            List<Map> maps = Find.Maps;
            if (maps == null || maps.Count == 0) return false;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map == null) continue;
                MapComponent_MiaSetType comp = map.GetComponent<MapComponent_MiaSetType>();
                if (comp != null && comp.HasActiveCupidPair(first, second, ticksNow))
                {
                    return true;
                }
            }
            return false;
        }
        private bool TriggerHorrorNightOfDeadEvent()
        {
            if (map == null) return false;
            if (!ModsConfig.AnomalyActive) return false;
            if (!MiaSettings.enableHorrorAnomaly) return false;
            if (nightOfDeadPending || (nightOfDeadPawns != null && nightOfDeadPawns.Count > 0)) return false;
            bool isDay = map?.skyManager != null && map.skyManager.CurSkyGlow > 0.55f;
            if (isDay)
            {
                nightOfDeadPending = true;
                return true;
            }
            return SpawnNightOfDeadPawns();
        }
        private bool SpawnNightOfDeadPawns()
        {
            if (map == null) return false;
            PawnKindDef swarmer = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerSwarmer");
            if (swarmer == null) return false;
            PawnKindDef soldier = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerSoldier");
            PawnKindDef gorehulk = DefDatabase<PawnKindDef>.GetNamedSilentFail("ShamblerGorehulk");
            Faction faction = null;
            FactionDef entitiesDef = DefDatabase<FactionDef>.GetNamedSilentFail("Entities");
            if (entitiesDef != null)
            {
                faction = Find.FactionManager.FirstFactionOfDef(entitiesDef);
            }
            int colonists = map.mapPawns?.FreeColonistsCount ?? 0;
            int count = Mathf.Clamp(colonists * 2 + Rand.RangeInclusive(0, 4), 6, 24);
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                PawnKindDef kind = swarmer;
                float roll = Rand.Value;
                if (gorehulk != null && roll < 0.03f) kind = gorehulk;
                else if (soldier != null && roll < 0.15f) kind = soldier;
                PawnGenerationRequest req = new PawnGenerationRequest(
                    kind: kind,
                    faction: faction,
                    context: PawnGenerationContext.NonPlayer,
                    tile: map.Tile,
                    forceGenerateNewPawn: true,
                    allowDead: false,
                    allowDowned: true,
                    canGeneratePawnRelations: false
                );
                Pawn pawn = PawnGenerator.GeneratePawn(req);
                if (pawn == null) continue;
                if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map) && !c.Fogged(map), map, 0f, out IntVec3 cell))
                {
                    pawn.Destroy();
                    continue;
                }
                GenSpawn.Spawn(pawn, cell, map);
                nightOfDeadPawns ??= new List<Pawn>();
                nightOfDeadPawns.Add(pawn);
                spawned++;
            }
            if (spawned == 0) return false;
            nightOfDeadPending = false;
            LookTargets targets = MapCenterLookTargets();
            if (nightOfDeadPawns != null && nightOfDeadPawns.Count > 0)
            {
                List<Pawn> valid = nightOfDeadPawns.Where(p => p != null && !p.Destroyed).ToList();
                if (valid.Count > 0)
                {
                    targets = new LookTargets(valid);
                }
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_Horror_NightOfDead".Translate(), "Mia_Event_Horror_NightOfDeadDesc".Translate(), LetterDefOf.ThreatSmall, targets);
            return true;
        }
        private void UpdateNightOfDeadEvent()
        {
            if (nightOfDeadPending)
            {
                bool isDayPending = map?.skyManager != null && map.skyManager.CurSkyGlow > 0.55f;
                if (!isDayPending)
                {
                    SpawnNightOfDeadPawns();
                }
            }
            if (nightOfDeadPawns == null || nightOfDeadPawns.Count == 0) return;
            int ticksNow = Find.TickManager.TicksGame;
            if (nightOfDeadNextCleanupTick < 0 || ticksNow >= nightOfDeadNextCleanupTick)
            {
                for (int i = nightOfDeadPawns.Count - 1; i >= 0; i--)
                {
                    Pawn p = nightOfDeadPawns[i];
                    if (p == null || p.Destroyed)
                    {
                        nightOfDeadPawns.RemoveAt(i);
                        continue;
                    }
                    if (p.Dead)
                    {
                        if (p.Corpse != null && !p.Corpse.Destroyed)
                        {
                            p.Corpse.Destroy(DestroyMode.Vanish);
                        }
                        nightOfDeadPawns.RemoveAt(i);
                    }
                }
                nightOfDeadNextCleanupTick = ticksNow + 250;
            }
            if (nightOfDeadPawns.Count == 0) return;
            bool isDay = map?.skyManager != null && map.skyManager.CurSkyGlow > 0.55f;
            if (!isDay) return;
            if (nightOfDeadNextBurnTick < 0 || ticksNow >= nightOfDeadNextBurnTick)
            {
                for (int i = 0; i < nightOfDeadPawns.Count; i++)
                {
                    Pawn p = nightOfDeadPawns[i];
                    if (p == null || p.Destroyed || p.Dead) continue;
                    try
                    {
                        FireUtility.TryAttachFire(p, 0.6f, null);
                    }
                    catch
                    {
                    }
                    p.TakeDamage(new DamageInfo(DamageDefOf.Burn, 12f, instigator: null));
                    if (p.Dead && p.Corpse != null && !p.Corpse.Destroyed)
                    {
                        p.Corpse.Destroy(DestroyMode.Vanish);
                    }
                }
                nightOfDeadNextBurnTick = ticksNow + 200;
            }
        }
        private static readonly HashSet<string> ResidentialRoomRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Bedroom",
            "Barracks",
            "Hospital",
            "Nursery"
        };
        private static List<Building_Door> GetResidentialDoors(Map map)
        {
            var result = new List<Building_Door>();
            if (map?.listerThings == null) return result;
            foreach (var thing in map.listerThings.AllThings)
            {
                if (thing is not Building_Door door || door.Destroyed) continue;
                if (IsDoorInResidentialRoom(door))
                {
                    result.Add(door);
                }
            }
            if (result.Count > 0) return result;
            Area home = map.areaManager?.Home;
            bool hasHome = home != null && home.TrueCount > 0;
            if (!hasHome) return result;
            foreach (var thing in map.listerThings.AllThings)
            {
                if (thing is not Building_Door door || door.Destroyed) continue;
                if (IsDoorInHomeArea(door, home))
                {
                    result.Add(door);
                }
            }
            return result;
        }
        private static bool IsDoorInResidentialRoom(Building_Door door)
        {
            if (door == null || door.Map == null) return false;
            for (int i = 0; i < GenAdj.CardinalDirections.Length; i++)
            {
                IntVec3 cell = door.Position + GenAdj.CardinalDirections[i];
                if (!cell.InBounds(door.Map)) continue;
                Room room = cell.GetRoom(door.Map);
                if (IsResidentialRoom(room)) return true;
            }
            return false;
        }
        private static bool IsResidentialRoom(Room room)
        {
            if (room == null || room.Role == null) return false;
            return ResidentialRoomRoles.Contains(room.Role.defName);
        }
        private static bool IsDoorInHomeArea(Building_Door door, Area home)
        {
            if (door == null || home == null) return false;
            if (home[door.Position]) return true;
            for (int i = 0; i < GenAdj.CardinalDirections.Length; i++)
            {
                IntVec3 cell = door.Position + GenAdj.CardinalDirections[i];
                if (cell.InBounds(door.Map) && home[cell]) return true;
            }
            return false;
        }
        private static bool TrySetDoorState(Building_Door door, bool open, Pawn pawnFallback)
        {
            if (door == null) return false;
            if (TrySetDoorProperty(door, "Open", open))
            {
                door.DirtyMapMesh(door.Map);
                return true;
            }
            if (TryInvokeDoorMethod(door, open ? "StartManualOpenBy" : "StartManualCloseBy", pawnFallback, open)) return true;
            if (TryInvokeDoorMethod(door, open ? "Open" : "Close", pawnFallback, open)) return true;
            if (TryInvokeDoorMethod(door, open ? "DoorOpen" : "DoorClose", pawnFallback, open)) return true;
            if (TrySetDoorField(door, "openInt", open))
            {
                TryInvokeDoorMethod(door, open ? "Notify_DoorOpened" : "Notify_DoorClosed", pawnFallback, open);
                door.DirtyMapMesh(door.Map);
                return true;
            }
            return false;
        }
        private static bool TryInvokeDoorMethod(Building_Door door, string methodName, Pawn pawnFallback, bool open)
        {
            if (door == null || methodName.NullOrEmpty()) return false;
            MethodInfo[] methods = door.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                if (method.Name != methodName) continue;
                try
                {
                    var parameters = method.GetParameters();
                    if (parameters.Length == 0)
                    {
                        method.Invoke(door, null);
                        return true;
                    }
                    if (parameters.Length == 1)
                    {
                        var paramType = parameters[0].ParameterType;
                        if (typeof(Pawn).IsAssignableFrom(paramType))
                        {
                            if (pawnFallback == null) continue;
                            method.Invoke(door, new object[] { pawnFallback });
                            return true;
                        }
                        if (paramType == typeof(bool))
                        {
                            method.Invoke(door, new object[] { open });
                            return true;
                        }
                    }
                }
                catch
                {
                }
            }
            return false;
        }
        private static bool TrySetDoorField(Building_Door door, string fieldName, bool value)
        {
            if (door == null || fieldName.NullOrEmpty()) return false;
            FieldInfo field = door.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || field.FieldType != typeof(bool)) return false;
            try
            {
                field.SetValue(door, value);
                return true;
            }
            catch
            {
                return false;
            }
        }
        private static bool TrySetDoorProperty(Building_Door door, string propertyName, bool value)
        {
            if (door == null || propertyName.NullOrEmpty()) return false;
            PropertyInfo prop = door.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop == null || prop.PropertyType != typeof(bool) || !prop.CanWrite) return false;
            try
            {
                prop.SetValue(door, value, null);
                return true;
            }
            catch
            {
                return false;
            }
        }
        private void TriggerHorrorMistEvent()
        {
            if (ModsConfig.AnomalyActive && MiaSettings.enableHorrorAnomaly)
            {
                var comp = Current.Game.GetComponent<GameComponent_MiaInterest>();
                if (comp != null)
                {
                    comp.TryForceAnomalyEvent(map, this);
                }
                Find.LetterStack.ReceiveLetter("Mia_Event_HorrorMist".Translate(), "Mia_Event_HorrorMist_AnomalyDesc".Translate(), LetterDefOf.NegativeEvent, LookTargets.Invalid);
                return;
            }
            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Mia_HorrorMistMood");
            if (thought != null && map?.mapPawns?.FreeColonists != null)
            {
                foreach (var p in AdultsOnly)
                {
                    if (p?.needs?.mood?.thoughts?.memories == null) continue;
                    p.needs.mood.thoughts.memories.TryGainMemory(thought);
                }
            }
            Find.LetterStack.ReceiveLetter("Mia_Event_HorrorMist".Translate(), "Mia_Event_HorrorMist_MoodDesc".Translate(), LetterDefOf.NegativeEvent, LookTargets.Invalid);
        }
        private void TriggerRomanceEvent()
        {
            string[] candidates = { "Romance_Inspiration", "Romance_LoveLetter", "Romance_Breakup", "Romance_RainSong", "Romance_LanternFestival", "Romance_TruthOrDare" };
            string candidate = candidates.RandomElement();
            for (int i = 0; i < 5; i++)
            {
                candidate = candidates.RandomElement();
                if (candidate != lastSetEventName) break;
            }
            if (candidate == "Romance_RainSong")
            {
                if (TriggerRomanceRainSong())
                {
                    lastSetEventName = "Romance_RainSong";
                    return;
                }
                candidate = "Romance_Inspiration";
            }
            if (candidate == "Romance_LanternFestival")
            {
                if (TriggerRomanceLanternFestival())
                {
                    lastSetEventName = "Romance_LanternFestival";
                    return;
                }
                candidate = "Romance_Inspiration";
            }
            if (candidate == "Romance_TruthOrDare")
            {
                if (TriggerRomanceTruthOrDare())
                {
                    lastSetEventName = "Romance_TruthOrDare";
                    return;
                }
                candidate = "Romance_Inspiration";
            }
            if (candidate == "Romance_LoveLetter")
            {
                if (TryTriggerLoveLetter()) 
                {
                    lastSetEventName = "Romance_LoveLetter";
                    return;
                }
                candidate = "Romance_Inspiration"; 
            }
            else if (candidate == "Romance_Breakup")
            {
                if (TryTriggerBreakupDrama())
                {
                    lastSetEventName = "Romance_Breakup";
                    return;
                }
                candidate = "Romance_Inspiration"; 
            }
            TriggerInspiration();
            lastSetEventName = "Romance_Inspiration";
        }
        private bool TriggerRomanceRainSong()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_RainSong");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Romance_RainSong".Translate(), "Mia_Event_Romance_RainSongDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerRomanceLanternFestival()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_LanternFestival");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Romance_LanternFestival".Translate(), "Mia_Event_Romance_LanternFestivalDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            return true;
        }
        private bool TriggerRomanceTruthOrDare()
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_TruthOrDare");
            if (def == null) return false;
            if (map.gameConditionManager.ConditionIsActive(def)) return false;

            int duration = 60000;
            GameCondition cond = GameConditionMaker.MakeCondition(def, duration);
            map.gameConditionManager.RegisterCondition(cond);
            Find.LetterStack.ReceiveLetter("Mia_Event_Romance_TruthOrDare".Translate(), "Mia_Event_Romance_TruthOrDareDesc".Translate(), LetterDefOf.PositiveEvent, LookTargets.Invalid);
            return true;
        }
        private void TriggerInspiration()
        {
            Pawn p = AdultsOnly.RandomElementWithFallback();
            if (p != null)
            {
                InspirationDef def = DefDatabase<InspirationDef>.AllDefs.RandomElement();
                p.mindState.inspirationHandler.TryStartInspiration(def, "Mia_Event_Romance".Translate());
                Find.LetterStack.ReceiveLetter("Mia_Event_Romance_Inspiration".Translate(), "Mia_Event_Romance_InspirationDesc".Translate(p.LabelShort, def.LabelCap), LetterDefOf.PositiveEvent, p);
            }
        }
        private bool TryTriggerLoveLetter()
        {
             Pawn p1 = AdultsOnly.RandomElementWithFallback();
             Pawn p2 = AdultsOnly.Where(x => x != p1).RandomElementWithFallback();
             if (p1 != null && p2 != null)
             {
                 ThoughtDef chitchat = DefDatabase<ThoughtDef>.GetNamed("Chitchat");
                 if (chitchat != null)
                 {
                     p1.needs.mood.thoughts.memories.TryGainMemory(chitchat, p2);
                     p2.needs.mood.thoughts.memories.TryGainMemory(chitchat, p1);
                 }
                 ThoughtDef kindWords = DefDatabase<ThoughtDef>.GetNamed("KindWords");
                 if (kindWords != null)
                 {
                     p1.needs.mood.thoughts.memories.TryGainMemory(kindWords, p2);
                     p2.needs.mood.thoughts.memories.TryGainMemory(kindWords, p1);
                 }
                 Find.LetterStack.ReceiveLetter("Mia_Event_LoveLetter".Translate(), "Mia_Event_LoveLetterDesc".Translate(p1.LabelShort, p2.LabelShort), LetterDefOf.PositiveEvent, new LookTargets(new List<Pawn> { p1, p2 }));
                 return true;
             }
             return false;
        }
        private bool TryTriggerBreakupDrama()
        {
            Pawn p1 = AdultsOnly.RandomElementWithFallback();
            Pawn p2 = AdultsOnly.Where(x => x != p1).RandomElementWithFallback();
            if (p1 != null && p2 != null)
            {
                ThoughtDef insulted = DefDatabase<ThoughtDef>.GetNamed("Insulted");
                if (insulted != null)
                {
                    p1.needs.mood.thoughts.memories.TryGainMemory(insulted, p2);
                }
                Find.LetterStack.ReceiveLetter("Mia_Event_Drama".Translate(), "Mia_Event_DramaDesc".Translate(p1.LabelShort, p2.LabelShort), LetterDefOf.NegativeEvent, new LookTargets(new List<Pawn> { p1, p2 }));
                return true;
            }
            return false;
        }
    }
}



