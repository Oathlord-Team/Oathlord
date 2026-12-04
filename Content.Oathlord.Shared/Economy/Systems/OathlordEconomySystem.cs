// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Shared.GameTicking;
using Content.Shared.Popups;
using Content.Shared.Station.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Oathlord.Shared.Economy.Systems;

/// <summary>
/// This system-clutter handles all of the economic functions of Oathlord.
///
/// Oathlord has one main currency, Nar, which is used for the central economy.
/// In most cases, there can only be one economy (on the main map).
///
/// This is split into partial classes so it's not one big file with tons of methods.
/// Check the individual classes for what you need.
/// </summary>
public sealed partial class OathlordEconomySystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    [Dependency] private EntityQuery<EconomyMapComponent> _econMapQuery = default!;

    /// <summary>
    /// All active economies loaded, gets cleared when a round restarts.
    /// </summary>
    [ViewVariables]
    private HashSet<Entity<EconomyMapComponent>> _activeEconomies = new();

    public override void Initialize()
    {
        base.Initialize();

        InitializeMachine();
        InitializeCurrency();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _activeEconomies.Clear();
    }

    [SubscribeLocalEvent]
    private void OnEconomyMapInit(Entity<EconomyMapComponent> ent, ref MapInitEvent args)
    {
        _activeEconomies.Add(ent);
    }

    [SubscribeLocalEvent]
    private void OnEconomyShutdown(Entity<EconomyMapComponent> ent, ref ComponentShutdown args)
    {
        _activeEconomies.Remove(ent);
    }

    [SubscribeLocalEvent]
    private void OnReset(RoundRestartCleanupEvent ev)
    {
        _activeEconomies.Clear();
    }

    [EventSubscription]
    private void OnRequestAccountConfirmation(RequestAccountConfirmation msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { Valid: true } player)
            return;

        if (GetCurrentEconomy(player) is not { } economy)
            return;

        if (GetAccount(economy.AsNullable(), msg.Name, msg.Password) == null)
        {
            _popup.PopupCursor("You entered incorrect account details", player, PopupType.MediumCaution);
            return;
        }

        msg.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnPlayerSpawn(PlayerSpawnCompleteEvent ev)
    {
        // We automatically register all players into the economy
        if (GetCurrentEconomy(ev.Mob) is not { } economy)
            return;

        var nullableEconomy = economy.AsNullable();

        var account = CreateAccount(nullableEconomy, Name(ev.Mob), 0);
        AddAccountToEconomy(nullableEconomy, account);
    }

    #region Public API

    /// <summary>
    /// Adds an account to an economy.
    /// </summary>
    public void AddAccountToEconomy(Entity<EconomyMapComponent?> ent, AccountData account)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (GetAccount(ent, account.Name, account.Password) != null)
            return; // don't add accounts with same password...

        ent.Comp.ActiveAccounts.Add(account);
        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));
    }

    /// <summary>
    /// Removes an account from an economy
    /// </summary>
    public void RemoveAccountFromEconomy(Entity<EconomyMapComponent?> ent, AccountData account)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (GetAccount(ent, account.Name, account.Password) is not { } acc)
            return;

        ent.Comp.ActiveAccounts.Remove(acc);
        DirtyField(ent, nameof(EconomyMapComponent.ActiveAccounts));
    }

    /// <summary>
    /// Creates an account for a specific economy.
    /// This function does not register the account, use <see cref="AddAccountToEconomy"/>.
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="name">The name of account</param>
    /// <param name="stored">How much money do we have on the account</param>
    /// <returns>The account that was created</returns>
    public AccountData CreateAccount(Entity<EconomyMapComponent?> ent, string name, int stored)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return new();

        var account = CreateAccount(name, ent.Comp.AccountId, stored);

        ent.Comp.AccountId++;
        DirtyField(ent, nameof(EconomyMapComponent.AccountId));

        return account;
    }

    /// <summary>
    /// Creates and returns an <see cref="AccountData"/> instance.
    /// </summary>
    /// <param name="name">The name of the account</param>
    /// <param name="passwordId">The unique identifier, for the password</param>
    /// <param name="stored">How much money do we have on the account</param>
    public AccountData CreateAccount(string name, int passwordId, int stored)
    {
        // todo: make the letters more random
        var password = $"ACC{passwordId:D4}"; // fun fact: D creates leading 0s
        return new AccountData(name, password, stored);
    }

    /// <summary>
    /// Returns the economy the user is residing in.
    /// If the user is in another map without an economy, then this will return null.
    /// </summary>
    public Entity<EconomyMapComponent>? GetCurrentEconomy(EntityUid user)
    {
        if (_station.GetOwningStation(user) is not { } station || !_econMapQuery.TryComp(station, out var mapEconomy))
            return null;

        return (station, mapEconomy);
    }

    /// <summary>
    /// Returns the total amount of currency this economy has stored
    /// </summary>
    public int GetTotalEconomyStored(Entity<EconomyMapComponent?> ent)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return 0;

        return ent.Comp.TotalStored;
    }

    /// <summary>
    /// Withdraws a specific amount of currencies from the economy.
    /// Does not accept negative values.
    /// </summary>
    public bool TryWithdrawFromEconomy(Entity<EconomyMapComponent?> ent, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> toWithdraw)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return false;

        var total = GetTotalFromCurrencies(ent.Comp.TotalStored, toWithdraw);
        if (total == 0)
            return false;

        foreach (var (cur, storedValue) in ent.Comp.StoredCurrencies)
        {
            if (!toWithdraw.TryGetValue(cur, out var value) || value < 0 || value > storedValue)
            {
                return false;
            }

            ent.Comp.StoredCurrencies[cur] = Math.Clamp(ent.Comp.StoredCurrencies[cur] - toWithdraw[cur], 0, int.MaxValue);
        }

        DirtyField(ent, nameof(EconomyMapComponent.StoredCurrencies));
        return true;
    }

    /// <summary>
    /// Gets the loan interest specified by the economy
    /// </summary>
    public float GetLoanInterest(Entity<EconomyMapComponent?> ent)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return 0f;

        return ent.Comp.LoanInterest;
    }

    /// <summary>
    /// Gets the loan interest specified by the economy
    /// </summary>
    /// <param name="user">A user to get the economy from</param>
    public float GetLoanInterest(EntityUid user)
    {
        if (GetCurrentEconomy(user) is not { } economy)
            return 0f;

        return economy.Comp.LoanInterest;
    }

    /// <summary>
    /// Sets the stored currencies of the map's currency to a specific amount
    /// </summary>
    /// <param name="ent">The map economy</param>
    /// <param name="currencies">The currencies to set them to</param>
    public void SetStoredCurrencies(Entity<EconomyMapComponent?> ent, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> currencies)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.StoredCurrencies = currencies;
        DirtyField(ent, nameof(EconomyMapComponent.StoredCurrencies));

        foreach (var (cur, value) in currencies)
        {
            AdjustEconomyTotal(ent, GetCurrencyTotal(cur, value));
        }
    }

    /// <summary>
    /// Adjusts the stored currencies in the economy
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="currency">The currency prototype to adjust</param>
    /// <param name="value">How much to adjust it for</param>
    public void AdjustStoredCurrencies(Entity<EconomyMapComponent?> ent, ProtoId<EconomyCurrencyPrototype> currency, int value)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (!ent.Comp.StoredCurrencies.ContainsKey(currency))
            return;

        ent.Comp.StoredCurrencies[currency] += value;
        DirtyField(ent, nameof(EconomyMapComponent.StoredCurrencies));

        AdjustEconomyTotal(ent, GetCurrencyTotal(currency, value));
    }

    /// <summary>
    /// Returns the stored currencies in the economy
    /// </summary>
    public Dictionary<ProtoId<EconomyCurrencyPrototype>, int> GetStoredCurrencies(Entity<EconomyMapComponent?> ent)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return new();

        return ent.Comp.StoredCurrencies;
    }

    /// <summary>
    /// Adjusts the total stored amount of the economy
    /// </summary>
    /// <param name="uid">An entity on the same station as the economy</param>
    /// <param name="value">The value to adjust the total stored amount of the economy with</param>
    public void AdjustEconomyTotal(EntityUid uid, int value)
    {
        if (GetCurrentEconomy(uid) is not { } econ)
            return;

        AdjustEconomyTotal(econ.AsNullable(), value);
    }

    /// <summary>
    /// Adjusts the total stored amount of the economy
    /// </summary>
    /// <param name="ent">The economy</param>
    /// <param name="value">The value to adjust the total stored amount of the economy with</param>
    public void AdjustEconomyTotal(Entity<EconomyMapComponent?> ent, int value)
    {
        if (!_econMapQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        ent.Comp.TotalStored += value;
        DirtyField(ent, nameof(EconomyMapComponent.TotalStored));
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Helper to get the total amount from currencies, and check if its enough versus our stored amount.
    /// Does not accept negative values.
    /// </summary>
    /// <param name="stored">The total stored amount we have in our accounts or economy</param>
    /// <param name="currencies">The currencies to check against</param>
    /// <returns></returns>
    private int GetTotalFromCurrencies(int stored, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> currencies)
    {
        var total = 0;
        foreach (var (cur, amount) in currencies)
        {
            if (amount < 0)
                continue;

            var curValue = GetCurrencyTotal(cur, amount);
            total += curValue;
        }

        if (total > stored)
            return 0;

        return total;
    }

    /// <summary>
    /// Helper to get the total amount from currencies
    /// Does not accept negative values.
    /// </summary>
    /// <param name="currencies">The currencies to check against</param>
    /// <returns></returns>
    private int GetTotalFromCurrencies(Dictionary<ProtoId<EconomyCurrencyPrototype>, int> currencies)
    {
        var total = 0;
        foreach (var (cur, amount) in currencies)
        {
            if (amount < 0)
                continue;

            var curValue = GetCurrencyTotal(cur, amount);
            total += curValue;
        }

        return total;
    }

    #endregion
}

/// <summary>
/// Enum that defines a transaction type.
/// </summary>
[Serializable, NetSerializable]
public enum EconomyTransaction : byte
{
    Withdraw,
    Deposit,
}

/// <summary>
/// Raised from client to server, in order to check if the account has correct details.
/// </summary>
/// <param name="name">The name of the account</param>
/// <param name="password">The password of the account</param>
[Serializable, NetSerializable]
public sealed class RequestAccountConfirmation(string name, string password) : HandledEntityEventArgs
{
    public string Name = name;
    public string Password = password;
}
