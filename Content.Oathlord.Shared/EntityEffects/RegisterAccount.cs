// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Oathlord.Shared.Economy;
using Content.Oathlord.Shared.Economy.Systems;
using Content.Shared.EntityEffects;

namespace Content.Oathlord.Shared.EntityEffects;

public sealed partial class RegisterAccount : EntityEffectBase<RegisterAccount>
{
    [DataField]
    public int Stored;
}

public sealed partial class RegisterAccountEffectSystem : EntityEffectSystem<MetaDataComponent, RegisterAccount>
{
    [Dependency] private OathlordEconomySystem _economy = default!;

    protected override void Effect(Entity<MetaDataComponent> entity, ref EntityEffectEvent<RegisterAccount> args)
    {
        var account = new AccountData
        {
            Name = entity.Comp.EntityName,
            Stored = args.Effect.Stored,
        };

        _economy.AddAccountToEconomy(account);
    }
}
