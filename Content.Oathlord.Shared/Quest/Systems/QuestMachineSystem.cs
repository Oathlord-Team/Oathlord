// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestMachineSystem : EntitySystem
{
    [Dependency] private QuestSystem _quest = default!;
    [Dependency] private QuestVoucherSystem _questVoucher = default!;
    [Dependency] private QuestMapSystem _questMap = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<QuestMachineComponent>(QuestMachineUiKey.Key,
            subs =>
            {
                subs.Event<QuestPrintMessage>(OnQuestPrint);
                subs.Event<VoucherPrintMessage>(OnVoucherPrint);
            });
    }

    private void OnQuestPrint(Entity<QuestMachineComponent> ent, ref QuestPrintMessage args)
    {
        var quest = GetEntity(args.Quest);
        if (_questMap.GetQuestMap(ent) is not { } questMap || !_questMap.HasQuest(questMap.AsNullable(), quest))
            return;

        _quest.PrintQuest(quest, ent, ent.Comp.QuestProto);
    }

    private void OnVoucherPrint(Entity<QuestMachineComponent> ent, ref VoucherPrintMessage args)
    {
        var quest = GetEntity(args.Quest);
        if (_questMap.GetQuestMap(ent) is not { } questMap || !_questMap.HasQuest(questMap.AsNullable(), quest))
            return;

        _questVoucher.PrintVoucher(ent, quest, GetEntityList(args.Participants), ent.Comp.VoucherProto);
    }
}
