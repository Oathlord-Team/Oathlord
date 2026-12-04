// SPDX-License-Identifier: AGPL-3.0-or-later

using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Oathlord.Client.Economy.Ledger;

[UsedImplicitly]
public sealed class LedgerBoundInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private LedgerWindow? _ledgerWindow;

    protected override void Open()
    {
        base.Open();

        _ledgerWindow = this.CreateWindow<LedgerWindow>();
        _ledgerWindow.SetOwner(Owner);
        _ledgerWindow.Populate();
    }
}
