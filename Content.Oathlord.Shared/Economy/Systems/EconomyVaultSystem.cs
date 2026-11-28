// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Shared.Stacks;
using Robust.Shared.Network;
using Robust.Shared.Physics.Events;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Oathlord.Shared.Economy.Systems;

public sealed partial class EconomyVaultSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private OathlordEconomySystem _economy = default!;
    [Dependency] private EconomyValueSystem _value = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    [Dependency] private EntityQuery<StackComponent> _stackQuery = default!;
    [Dependency] private EntityQuery<EconomyValueComponent> _economyValueQuery = default!;
    [Dependency] private EntityQuery<EconomyCurrencyComponent> _economyCurrencyQuery = default!;
    [Dependency] private EntityQuery<ActiveVaultEntityComponent> _activeVaultQuery = default!;

    [SubscribeLocalEvent]
    private void OnStartCollide(Entity<VaultTileComponent> ent, ref StartCollideEvent args)
    {
        var other = args.OtherEntity;
        if (_activeVaultQuery.HasComp(other))
            return; // don't do any operations if we are colliding with another vault tile

        if (!_economyValueQuery.TryComp(args.OtherEntity, out var value) || _economy.GetCurrentEconomy(other) is not { } economy)
            return;

        ent.Comp.Stored.Add(other);
        Dirty(ent);

        EnsureComp<ActiveVaultEntityComponent>(other);

        // If it's a currency, we must register it to the economy
        if (_economyCurrencyQuery.TryComp(other, out var currency))
        {
            var amount = _stack.GetCount(other);
            _economy.AdjustStoredCurrencies(economy.AsNullable(), currency.Currency, amount);

            return;
        }

        // Otherwise, just register it to the total economy amount
        var actual = _value.GetValue((args.OtherEntity, value));
        _economy.AdjustEconomyTotal(ent, actual);
    }

    [SubscribeLocalEvent]
    private void OnEndCollide(Entity<VaultTileComponent> ent, ref EndCollideEvent args)
    {
        var other = args.OtherEntity;
        if (!ent.Comp.Stored.Contains(other))
            return;

        RemCompDeferred<ActiveVaultEntityComponent>(other);

        ent.Comp.Stored.Remove(other);
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<ActiveVaultEntityComponent> ent, ref ComponentShutdown args)
    {
        if (_timing.ApplyingState)
            return;

        if (!_economyValueQuery.TryComp(ent, out var value) || _economy.GetCurrentEconomy(ent) is not { } economy)
            return;

        // Unregister everything from here on below
        if (_economyCurrencyQuery.TryComp(ent, out var currency))
        {
            var amount = _stack.GetCount(ent.Owner);
            _economy.AdjustStoredCurrencies(economy.AsNullable(), currency.Currency, -amount);

            return;
        }

        var actual = _value.GetValue((ent, value));
        _economy.AdjustEconomyTotal(ent, -actual);
    }

    [SubscribeLocalEvent]
    private void OnStackChanged(Entity<ActiveVaultEntityComponent> ent, ref StackCountChangedEvent args)
    {
        // Too lazy to explain, check out https://meowmew.mintlify.app/en/ss14-by-example/prediction-guide#igametiming-applyingstate
        if (_timing.ApplyingState)
            return;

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

        var targetCoords = Transform(target).Coordinates;
        var reached = 0;

        var eqe = EntityQueryEnumerator<VaultTileComponent>();
        while (eqe.MoveNext(out _, out var vault))
        {
            foreach (var stored in vault.Stored)
            {
                var remaining = amount - reached;
                if (remaining <= 0)
                    break;

                if (!_economyCurrencyQuery.TryComp(stored, out var currency) || !_stackQuery.TryComp(stored, out var stack))
                    continue;

                if (currency.Currency != proto)
                    continue;

                Entity<StackComponent> stacked = (stored, stack);

                var count = _stack.GetCount(stacked.AsNullable());
                if (count > remaining)
                {
                    if (_stack.Split(stacked.AsNullable(), remaining, targetCoords) == null)
                        continue;

                    reached += remaining;
                }
                else
                {
                    _transform.SetWorldPosition(stored, targetCoords.Position);
                    RemCompDeferred<ActiveVaultEntityComponent>(stored);

                    reached += count;
                }
            }

            if (reached >= amount)
                break; // we're done once this amount is reached...
        }

        return reached == amount;
    }
}
