// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on entities that represent quests.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState(fieldDeltas: true)]
public sealed partial class QuestComponent : Component
{
    /// <summary>
    /// Whether the quest has been marked as completed.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Completed;

    /// <summary>
    /// A hashset of registered users for this quest.
    /// </summary>
    [ViewVariables, AutoNetworkedField]
    public HashSet<EntityUid> Registered = new();
}
