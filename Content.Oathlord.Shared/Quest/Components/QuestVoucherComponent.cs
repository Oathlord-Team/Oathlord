// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on papers that represent an existing quest.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class QuestVoucherComponent : Component
{
    /// <summary>
    /// The quest this paper represents.
    /// Data will automatically be filled in this paper to show this quest.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? Quest;

    /// <summary>
    /// The people who are assigned to this quest voucher.
    /// </summary>
    [DataField, AutoNetworkedField]
    public HashSet<EntityUid> Participants = new();
}
