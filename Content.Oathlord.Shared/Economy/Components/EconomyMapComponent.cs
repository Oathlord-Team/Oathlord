// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Oathlord.Shared.Economy.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Economy.Components;

/// <summary>
/// Component applied to the map to store information about accounts, and anything related to the economy.
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(OathlordEconomySystem))]
[AutoGenerateComponentState(fieldDeltas: true)]
public sealed partial class EconomyMapComponent : Component
{
    /// <summary>
    /// All the active accounts in this economy
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<Economy.AccountData> ActiveAccounts = new();

    /// <summary>
    /// The currencies we currently have stored
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public Dictionary<ProtoId<EconomyCurrencyPrototype>, int> StoredCurrencies = new();

    /// <summary>
    /// The total amount of value the economy has.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int TotalStored;

    /// <summary>
    /// How much interest does the economy get from loans.
    /// This can be increased throughout the round via the bank machine... TODO: use it later
    /// </summary>
    [DataField, AutoNetworkedField]
    public float LoanInterest = 0.1f;

    /// <summary>
    /// In order to generate a unique ID for this economy's accounts,
    /// we need to increment it. Since there can be multiple economies, it's better to store this in the component.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int AccountId;
}
