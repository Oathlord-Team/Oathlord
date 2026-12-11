// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;
using Content.Shared.Paper;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestMachineSystem : EntitySystem
{
    [Dependency] private QuestSystem _quest = default!;
    [Dependency] private QuestMapSystem _questMap = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<QuestMachineComponent>(QuestMachineUiKey.Key,
            subs =>
            {
                subs.Event<QuestPrintMessage>(OnQuestPrint);
            });
    }

    private void OnQuestPrint(Entity<QuestMachineComponent> ent, ref QuestPrintMessage args)
    {
        var quest = GetEntity(args.Quest);
        if (_questMap.GetQuestMap(ent) is not { } questMap || !_questMap.HasQuest(questMap.AsNullable(), quest))
            return;

        _quest.PrintQuest(quest, ent);
    }
}
