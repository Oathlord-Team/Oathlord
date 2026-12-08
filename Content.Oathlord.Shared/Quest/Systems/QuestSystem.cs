// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestSystem : EntitySystem
{
    [Dependency] private MetaDataSystem _meta = default!;

    [Dependency] private EntityQuery<QuestComponent> _questQuery = default!;
    [Dependency] private EntityQuery<QuestMetadataComponent> _questMetadataQuery = default!;

    private static readonly EntProtoId<QuestComponent> DummyQuest = "DummyQuest";
}
