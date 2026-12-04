// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Shared.IdentityManagement;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Economy.Systems;

/// <summary>
/// Public API for anything related to economy accounts.
///
/// Accounts are part of the economy and rely on the bank for money.
///
/// Withdrawing will take money out of the bank (and therefore, reduce the amount stored on the user's account)
/// to give the player a physical version of the money.
///
/// Depositing will increase the account's stored money.
///
/// Accounts don't store individual coins like the economy's bank, rather they store one value.
/// Just like euros, as an example. Your account has 5000euros, not 10 * 50 + 9 * 500 euro bills.
/// But when withdrawing, you can withdraw however many bill types you want.
///
/// The economy holds the physical version of the currencies in their bank (vault/treasury).
/// </summary>
public sealed partial class OathlordEconomySystem
{
    #region Public API

    /// <summary>
    /// Adds a specified amount of currency to an account
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The account to deposit to</param>
    /// <param name="amount">The amount to adjust</param>
    public void AddCurrencyToAccount(Entity<EconomyMapComponent?> ent, AccountData accountData, int amount)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (GetAccount(ent, accountData.Name, accountData.Password) is not { } account)
            return;

        if (amount > GetTotalEconomyStored(ent))
            return;

        ModifyAccount(ent, account, amount);
    }

    /// <summary>
    /// Withdraws a specified amount of currencies from an account.
    /// </summary>
    /// <param name="ent">The economy from</param>
    /// <param name="accountData">The account</param>
    /// <param name="toGive">The amount of currencies to withdraw from the economy, to give to the player</param>
    /// <returns>If the withdrawing was successful</returns>
    public bool WithdrawFromAccount(Entity<EconomyMapComponent?> ent, AccountData accountData, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> toGive) =>
        WithdrawFromAccount(ent, accountData, toGive, null);

    /// <summary>
    /// Withdraws a specified amount of currency to an account.
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The name of the account</param>
    /// <param name="amount">The amount to withdraw, make sure its positive as negative values or zero won't work</param>
    public void WithdrawFromAccount(Entity<EconomyMapComponent?> ent, AccountData accountData, int amount) =>
        WithdrawFromAccount(ent, accountData, amount, null);

    public bool WithdrawFromAccount(Entity<EconomyMapComponent?> ent, AccountData accountData, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> toGive, EntityUid? initiator)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return false;

        if (GetAccount(ent, accountData.Name, accountData.Password) is not { } account)
            return false;

        var total= GetTotalFromCurrencies(account.Stored, toGive);
        if (total == 0)
            return false;

        WithdrawFromAccount(ent, accountData, total, initiator);
        return true;
    }

    public void WithdrawFromAccount(Entity<EconomyMapComponent?> ent, AccountData accountData, int amount, EntityUid? initiator)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp) || amount <= 0)
            return;

        if (GetAccount(ent, accountData.Name, accountData.Password) is not { } account)
            return;

        var toModify = Math.Clamp(account.Stored - amount, 0, int.MaxValue);
        ModifySetAccount(ent, account, toModify);

        if (initiator is not { } initiatorEnt)
            return;

        AddTransaction(ent, accountData, EconomyTransaction.Withdraw, amount, initiatorEnt);
    }

    /// <summary>
    /// Deposits a specified amount of currencies to an account.
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The account</param>
    /// <param name="toDeposit">The amount of currencies to withdraw from the economy, to deposit to the account</param>
    public void DepositToAccount(Entity<EconomyMapComponent?> ent, AccountData accountData, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> toDeposit) =>
        DepositToAccount(ent, accountData, toDeposit, null);

    /// <summary>
    /// Deposits a specified amount of currencies to an account.
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The account</param>
    /// <param name="toDeposit">The amount of currencies to withdraw from the economy, to deposit to the account</param>
    /// <param name="depositee">The entity that initiated this deposit (usually the operator of the bank machine)</param>
    public bool DepositToAccount(
        Entity<EconomyMapComponent?> ent,
        AccountData accountData,
        Dictionary<ProtoId<EconomyCurrencyPrototype>, int> toDeposit,
        EntityUid? depositee)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return false;

        if (GetAccount(ent, accountData.Name, accountData.Password) is not { } account)
            return false;

        // Here, unlike withdrawing, we don't have to check for how much we have stored, since it doesn't matter (we're adding up)
        var total= GetTotalFromCurrencies(toDeposit);
        if (total == 0)
            return false;

        // Prevents depositing insanely large amounts of coins. We just make the cap be the economy's total stored...
        if (total > GetTotalEconomyStored(ent))
            return false;

        var toModify = Math.Clamp(account.Stored + total, 0, int.MaxValue);
        ModifySetAccount(ent, account, toModify);

        if (depositee is not { } depositeeEnt)
            return false;

        AddTransaction(ent, account, EconomyTransaction.Deposit, total, depositeeEnt);
        return true;
    }

    /// <summary>
    /// Returns an account based on the name
    /// </summary>
    public AccountData? GetAccount(Entity<EconomyMapComponent?> ent, string accountName)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return null;

        foreach (var account in ent.Comp.ActiveAccounts)
        {
            if (account.Name == accountName)
                return account;
        }

        return null;
    }

    /// <summary>
    /// Returns all accounts, based on a name.
    /// </summary>
    public List<AccountData> GetAccounts(Entity<EconomyMapComponent?> ent, string accountName)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return new();

        var accounts = new List<AccountData>();
        foreach (var account in ent.Comp.ActiveAccounts)
        {
            if (account.Name == accountName)
                accounts.Add(account);
        }

        return accounts;
    }


    /// <summary>
    /// Returns an account based on the name and password.
    /// </summary>
    public AccountData? GetAccount(Entity<EconomyMapComponent?> ent, string accountName, string password)
    {
        var accounts = GetAccounts(ent, accountName);
        foreach (var acc in accounts)
        {
            if (acc.Password == password)
                return acc; // return the first found account only
        }

        return null;
    }

    /// <summary>
    /// Adjusts the value of the account by a certain amount
    /// </summary>
    public void ModifyAccount(Entity<EconomyMapComponent?> ent, AccountData account, int amount)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var accountIdx = ent.Comp.ActiveAccounts.IndexOf(account);
        if (accountIdx == -1)
            return;

        var accountToChange = ent.Comp.ActiveAccounts[accountIdx];
        accountToChange.Stored += amount;
        ent.Comp.ActiveAccounts[accountIdx] = accountToChange;

        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));
    }

    /// <summary>
    /// Sets the value of the account by a certain amount
    /// </summary>
    public void ModifySetAccount(Entity<EconomyMapComponent?> ent, AccountData account, int amount)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var accountIdx = ent.Comp.ActiveAccounts.IndexOf(account);
        if (accountIdx == -1)
            return;

        var accountToChange = ent.Comp.ActiveAccounts[accountIdx];
        accountToChange.Stored = amount;
        ent.Comp.ActiveAccounts[accountIdx] = accountToChange;

        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));
    }

    /// <summary>
    /// Adds a loan to an account
    /// </summary>
    public void AddAccountLoan(Entity<EconomyMapComponent?> ent, AccountData account, LoanData loan)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var accountIdx = ent.Comp.ActiveAccounts.IndexOf(account);
        if (accountIdx == -1)
            return;

        var accountToChange = ent.Comp.ActiveAccounts[accountIdx];
        accountToChange.Loans.Add(loan);
        ent.Comp.ActiveAccounts[accountIdx] = accountToChange;

        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));
    }

    /// <summary>
    /// Adds a transaction to an account
    /// </summary>
    public void AddAccountTransaction(Entity<EconomyMapComponent?> ent, AccountData account, TransactionData transaction)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var accountIdx = ent.Comp.ActiveAccounts.IndexOf(account);
        if (accountIdx == -1)
            return;

        var accountToChange = ent.Comp.ActiveAccounts[accountIdx];
        accountToChange.Transactions.Add(transaction);
        ent.Comp.ActiveAccounts[accountIdx] = accountToChange;

        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));
    }

    /// <summary>
    /// Pays a loan on the account.
    /// Outputs the amount we need to pay as <see cref="toPay"/>.
    /// </summary>
    /// <returns>True if we were able to pay it, false if not</returns>
    public bool ModifyAccountLoan(Entity<EconomyMapComponent?> ent, AccountData account, LoanData loan, out int toPay)
    {
        toPay = 0;
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return false;

        var accountIdx = ent.Comp.ActiveAccounts.IndexOf(account);
        if (accountIdx == -1)
            return false;

        var accountToChange = ent.Comp.ActiveAccounts[accountIdx];
        var loanIndex = accountToChange.Loans.IndexOf(loan);
        if (loanIndex == -1)
            return false;

        var storedLoan = accountToChange.Loans[loanIndex];
        var interest = GetLoanInterest(ent);

        toPay = storedLoan.Amount + (int)(interest * storedLoan.Amount);
        if (toPay > accountToChange.Stored || storedLoan.Paid)
            return false;

        storedLoan.Paid = true;

        accountToChange.Loans[loanIndex] = storedLoan;
        ent.Comp.ActiveAccounts[accountIdx] = accountToChange;

        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));

        return true;
    }

    #endregion

    #region Loan API

    /// <summary>
    /// Fetches all loans in a specified account
    /// </summary>
    public IEnumerable<LoanData>? GetLoans(Entity<EconomyMapComponent?> ent, AccountData account)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return null;

        return account.Loans;
    }

    /// <summary>
    /// Validates and adds a loan to an account
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The account</param>
    /// <param name="loan">The loan to add to the account</param>
    public void AddLoan(Entity<EconomyMapComponent?> ent, AccountData accountData, LoanData loan)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (GetAccount(ent, accountData.Name, accountData.Password) is not { } account)
            return;

        if (loan.Paid || loan.Amount <= 0 || loan.DueTime <= TimeSpan.Zero)
            return;

        AddAccountLoan(ent, account, loan);

        // Now we own the loan's amount to our account
        AddCurrencyToAccount(ent, accountData, loan.Amount);
    }

    /// <summary>
    /// Attempts to pay a loan with the account's stored amount.
    /// It uses the economy's current interest rate to calculate the final price
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The account</param>
    /// <param name="loan">The loan to pay from the entity's account</param>
    /// <returns>True if the loan was paid, false otherwise</returns>
    public bool TryPayLoan(Entity<EconomyMapComponent?> ent, AccountData accountData, LoanData loan)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return false;

        if (GetAccount(ent, accountData.Name, accountData.Password) is not { } account)
            return false;

        if (loan.Paid || loan.Amount <= 0)
            return false;

        if (!ModifyAccountLoan(ent, account, loan, out var toPay))
            return false;

        WithdrawFromAccount(ent, accountData, toPay);
        return true;
    }

    #endregion

    #region Transaction API

    /// <summary>
    /// Adds a transaction to this account's transaction history
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="accountData">The account</param>
    /// <param name="type">The type of transaction</param>
    /// <param name="amount">The amount that played in this transaction</param>
    /// <param name="initiator">The initiator of this transaction</param>
    public void AddTransaction(Entity<EconomyMapComponent?> ent, AccountData accountData, EconomyTransaction type, int amount, EntityUid initiator)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        var data = new TransactionData
        {
            Amount = amount,
            Initiator = Identity.Name(initiator, EntityManager),
            Type =  type
        };
        AddAccountTransaction(ent, accountData, data);
    }

    #endregion

}
