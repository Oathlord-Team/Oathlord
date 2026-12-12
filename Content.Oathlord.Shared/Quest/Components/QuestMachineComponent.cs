// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on machines that show available quests, and can do operations on them.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class QuestMachineComponent : Component
{
    /// <summary>
    /// The voucher to output.
    /// </summary>
    [DataField]
    public EntProtoId VoucherProto = "QuestVoucher";

    /// <summary>
    /// The quest to output.
    /// </summary>
    [DataField]
    public EntProtoId QuestProto = "PaperQuest";
}

/// <summary>
/// Message that requests to print a quest
/// </summary>
[Serializable, NetSerializable]
public sealed class QuestPrintMessage(NetEntity quest) : BoundUserInterfaceMessage
{
    /// <summary>
    /// The quest that we want to print
    /// </summary>
    public NetEntity Quest = quest;
}

/// <summary>
/// Message that requests to print a voucher
/// </summary>
[Serializable, NetSerializable]
public sealed class VoucherPrintMessage(List<NetEntity> participants, NetEntity quest) : BoundUserInterfaceMessage
{
    /// <summary>
    /// The participants belonging to this voucher.
    /// </summary>
    public List<NetEntity> Participants = participants;

    /// <summary>
    /// The quest to attach to this voucher.
    /// </summary>
    public NetEntity Quest = quest;
}

[Serializable, NetSerializable]
public enum QuestMachineUiKey : byte
{
    Key,
}
