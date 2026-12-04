// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Systems;
using Robust.Shared.Serialization;

namespace Content.Oathlord.Shared.Economy;

/// <summary>
/// A record that represents an account in the economy.
/// </summary>
[Serializable, NetSerializable, DataRecord]
public partial record struct AccountData
{
    /// <summary>
    /// The name of this account.
    /// For players, it automatically gets assigned to their name once the round starts.
    /// </summary>
    public string Name = string.Empty;

    /// <summary>
    /// THe password of this account.
    /// This is required to do operations on it.
    /// </summary>
    public string Password = string.Empty;

    /// <summary>
    /// The current amount of currency this entity has stored in the bank.
    /// For our purposes, this variable is considered the lowest tier currency (which is copper aka Na).
    /// However, it can be converted into silver and gold via other functions (100 copper = 1 silver, 100 silver = 1 gold).
    /// IMPORTANT: This indicates how much "ownership" the user has over the bank's vault/treasury! It does not act as a mini-bank.
    ///
    /// This is a <see cref="int"/> because float values generally add an extra layer of complexity we don't need.
    /// </summary>
    public int Stored;

    /// <summary>
    /// A list of loans this account owns.
    /// Check <see cref="LoanData"/> for more information about what is considered a loan in the economy.
    /// </summary>
    public List<LoanData> Loans = new();

    /// <summary>
    /// A list of transactions this entity has done. Used as a way to track their transaction history.
    /// </summary>
    public List<TransactionData> Transactions = new();

    public AccountData(string name, string password, int stored = 0)
    {
        Name = name;
        Password = password;
        Stored = stored;
    }

    public bool Equals(AccountData? other)
    {
        if (other is not { } accountData)
            return false;

        return accountData.Name == Name && accountData.Password == Password;
    }

    public override int GetHashCode()
    {
        return Name?.GetHashCode() ?? 0;
    }
}

/// <summary>
/// A loan can be granted by the economy in order to gain extra money, however they must be paid within a specified timeframe.
/// The final loan to be paid is calculated like this:
///
/// <see cref="Amount"/> + (<see cref="Amount"/> * <see cref="EconomyMapComponent.LoanInterest"/>)
/// </summary>
[Serializable, NetSerializable, DataRecord]
public partial record struct LoanData
{
    /// <summary>
    /// todo: this should be an in-game day once we add those, not timespan...
    /// Specifies a timeframe in which we should pay this loan
    /// This does not really have any use case, but in-game it should act as a crime to not pay your loans in time
    /// </summary>
    public TimeSpan DueTime;

    /// <summary>
    /// How much this loan is in the economy's main currency
    /// This does not include the final amount with the interest rate
    /// </summary>
    public int Amount;

    /// <summary>
    /// Whether this loan is paid, or not
    /// </summary>
    public bool Paid;

    /// <summary>
    /// The reason as to why this loan exists. Appears on the bank machine's UI for the specified account
    /// It can be nullable because it is optional to specify one
    /// </summary>
    public string? Reason;
}

[Serializable, NetSerializable, DataRecord]
public partial record struct TransactionData
{
    /// <summary>
    /// The amount that was present in this transaction
    /// </summary>
    public int Amount;

    /// <summary>
    /// The entity that initiated this transaction
    /// </summary>
    public string Initiator = "Unknown";

    /// <summary>
    /// The type of transaction it was
    /// </summary>
    public EconomyTransaction Type = EconomyTransaction.Deposit;
}
