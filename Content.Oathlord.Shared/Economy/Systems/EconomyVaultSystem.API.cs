// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Oathlord.Shared.Economy.Systems;

public sealed partial class EconomyVaultSystem
{
    /// <summary>
    /// Adds an entity to a vault tile
    /// </summary>
    /// <param name="ent">The vault tile</param>
    /// <param name="economy">The economy</param>
    /// <param name="uid">The entity to add</param>
    public void AddToVault(Entity<VaultTileComponent?> ent, Entity<EconomyMapComponent> economy, EntityUid uid)
    {
        if (!_vaultTileQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        // We are not using a hashset because, even though it de-dupes elements,
        // the events and components will still get added, and we don't want that since it'll trigger economy changes.
        if (ent.Comp.Stored.Contains(uid))
            return;

        ent.Comp.Stored.Add(uid);
        Dirty(ent);

        var active = EnsureComp<ActiveVaultEntityComponent>(uid);
        active.VaultTile = ent;
        Dirty(uid, active);

        // Different components calculate economy changes differently, so we let them handle the event themselves.
        // This is even more important for entities that own containers.
        var ev = new AddedToVaultEvent(economy, ent);
        RaiseLocalEvent(uid, ref ev);
    }

    /// <summary>
    /// Adds an entity to a vault tile
    /// </summary>
    /// <param name="ent">The vault tile</param>
    /// <param name="uid">The entity to add</param>
    public void AddToVault(Entity<VaultTileComponent?> ent, EntityUid uid)
    {
        if (!_vaultTileQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (_economy.GetCurrentEconomy(uid) is not { } economy)
            return;

        AddToVault(ent, economy, uid);
    }

    /// <summary>
    /// Removes an entity from a vault tile
    /// </summary>
    /// <param name="ent">The vault tile</param>
    /// <param name="economy">The economy</param>
    /// <param name="uid">The entity to remove</param>
    public void RemoveFromVault(Entity<VaultTileComponent?> ent, Entity<EconomyMapComponent> economy, EntityUid uid)
    {
        if (!_vaultTileQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (!ent.Comp.Stored.Contains(uid))
            return;

        ent.Comp.Stored.Remove(uid);
        Dirty(ent);

        // Reasoning is same as in the Add method
        var ev = new RemovedFromVaultEvent(economy, ent);
        RaiseLocalEvent(uid, ref ev);

        RemCompDeferred<ActiveVaultEntityComponent>(uid);
    }

    /// <summary>
    /// Removes an entity from a vault tile
    /// </summary>
    /// <param name="ent">The vault tile</param>
    /// <param name="uid">The entity to remove</param>
    public void RemoveFromVault(Entity<VaultTileComponent?> ent, EntityUid uid)
    {
        if (!_vaultTileQuery.Resolve(ent.Owner, ref ent.Comp))
            return;

        if (_economy.GetCurrentEconomy(ent) is not { } economy)
            return;

        RemoveFromVault(ent, economy, uid);
    }

    /// <summary>
    /// Gathers currencies from all vault tiles, and splits or transfers them to a target entity.
    /// </summary>
    /// <param name="target">The target entity to send the currencies to</param>
    /// <param name="proto">The prototype of the currency we want to gather</param>
    /// <param name="amount">The amount we want to gather</param>
    /// <returns></returns>
    public bool SpawnVaultCurrencies(EntityUid target, ProtoId<EconomyCurrencyPrototype> proto, int amount)
    {
        // We can't get entities outside pvs...
        if (_net.IsClient)
            return false;

        var ev = new GetVaultCurrenciesEvent(target, null, proto, amount);

        var eqe = EntityQueryEnumerator<VaultTileComponent>();
        while (eqe.MoveNext(out var uid, out var vault))
        {
            var storedEntities = vault.Stored.ToArray();
            foreach (var stored in storedEntities)
            {
                if (ev.Remaining <= 0)
                    break;

                ev.VaultTile = uid;
                RaiseLocalEvent(stored, ref ev);
            }

            if (ev.Remaining <= 0)
                break; // we're done once this amount is reached...
        }

        return ev.Remaining <= 0;
    }
}

/// <summary>
/// Raised when an entity is added to a vault tile.
/// </summary>
/// <param name="Economy">The economy the entity belongs to</param>
/// <param name="VaultTile">The vault tile that the entity was added to</param>
/// <param name="Handled">Whether this event should be considered handled</param>
[ByRefEvent]
public record struct AddedToVaultEvent(EntityUid Economy, EntityUid VaultTile, bool Handled = false);

/// <summary>
/// Raised when an entity is removed from a vault tile.
/// </summary>
/// <param name="Economy">The economy the entity belongs to</param>
/// <param name="VaultTile">The vault tile that the entity was removed from</param>
/// <param name="Handled">Whether this event should be considered handled</param>
[ByRefEvent]
public record struct RemovedFromVaultEvent(EntityUid Economy, EntityUid VaultTile, bool Handled = false);

/// <summary>
/// Raised when getting the currencies of an entity inside the vault.
/// </summary>
/// <param name="Target">The entity that wants the currencies (usually a machine). Currencies will be spawned on this entity</param>
/// <param name="VaultTile">The vault tile the entity/currency belongs to</param>
/// <param name="Currency">The currency prototype we want</param>
/// <param name="Remaining">Gets modified in the event; the remaining currencies we have left to give to the <see cref="Target"/></param>
[ByRefEvent]
public record struct GetVaultCurrenciesEvent(EntityUid Target, EntityUid? VaultTile, ProtoId<EconomyCurrencyPrototype> Currency, int Remaining);
