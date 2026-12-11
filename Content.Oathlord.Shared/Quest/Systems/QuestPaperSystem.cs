// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;

namespace Content.Oathlord.Shared.Quest.Systems;

/// <summary>
/// This handles...
/// </summary>
public sealed partial class QuestPaperSystem : EntitySystem
{
    [Dependency] private EntityQuery<QuestPaperComponent> _questPaperQuery = default!;

    public void SetQuest(Entity<QuestPaperComponent?> ent, EntityUid quest)
    {
        if (!_questPaperQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.Quest = quest;
        Dirty(ent);
    }
}
