// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy.Systems;
using Content.Shared.EntityEffects;

namespace Content.Oathlord.Shared.EntityEffects;

/// <summary>
/// Effect that modifies an account's value. This uses the entity's name to search for the account.
/// </summary>
public sealed partial class ModifyAccount : EntityEffectBase<ModifyAccount>
{
    /// <summary>
    /// How much to add to the existing account.
    /// </summary>
    [DataField]
    public int Stored;
}

public sealed partial class RegisterAccountEffectSystem : EntityEffectSystem<MetaDataComponent, ModifyAccount>
{
    [Dependency] private OathlordEconomySystem _economy = default!;

    protected override void Effect(Entity<MetaDataComponent> entity, ref EntityEffectEvent<ModifyAccount> args)
    {
        if (_economy.GetCurrentEconomy(entity) is not { } econ)
            return;

        var econNullable = econ.AsNullable();
        if (_economy.GetAccount(econNullable, Name(entity)) is not { } account)
            return;

        _economy.ModifyAccount(econNullable, account, args.Effect.Stored);
    }
}
