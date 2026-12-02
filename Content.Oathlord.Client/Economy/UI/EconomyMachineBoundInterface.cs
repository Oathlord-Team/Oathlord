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
    private EconomyMachineWindow? _window;

    protected override void Open()
    {
        base.Open();

       _window = this.CreateWindow<EconomyMachineWindow>();
       _window.SetOwner(Owner);

       _window.Populate();

       _window.RequestTransaction += RequestTransaction;

       _window.RequestGrantLoan += RequestGrantLoan;
       _window.RequestPayLoan += RequestPayLoan;
    }

    private void RequestPayLoan(string accountName, LoanData loan)
    {
        SendPredictedMessage(new EconomyPayLoanMessage(loan, accountName));
        _window?.UpdateInfo();
    }

    private void RequestGrantLoan(string accountName, LoanData loan)
    {
        SendPredictedMessage(new EconomyAddLoanMessage(loan, accountName));
        _window?.UpdateInfo();
    }

    private void RequestTransaction(string accountName, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> currencies, EconomyTransaction type)
    {
        SendPredictedMessage(new EconomyTransactionMessage(accountName, currencies, type));
        _window?.UpdateInfo();
    }
}
