// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Shared.Popups;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Economy.Systems;

/// <summary>
/// Public API for anything related to <see cref="EconomyCurrencyPrototype"/>
/// </summary>
public sealed partial class OathlordEconomySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private EconomyVaultSystem _vault = default!;

    /// <summary>
    /// Caching the values of the currencies, because economy is gonna use them a lot
    /// </summary>
    private Dictionary<ProtoId<EconomyCurrencyPrototype>, int> _allCurrencyValues = new();

    private void InitializeCurrency()
    {
        LoadValues();
    }

    #region Event Handlers

    [SubscribeLocalEvent]
    private void OnReload(PrototypesReloadedEventArgs args)
    {
        if (!args.WasModified<EconomyCurrencyPrototype>())
            return;

        LoadValues();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets the total amount of the currency, by multiplying the currency's value with a specified amount.
    /// </summary>
    public int GetCurrencyTotal([ForbidLiteral] ProtoId<EconomyCurrencyPrototype> currencyProto, int amount)
    {
        if (!_allCurrencyValues.TryGetValue(currencyProto, out var value))
            return 0;

        return value * amount;
    }

    /// <summary>
    /// Gets the value of a currency prototype
    /// </summary>
    public int GetCurrencyValue([ForbidLiteral] ProtoId<EconomyCurrencyPrototype> currencyProto)
    {
        if (!_allCurrencyValues.TryGetValue(currencyProto, out var value))
            return 0;

        return value;
    }

    #endregion

    /// <summary>
    /// Spawns the physical <see cref="EntProtoId"/> of the currencies provided, from the vault
    /// </summary>
    private void SpawnPhysicalFromCurrencies(EntityUid target, Dictionary<ProtoId<EconomyCurrencyPrototype>, int> currencies)
    {
        foreach (var (cur, amount) in currencies)
        {
            if (amount <= 0)
                continue;

            if (_net.IsServer && !_vault.SpawnVaultCurrencies(target, cur, amount))
            {
                _popup.PopupEntity("The are not enough coins in the vault to do the withdrawal", target, PopupType.Medium);
                return;
            }
        }
    }

    private void LoadValues()
    {
        _allCurrencyValues.Clear();
        foreach (var proto in ProtoMan.EnumeratePrototypes<EconomyCurrencyPrototype>())
        {
            _allCurrencyValues.Add(proto, proto.Value);
        }
    }
}
