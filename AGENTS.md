# AGENTS.md — RimMind-Storyteller

**Superproject & Ledger Check**: Directory-based rule loaders stop at `.git`. Before cross-repo integration, shared-boundary changes, or release work, run `git rev-parse --show-superproject-working-tree` to locate the umbrella workspace and read its `AGENTS.md` and `docs/README.md` (decision & doc ledger). In a standalone clone (empty output), treat this `AGENTS.md`, `README.md`, and `Tests/README.md` as self-contained (building requires a sibling `../RimMind-Core` checkout).

## Module Role & Architecture

AI Story Director replacing vanilla raid-only pacing with tension-aware incident selection, chained multi-step arcs, fallback profiles (Cassandra/Randy/Phoebe), and Storyteller Altar chat.

- **Entry**: `Source/RimMindStorytellerMod.cs` (`RimMindSubmodBase<RimMindStorytellerSettings>`, `OwnerModId = "RimMindStoryteller"`).
- **Director & Pipeline**: `Source/Storyteller/StorytellerComp_RimMindDirector.cs` -> `StorytellerRequestCoordinator.cs` -> `StorytellerRequestState.cs` -> `RimMindIncidentSelector.cs` / `StorytellerResponseParserPure.cs` / `IncidentSelectionPolicy.cs` -> `StorytellerNotificationService.cs`.
- **State & Math**: `Source/Memory/StorytellerMemory.cs` (WorldComponent), `Source/Memory/TensionMath.cs` (closed-form piecewise analytical `ComputeAdaptiveDecay`, step-size invariant across the 0.75 threshold).
- **Event Subscriptions**: `Source/Patch/StorytellerGameEventHandlers.cs` subscribes to `RimMindAPI.GameEvents.Subscribe<IncidentExecutedGameEvent>`. Storyteller installs **zero** `[HarmonyPatch]` classes.
- **Context & Cross-Mod Providers**: `Source/Storyteller/StorytellerContextProviderRegistrar.cs` registers:
  - `IncidentOutput` JSON schema + scenarios `ScenarioIds.Storyteller` and `StorytellerRequestIds.ChatScenarioId` (`"StorytellerChat"`).
  - Scenario-scoped `priority: 1.0f` overrides suppressing Core's generic colonist L0 defaults (`system_instruction`, `world_rules`, `npc_task_instruction`).
  - 7 scenario-guarded providers (`storyteller_system`, `storyteller_rules`, `storyteller_task`, `storyteller_context`, `storyteller_reactions`, `storyteller_dialogue`, `storyteller_recent_incidents`).
  - Public static provider `storyteller.state_brief` via `RimMindAPI.Providers.RegisterStaticProvider` for external bridges (e.g., RimTalk).
- **Altar Chat**: `Source/UI/Window_StorytellerDialogue.cs` inherits `RimMindChatWindowBase` with dedicated `ChatModId = "RimMind.StorytellerChat"` and `ChatScenarioId`.
- **Cross-Mod Memory**: Only via `RimMindAPI.Memory.AddNarratorMemory` / `GetRecentNarrations`. Never access `RimMind-Memory` internals or `Core.Internal`.

## Invariants

- All `ContextProviderDef` entries must keep explicit scenario guards; world-scoped providers accept `PawnId == 0`.
- `FallbackProfile.ChooseCategorySlot(sample01)` must map `sample01 == 1.0f` to the last positive-weight slot (never wrap to `ThreatBig`).
- `StorytellerMemory` mutations publish `StorytellerStateChangedEvent.Publish()`.
- `StorytellerComp_RimMindFallback` and `Defs/StorytellerDefs/RimMindDirector.xml` remain scoped to `Map_PlayerHome`.
- Use `RimMindAPI.Text.TrOr(key, englishFallback, ...)` everywhere; zero raw `.Translate(`.
- Never call `Find.Storyteller` or `IncidentDef.Worker.CanFireNow` off the main thread.

## Verification

```bash
dotnet test Tests/RimMindStoryteller.Tests.csproj -c Release -m:2 /p:BuildInParallel=false
dotnet build Source/RimMindStoryteller.csproj -c Release -m:2 /p:BuildInParallel=false
```
