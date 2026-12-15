using System.Linq;
using RimMind.Application.Features.GameEvents;
using RimMind.Presentation.Api;
using RimMind.Storyteller.Memory;
using RimWorld;
using Verse;

namespace RimMind.Storyteller.Patch
{
    /// <summary>
    /// Subscribes to RimMind-Core's canonical <see cref="IncidentExecutedGameEvent"/> stream
    /// so Storyteller records history, updates tension, and triggers threat dialogue without
    /// installing a duplicate Harmony patch on <c>IncidentWorker.TryExecute</c>.
    /// </summary>
    internal static class StorytellerGameEventHandlers
    {
        internal static void RegisterAll()
        {
            RimMindAPI.GameEvents.Subscribe<IncidentExecutedGameEvent>(
                StorytellerRequestIds.OwnerModId,
                OnIncidentExecuted);
        }

        private static void OnIncidentExecuted(IncidentExecutedGameEvent evt)
        {
            if (RimMindStorytellerMod.CurrentSettings == null) return;

            var memory = StorytellerMemory.Instance;
            if (memory == null) return;

            if (evt.IncidentDefRef is not IncidentDef def) return;

            var target = evt.TargetRef as IIncidentTarget;
            if (target != null)
                memory.RecordIncident(def, target, Find.TickManager.TicksGame);
            memory.UpdateTension(def.category);

            bool isThreat = def.category == IncidentCategoryDefOf.ThreatBig
                || def.category == IncidentCategoryDefOf.ThreatSmall;
            if (!isThreat || evt.IsQuestIncident)
                return;

            RimMindAPI.Ext.NotifyIncidentExecuted();

            if (!RimMindAPI.Ext.CanTriggerDialogue)
                return;

            if (target is Map map)
            {
                var colonists = RimMindPawnLookup.GetEligibleColonists(map).ToList();
                if (colonists.Count > 0)
                {
                    Pawn pawn;
                    Rand.PushState(GenTicks.TicksAbs ^ def.shortHash);
                    try
                    {
                        pawn = colonists.RandomElement();
                    }
                    finally
                    {
                        Rand.PopState();
                    }
                    string incidentContext = RimMindAPI.Text.TrOr(
                        "RimMind.Storyteller.Context.IncidentOccurred",
                        "Incident occurred: {0}",
                        def.label);
                    RimMindAPI.Ext.TriggerDialogue(pawn, incidentContext);
                }
            }
        }
    }
}
