// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy;
using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Oathlord.Shared.Economy.Systems;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Oathlord.Client.Economy.UI;

[UsedImplicitly]
public sealed partial class EconomyMachineBoundInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    /*
      I hate this but I Don't care enough to refactor it again
     */

    private OathlordEconomySystem? _economy;

    private EconomyMachineWindow? _window;

    protected override void Open()
    {
        base.Open();

        _economy = EntMan.System<OathlordEconomySystem>();

       _window = this.CreateWindow<EconomyMachineWindow>();
       _window.SetOwner(Owner);

       _window.Populate();

       _window.RequestTransaction += RequestTransaction;

       _window.RequestGrantLoan += RequestGrantLoan;
       _window.RequestPayLoan += RequestPayLoan;
    }

    private void RequestPayLoan(AccountData account, LoanData loan)
    {
        SendPredictedMessage(new EconomyPayLoanMessage(loan, account));

        _window?.UpdateInfo(GetAccount(account));
    }

    private void RequestGrantLoan(AccountData account, LoanData loan)
    {
        SendPredictedMessage(new EconomyAddLoanMessage(loan, account));
        _window?.UpdateInfo(GetAccount(account));
    }

    private void RequestTransaction(AccountData account, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> currencies, EconomyTransaction type)
    {
        SendPredictedMessage(new EconomyTransactionMessage(account, currencies, type));
        _window?.UpdateInfo(GetAccount(account));
    }

    /// <summary>
    /// Returns the updated account from the economy, so UI data updates correctly
    /// </summary>
    private AccountData? GetAccount(AccountData data)
    {
        if (_economy is not { } econSystem || econSystem.GetCurrentEconomy(Owner) is not { } econ)
            return null;

        return _economy.GetAccount(econ.AsNullable(), data.Name, data.Password);
    }
}
