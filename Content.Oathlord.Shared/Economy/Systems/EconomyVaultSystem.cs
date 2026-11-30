// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Oathlord.Shared.Economy.Components;
using Content.Shared.Body;
using Content.Shared.Hands;
using Content.Shared.Stacks;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Physics.Events;
using Robust.Shared.Timing;

namespace Content.Oathlord.Shared.Economy.Systems;

/// <summary>
/// The vault is a big room in the economy that contains entity tiles with <see cref="VaultTileComponent"/>.
///
/// Those tiles detect all entities, and if they are of value, they modify the economy.
/// If it's a container, it relays the add/removal to all contained entities.
///
/// In the vault, you usually store coins and items of value.
///
/// An item of value is considered an entity with <see cref="EconomyValueComponent"/>,
/// and a currency is a combination of <see cref="EconomyCurrencyComponent"/> and <see cref="EconomyValueComponent"/>.
/// </summary>
public sealed partial class EconomyVaultSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private OathlordEconomySystem _economy = default!;
    [Dependency] private EconomyValueSystem _value = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    [Dependency] private EntityQuery<BodyComponent> _bodyQuery = default!;
    [Dependency] private EntityQuery<VaultTileComponent> _vaultTileQuery = default!;
    [Dependency] private EntityQuery<EconomyCurrencyComponent> _economyCurrencyQuery = default!;
    [Dependency] private EntityQuery<ActiveVaultEntityComponent> _activeVaultQuery = default!;


    /*
        You may notice a lot of `_timing.ApplyingState` uses in this file.
        If you must know why, read up on https://meowmew.mintlify.app/en/ss14-by-example/prediction-guide#igametiming-applyingstate

        If you're too lazy to read, they mostly exist so UIs update the values correctly when displayed.
     */

    [SubscribeLocalEvent]
    private void OnStartCollide(Entity<VaultTileComponent> ent, ref StartCollideEvent args)
    {
        if (_timing.ApplyingState)
            return;

        var other = args.OtherEntity;
        if (_bodyQuery.HasComp(other)) // i don't wanna deal with people getting detected
            return;

        if (_activeVaultQuery.HasComp(other))
            return; // don't do any operations if we are colliding with another vault tile

        AddToVault(ent.AsNullable(), other);
    }

    [SubscribeLocalEvent]
    private void OnEndCollide(Entity<VaultTileComponent> ent, ref EndCollideEvent args)
    {
        if (_timing.ApplyingState)
            return;

        var other = args.OtherEntity;
        RemoveFromVault(ent.AsNullable(), other);
    }

    [SubscribeLocalEvent]
    private void OnPicked(Entity<ActiveVaultEntityComponent> ent, ref GotEquippedHandEvent args)
    {
        if (_timing.ApplyingState)
            return;

        // in case the item did not trigger EndCollide when getting picked up
        if (ent.Comp.VaultTile is not { } vault)
            return;

        RemoveFromVault(vault, ent);
    }

    [SubscribeLocalEvent]
    private void OnInsertedIntoVaultContainer(Entity<ActiveVaultEntityComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (_timing.ApplyingState)
            return;

        if (ent.Comp.VaultTile is not { } vault)
            return;

        AddToVault(vault, args.Entity);
    }

    [SubscribeLocalEvent]
    private void OnStackChanged(Entity<ActiveVaultEntityComponent> ent, ref StackCountChangedEvent args)
    {
        if (_timing.ApplyingState)
            return;

        // I fucking hate this btw but im tired
        if (_economy.GetCurrentEconomy(ent) is not { } economy)
            return;

        var change = args.NewCount - args.OldCount;
        if (_economyCurrencyQuery.TryComp(ent, out var currency))
        {
            _economy.AdjustStoredCurrencies(economy.AsNullable(), currency.Currency, change);
            return;
        }

        var actual = _value.GetBaseValue(ent.Owner) * change;
        _economy.AdjustEconomyTotal(ent, actual);
    }

    [SubscribeLocalEvent]
    private void OnGetCurrenciesVault(Entity<EconomyCurrencyComponent> ent, ref GetVaultCurrenciesEvent args)
    {
        var remaining = args.Remaining;
        if (ent.Comp.Currency != args.Currency || remaining <= 0)
            return;

        var coords = Transform(args.Target).Coordinates;
        var count = _stack.GetCount(ent.Owner);

        if (count > remaining)
        {
            if (_stack.Split(ent.Owner, remaining, coords) == null)
                return;

            args.Remaining = 0;
        }
        else
        {
            _transform.SetWorldPosition(ent, coords.Position);

            if (args.VaultTile is { } vaultTile)
                RemoveFromVault(vaultTile, ent);

            args.Remaining -= count;
        }
    }

    [SubscribeLocalEvent]
    private void OnGetCurrenciesVault(Entity<ContainerManagerComponent> ent, ref GetVaultCurrenciesEvent args)
    {
        foreach (var cont in ent.Comp.Containers)
        {
            foreach (var entity in cont.Value.ContainedEntities.ToArray())
            {
                if (args.Remaining <= 0)
                    return;

                RaiseLocalEvent(entity, ref args);
            }
        }
    }

    #region Economy Values Vault

    [SubscribeLocalEvent]
    private void OnValueAddedToVault(Entity<EconomyValueComponent> ent, ref AddedToVaultEvent args)
    {
        if (args.Handled || _economyCurrencyQuery.HasComp(ent))
            return;

        Log.Info($"ValueAdded: {ToPrettyString(ent)} value={ent.Comp.Value} handled={args.Handled}");

        var actual = _value.GetValue(ent.AsNullable());
        _economy.AdjustEconomyTotal(ent, actual);
    }

    [SubscribeLocalEvent]
    private void OnCurrencyAddedToVault(Entity<EconomyCurrencyComponent> ent, ref AddedToVaultEvent args)
    {
        if (args.Handled)
            return;

        var amount = _stack.GetCount(ent.Owner);
        _economy.AdjustStoredCurrencies(args.Economy, ent.Comp.Currency, amount);

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnValueRemovedFromVault(Entity<EconomyValueComponent> ent, ref RemovedFromVaultEvent args)
    {
        if (args.Handled || _economyCurrencyQuery.HasComp(ent))
            return;

        var actual = _value.GetValue(ent.AsNullable());
        _economy.AdjustEconomyTotal(ent, -actual);
    }

    [SubscribeLocalEvent]
    private void OnCurrencyRemovedFromVault(Entity<EconomyCurrencyComponent> ent, ref RemovedFromVaultEvent args)
    {
        if (_timing.ApplyingState)
            return;

        if (args.Handled)
            return;

        var amount = _stack.GetCount(ent.Owner);
        _economy.AdjustStoredCurrencies(args.Economy, ent.Comp.Currency, -amount);

        args.Handled = true;
    }

    #endregion

    #region Container Vault

    [SubscribeLocalEvent]
    private void OnContainerAddedToVault(Entity<ContainerManagerComponent> ent, ref AddedToVaultEvent args)
    {
        // Containers simply relay the add/removal to all the entities inside recursively
        var vault = args.VaultTile;
        foreach (var cont in ent.Comp.Containers)
        {
            foreach (var entity in cont.Value.ContainedEntities.ToArray())
            {
                AddToVault(vault, entity);
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnContainerRemovedToVault(Entity<ContainerManagerComponent> ent, ref RemovedFromVaultEvent args)
    {
        var vault = args.VaultTile;
        foreach (var cont in ent.Comp.Containers)
        {
            foreach (var entity in cont.Value.ContainedEntities.ToArray())
            {
                RemoveFromVault(vault, entity);
            }
        }
    }

    #endregion
}
