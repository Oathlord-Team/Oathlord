// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;
using Content.Shared.Examine;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Quest.Systems;

public sealed partial class QuestVoucherSystem : EntitySystem
{
    [Dependency] private MetaDataSystem _meta = default!;

    [Dependency] private EntityQuery<QuestVoucherComponent> _questPaperQuery = default!;

    /// <summary>
    /// Prints a voucher.
    /// </summary>
    /// <param name="target">The target entity to spawn the voucher on.</param>
    /// <param name="quest">The quest belonging to this voucher.</param>
    /// <param name="participants">The participants of this voucher.</param>
    /// <param name="voucherProto">The voucher entity prototype.</param>
    public void PrintVoucher(EntityUid target, EntityUid quest, List<EntityUid> participants, [ForbidLiteral] EntProtoId voucherProto)
    {
        var xform = Transform(target);

        var voucher = PredictedSpawnAtPosition(voucherProto, xform.Coordinates);
        var meta = MetaData(voucher);

        _meta.SetEntityDescription(voucher, $"A voucher for {Name(quest)}.", meta);

        SetQuest(voucher, quest);
        foreach (var participant in participants)
        {
            AddParticipant(voucher, participant);
        }
    }

    /// <summary>
    /// Sets a quest to reference this voucher.
    /// </summary>
    /// <param name="ent">The voucher entity</param>
    /// <param name="quest">The quest entity</param>
    public void SetQuest(Entity<QuestVoucherComponent?> ent, EntityUid quest)
    {
        if (!_questPaperQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.Quest = quest;
        Dirty(ent);
    }

    /// <summary>
    /// Adds a participant to the voucher.
    /// </summary>
    /// <param name="ent">The voucher entity</param>
    /// <param name="participant">The participant entity</param>
    public void AddParticipant(Entity<QuestVoucherComponent?> ent, EntityUid participant)
    {
        if (!_questPaperQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.Participants.Add(participant);
        Dirty(ent);
    }
}
