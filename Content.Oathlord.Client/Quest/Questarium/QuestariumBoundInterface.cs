// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Quest.Components;
using Content.Oathlord.Shared.Quest.Systems;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Oathlord.Client.Quest.Questarium;

[UsedImplicitly]
public sealed partial class QuestariumBoundInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private QuestMapSystem _quest = default!;

    private QuestariumWindow? _window;
    private QuestariumRegisterWindow? _registerWindow;

    protected override void Open()
    {
        base.Open();

        var owner = Owner;
        if (_quest.GetQuestMap(owner) is not { } questMap)
            return;

        var quests = _quest.GetQuests(questMap.AsNullable());
        if (quests.Count == 0)
            return;

        _window = this.CreateWindow<QuestariumWindow>();

        _window.Populate(quests, EntMan);

        _window.PrintQuestRequest += args => SendPredictedMessage(new QuestPrintMessage(args));
        _window.OpenRegisterWindowRequest += OpenRegisterWindowRequest;

        _window.OnClose += WindowOnOnClose;
    }

    private void WindowOnOnClose()
    {
        _registerWindow?.Close();
    }

    private void OpenRegisterWindowRequest(NetEntity quest)
    {
        _registerWindow = this.CreateWindow<QuestariumRegisterWindow>();
        _registerWindow.Populate(EntMan, new()); // todo: implement guild system
    }
}
