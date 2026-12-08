// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestMapSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;

    [Dependency] private EntityQuery<QuestMapComponent> _questMapQuery = default!;
    [Dependency] private EntityQuery<QuestComponent> _questQuery = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<QuestMapComponent> ent, ref MapInitEvent args)
    {
        _container.EnsureContainer<Container>(ent, QuestMapComponent.ContainerId);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<QuestMapComponent> ent, ref ComponentShutdown args)
    {
        _container.ShutdownContainer(ent.Comp.Container);
    }

    public void AddQuest(Entity<QuestMapComponent?> ent, [ForbidLiteral] EntProtoId questProto)
    {
        if (!_questMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (!PredictedTrySpawnInContainer(questProto, ent, QuestMapComponent.ContainerId, out var quest) || quest is not { } questEnt)
            return;

        InsertQuest(ent, questEnt);
    }

    public void InsertQuest(Entity<QuestMapComponent?> ent, EntityUid quest)
    {
        if (!_questMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (!_questQuery.HasComp(quest))
        {
            Log.Error($"{ToPrettyString(quest)} does not have quest component.");
            Del(quest);
        }
    }
}
