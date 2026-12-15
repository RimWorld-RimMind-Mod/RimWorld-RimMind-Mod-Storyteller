using RimMind.Application.Common.Interfaces.Extension;
using RimMind.Presentation;
using RimMind.Presentation.Api;
using RimMind.Presentation.Settings;
using RimMind.Storyteller.Patch;
using RimMind.Storyteller.Settings;
using Verse;

namespace RimMind.Storyteller
{
    public class RimMindStorytellerMod : RimMindSubmodBase<RimMindStorytellerSettings>
    {
        public RimMindStorytellerMod(ModContentPack content) : base(content)
        {
            RimMindAPI.Extensions<ISettingsTab>().Register(new StorytellerSettingsTabAdapter());
            RimMindAPI.Extensions<IModCooldown>().Register(new StorytellerModCooldown(CurrentSettings!));

            StorytellerGameEventHandlers.RegisterAll();
            StorytellerContextProviderRegistrar.RegisterAll();

            Log.Message("[RimMind-Storyteller] Initialized.");
        }
    }
}
