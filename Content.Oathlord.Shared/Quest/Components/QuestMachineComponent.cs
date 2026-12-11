// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on machines that show available quests, and can do operations on them.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class QuestMachineComponent : Component;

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

[Serializable, NetSerializable]
public enum QuestMachineUiKey : byte
{
    Key,
}
