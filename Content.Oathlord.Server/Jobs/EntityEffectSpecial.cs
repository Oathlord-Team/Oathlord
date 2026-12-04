// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Roles;
using JetBrains.Annotations;

namespace Content.Oathlord.Server.Jobs;

/// <summary>
/// Job Special that runs entity effects on the mob
/// </summary>
[UsedImplicitly]
public sealed partial class EntityEffectSpecial : JobSpecial
{
    /// <summary>
    /// The effects to run
    /// </summary>
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;

    public override void AfterEquip(EntityUid mob)
    {
        var entMan = IoCManager.Resolve<IEntityManager>();
        var effectSystem = entMan.System<SharedEntityEffectsSystem>();

        effectSystem.TryApplyEffects(mob, Effects);
    }
}
