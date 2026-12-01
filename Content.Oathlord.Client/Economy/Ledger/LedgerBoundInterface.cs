using Robust.Client.UserInterface;

namespace Content.Oathlord.Client.Economy.Ledger;

public sealed class LedgerBoundInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private LedgerWindow? _ledgerWindow;

    protected override void Open()
    {
        base.Open();

        _ledgerWindow = this.CreateWindow<LedgerWindow>();
    }
}

