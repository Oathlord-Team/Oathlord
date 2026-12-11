// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestPaperSystem : EntitySystem
{
    [Dependency] private EntityQuery<QuestPaperComponent> _questPaperQuery = default!;

    /// <summary>
    /// Sets a quest to reference this paper.
    /// </summary>
    /// <param name="ent">The paper entity</param>
    /// <param name="quest">The quest entity</param>
    public void SetQuest(Entity<QuestPaperComponent?> ent, EntityUid quest)
    {
        if (!_questPaperQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.Quest = quest;
        Dirty(ent);
    }
}
