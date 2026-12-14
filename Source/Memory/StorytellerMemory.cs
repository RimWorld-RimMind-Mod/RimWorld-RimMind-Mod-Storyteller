using System.Collections.Generic;
using System.Linq;
using RimMind.Presentation.Api;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimMind.Storyteller.Memory
{
    public class ChainStep : IExposable
    {
        public string incidentDefName = string.Empty;
        public int triggeredTick;
        public bool completed;

        public void ExposeData()
        {
            Scribe_Values.Look(ref incidentDefName, "incidentDefName", string.Empty);
            Scribe_Values.Look(ref triggeredTick, "triggeredTick");
            Scribe_Values.Look(ref completed, "completed");
        }
    }

    public class EventChain : IExposable
    {
        public string chainId = string.Empty;
        public List<ChainStep> steps = new List<ChainStep>();
        public int currentStep;
        public int totalSteps;
        public string nextHint = string.Empty;
        public int lastAdvancedTick;
        public string lastFactionDefName = string.Empty;
        public float lastPoints;

        public void ExposeData()
        {
            StorytellerPersistenceCodec.LookEventChain(
                ref chainId,
                ref steps,
                ref currentStep,
                ref totalSteps,
                ref nextHint,
                ref lastAdvancedTick,
                ref lastFactionDefName,
                ref lastPoints);
        }
    }

    public class DialogueRecord : IExposable
    {
        public string role = string.Empty;
        public string content = string.Empty;
        public int tick;

        public DialogueRecord() { }

        public static DialogueRecord Create(string role, string content, int tick)
        {
            return new DialogueRecord { role = role, content = content, tick = tick };
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref role, "role", string.Empty);
            Scribe_Values.Look(ref content, "content", string.Empty);
            Scribe_Values.Look(ref tick, "tick");
        }
    }

    public class PlayerReactionRecord : IExposable
    {
        public string incidentDefName = string.Empty;
        public string incidentLabel = string.Empty;
        public string reaction = string.Empty;
        public string reactionLabel = string.Empty;
        public int tick;

        public void ExposeData()
        {
            Scribe_Values.Look(ref incidentDefName, "incidentDefName", string.Empty);
            Scribe_Values.Look(ref incidentLabel, "incidentLabel", string.Empty);
            Scribe_Values.Look(ref reaction, "reaction", string.Empty);
            Scribe_Values.Look(ref reactionLabel, "reactionLabel", string.Empty);
            Scribe_Values.Look(ref tick, "tick");
        }
    }

    public class StorytellerMemory : WorldComponent
    {
        private List<IncidentHistoryRecord> _records = new List<IncidentHistoryRecord>();
        private int _maxRecords = 50;

        private List<DialogueRecord> _dialogueRecords = new List<DialogueRecord>();
        private int _maxDialogueRecords = 30;

        private List<PlayerReactionRecord> _playerReactions = new List<PlayerReactionRecord>();
        private int _maxPlayerReactions = 20;

        public string CustomSystemPrompt = string.Empty;

        private static readonly WorldScopedComponentCache<StorytellerMemory> _instanceCache =
            new WorldScopedComponentCache<StorytellerMemory>();
        public static StorytellerMemory? Instance => _instanceCache.Get();

        internal static void ResetInstanceCache() => _instanceCache.Reset();

        private float _tensionLevel = 0.5f;
        public float TensionLevel => _tensionLevel;
        private int _lastTensionDecayTick;

        private List<EventChain> _activeChains = new List<EventChain>();

        private string? _consumedReactionsText;

        public StorytellerMemory(World world) : base(world)
        {
        }

        public IReadOnlyList<IncidentHistoryRecord> Records => _records;
        public IReadOnlyList<DialogueRecord> DialogueRecords => _dialogueRecords;
        internal IReadOnlyList<PlayerReactionRecord> PlayerReactions => _playerReactions;
        public int ActiveChainsCount => _activeChains.Count;
        public string? ConsumedReactionsText => _consumedReactionsText;

        public int MaxRecords
        {
            get => _maxRecords;
            set => _maxRecords = value;
        }

        public int MaxDialogueRecords
        {
            get => _maxDialogueRecords;
            set => _maxDialogueRecords = value;
        }

        public void RecordIncident(IncidentDef def, IIncidentTarget target, int tick)
        {
            var settings = RimMind.Storyteller.RimMindStorytellerMod.CurrentSettings;
            if (settings != null)
                _maxRecords = settings.maxEventRecords;
            var record = IncidentHistoryRecord.Create(def, target, tick);
            _records.Add(record);
            while (_records.Count > _maxRecords)
                _records.RemoveAt(0);
            StorytellerStateChangedEvent.Publish();
        }

        public string GetRecentSummary(int count)
            => StorytellerMemoryPromptFormatter.FormatRecentIncidents(_records, count);

        public void ClearRecords()
        {
            _records.Clear();
            StorytellerStateChangedEvent.Publish();
        }

        public void RecordDialogue(string role, string content, int tick)
        {
            var settings = RimMind.Storyteller.RimMindStorytellerMod.CurrentSettings;
            if (settings != null)
                _maxDialogueRecords = settings.maxDialogueRecords;
            _dialogueRecords.Add(DialogueRecord.Create(role, content, tick));
            while (_dialogueRecords.Count > _maxDialogueRecords)
                _dialogueRecords.RemoveAt(0);
            StorytellerStateChangedEvent.Publish();
        }

        internal bool RemoveLastDialogueIfMatches(string role, string content, int tick)
        {
            for (int i = _dialogueRecords.Count - 1; i >= 0; i--)
            {
                var r = _dialogueRecords[i];
                if (r.role == role && r.content == content && r.tick == tick)
                {
                    _dialogueRecords.RemoveAt(i);
                    StorytellerStateChangedEvent.Publish();
                    return true;
                }
            }
            return false;
        }

        public string GetRecentDialogueSummary(int count)
            => StorytellerMemoryPromptFormatter.FormatRecentDialogues(_dialogueRecords, count);

        public void ClearDialogueRecords()
        {
            _dialogueRecords.Clear();
            StorytellerStateChangedEvent.Publish();
        }

        public void RecordPlayerReaction(string incidentDefName, string incidentLabel, string reaction, string reactionLabel, int tick)
        {
            var settings = RimMind.Storyteller.RimMindStorytellerMod.CurrentSettings;
            if (settings != null)
                _maxPlayerReactions = settings.maxPlayerReactions;
            _playerReactions.Add(new PlayerReactionRecord
            {
                incidentDefName = incidentDefName,
                incidentLabel = incidentLabel,
                reaction = reaction,
                reactionLabel = reactionLabel,
                tick = tick,
            });
            while (_playerReactions.Count > _maxPlayerReactions)
                _playerReactions.RemoveAt(0);
            StorytellerStateChangedEvent.Publish();
        }

        public string PeekReactions(int maxCount)
        {
            string formatted = StorytellerMemoryPromptFormatter.FormatPlayerReactions(_playerReactions, maxCount);
            if (string.IsNullOrEmpty(formatted))
            {
                if (_consumedReactionsText != null)
                {
                    _consumedReactionsText = null;
                    StorytellerStateChangedEvent.Publish();
                }
                return string.Empty;
            }

            _consumedReactionsText = formatted;
            StorytellerStateChangedEvent.Publish();
            return formatted;
        }

        public string ConsumeReactions(int maxCount)
        {
            if (_playerReactions.Count == 0 || maxCount <= 0)
            {
                if (_consumedReactionsText != null)
                {
                    _consumedReactionsText = null;
                    StorytellerStateChangedEvent.Publish();
                }
                return string.Empty;
            }

            string text = StorytellerMemoryPromptFormatter.FormatPlayerReactions(_playerReactions, maxCount);
            int takeCount = System.Math.Min(maxCount, _playerReactions.Count);
            _playerReactions.RemoveRange(0, takeCount);
            _consumedReactionsText = null;
            StorytellerStateChangedEvent.Publish();
            return text;
        }

        public void UpdateTension(IncidentCategoryDef? category)
        {
            if (category == null)
                return;

            float delta = IncidentSelectionPolicy.GetTensionDeltaForCategory(category.defName);
            if (delta == 0f)
                return;

            _tensionLevel = TensionMath.ApplyDelta(_tensionLevel, delta);
            StorytellerStateChangedEvent.Publish();
        }

        public void ApplyDecayAndCleanup()
        {
            int now = Find.TickManager.TicksGame;
            if (_lastTensionDecayTick <= 0)
                _lastTensionDecayTick = now;
            float beforeTension = _tensionLevel;
            int beforeChains = _activeChains.Count;
            DecayTension(now - _lastTensionDecayTick);
            _lastTensionDecayTick = now;
            CleanupExpiredChains();
            if (_tensionLevel != beforeTension || _activeChains.Count != beforeChains)
            {
                StorytellerStateChangedEvent.Publish();
            }
        }

        private void DecayTension(int ticksElapsed)
        {
            float decayPerDay = RimMind.Storyteller.RimMindStorytellerMod.CurrentSettings?.tensionDecayPerDay ?? 0.03f;
            _tensionLevel = TensionMath.ComputeAdaptiveDecay(_tensionLevel, decayPerDay, ticksElapsed);
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            int now = Find.TickManager.TicksGame;
            if (_lastTensionDecayTick <= 0)
            {
                _lastTensionDecayTick = now;
            }
            else if (now - _lastTensionDecayTick >= 60000)
            {
                ApplyDecayAndCleanup();
            }
        }

        public void ApplyTensionDelta(float delta)
        {
            _tensionLevel = TensionMath.ApplyDelta(_tensionLevel, delta);
            StorytellerStateChangedEvent.Publish();
        }

        public void RecordChainStep(string chainId, int chainStep, int chainTotal, string nextHint, string incidentDefName, int tick, float points, string factionDefName)
        {
            EventChain chain = _activeChains.FirstOrDefault(c => c.chainId == chainId);
            if (chain != null)
            {
                chain.steps.Add(new ChainStep { incidentDefName = incidentDefName, triggeredTick = tick, completed = true });
                chain.currentStep = chainStep;
                chain.totalSteps = chainTotal;
                chain.nextHint = nextHint;
                chain.lastAdvancedTick = tick;
                chain.lastFactionDefName = factionDefName;
                chain.lastPoints = points;
            }
            else
            {
                chain = new EventChain
                {
                    chainId = chainId,
                    currentStep = chainStep,
                    totalSteps = chainTotal,
                    nextHint = nextHint,
                    lastAdvancedTick = tick,
                    lastFactionDefName = factionDefName,
                    lastPoints = points
                };
                chain.steps.Add(new ChainStep { incidentDefName = incidentDefName, triggeredTick = tick, completed = true });
                _activeChains.Add(chain);
            }
            StorytellerStateChangedEvent.Publish();
        }

        private void CleanupExpiredChains()
        {
            int now = Find.TickManager.TicksGame;
            float expireDays = RimMind.Storyteller.RimMindStorytellerMod.CurrentSettings?.chainExpireDays ?? 10.0f;
            int expireTicks = (int)(expireDays * 60000f);
            _activeChains.RemoveAll(c => now - c.lastAdvancedTick > expireTicks);
        }

        public string GetActiveChainsSummary()
            => StorytellerMemoryPromptFormatter.FormatActiveChains(_activeChains);

        public override void ExposeData()
        {
            base.ExposeData();
            StorytellerPersistenceCodec.LookMemory(
                ref _records,
                ref _dialogueRecords,
                ref _playerReactions,
                ref CustomSystemPrompt,
                ref _tensionLevel,
                ref _lastTensionDecayTick,
                ref _activeChains);
        }
    }
}
