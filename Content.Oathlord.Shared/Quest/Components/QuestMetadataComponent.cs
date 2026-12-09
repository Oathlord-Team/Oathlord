// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used for tracking info about a quest, like authors and other non-vital to the gameplay text.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class QuestMetadataComponent : Component
{
    /// <summary>
    /// The people, or person, who made this quest.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string Authors = string.Empty;
}
