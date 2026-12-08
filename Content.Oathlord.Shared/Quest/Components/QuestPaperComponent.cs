using Robust.Shared.GameStates;

namespace Content.Oathlord.Shared.Quest.Components;

/// <summary>
/// Component used on papers that represent an existing quest.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class QuestPaperComponent : Component
{
    /// <summary>
    /// The quest this paper represents.
    /// Data will automatically be filled in this paper to show this quest.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid Quest;
}
