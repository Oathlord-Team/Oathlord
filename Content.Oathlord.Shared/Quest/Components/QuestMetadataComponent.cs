// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Paper;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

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

    /// <summary>
    /// The paper to spawn this as, if we ever want to print it.
    /// </summary>
    [DataField]
    public EntProtoId<QuestPaperComponent> PaperProto = "PaperQuest";
}
