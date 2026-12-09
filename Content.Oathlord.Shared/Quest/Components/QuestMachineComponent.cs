// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on machines that show available quests, and can do operations on them.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class QuestMachineComponent : Component;

[Serializable, NetSerializable]
public enum QuestMachineUiKey : byte
{
    Key,
}
