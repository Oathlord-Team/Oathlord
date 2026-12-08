// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Containers;
using Robust.Shared.GameStates;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on maps to track all quests.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class QuestMapComponent : Component
{
    public const string ContainerId = "quests";

    /// <summary>
    /// The container holding the quests.
    /// </summary>
    [ViewVariables]
    public Container Container = default!;
}
