// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Oathlord.Shared.Quest.Components;
using Content.Shared.Station.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestMapSystem : EntitySystem
{
    [Dependency] private StationSystem _station = default!;
    [Dependency] private QuestSystem _quest = default!;
    [Dependency] private SharedContainerSystem _container = default!;

    [Dependency] private EntityQuery<QuestMapComponent> _questMapQuery = default!;
    [Dependency] private EntityQuery<QuestComponent> _questQuery = default!;

    [SubscribeLocalEvent]
    private void OnCompInit(Entity<QuestMapComponent> ent, ref ComponentInit args)
    {
        ent.Comp.Container = _container.EnsureContainer<Container>(ent, QuestMapComponent.ContainerId);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<QuestMapComponent> ent, ref ComponentShutdown args)
    {
        _container.ShutdownContainer(ent.Comp.Container);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<QuestMapComponent> ent, ref MapInitEvent args)
    {
        var q = _quest.CreateQuest("test", "test2", "none");
        InsertQuest(ent.AsNullable(), q);
    }

    public Entity<QuestMapComponent>? GetQuestMap(EntityUid user)
    {
        if (_station.GetOwningStation(user) is not { } station|| !_questMapQuery.TryComp(station, out var questMap))
            return null;

        return (station, questMap);
    }

    public bool HasQuest(Entity<QuestMapComponent?> ent, EntityUid quest)
    {
        if (!_questMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return false;

        return ent.Comp.Container.ContainedEntities.Contains(quest);
    }

    public List<EntityUid> GetQuests(Entity<QuestMapComponent?> ent)
    {
        if (!_questMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return new();

        return ent.Comp.Container.ContainedEntities.ToList();
    }

    public void AddQuest(Entity<QuestMapComponent?> ent, [ForbidLiteral] EntProtoId questProto)
    {
        if (!_questMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var quest = PredictedSpawn(questProto);
        InsertQuest(ent, quest);
    }

    public void InsertQuest(Entity<QuestMapComponent?> ent, EntityUid quest)
    {
        if (!_questMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (!_container.Insert(quest, ent.Comp.Container) || !_questQuery.HasComp(quest))
        {
            Log.Error($"{ToPrettyString(quest)} does not have quest component.");
            Del(quest);
        }
    }
}
