using Content.Shared.EntityEffects;
using Content.Shared.Roles;
using JetBrains.Annotations;

namespace Content.Oathlord.Server.Jobs;

[UsedImplicitly]
public sealed partial class EntityEffectSpecial : JobSpecial
{
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;

    public override void AfterEquip(EntityUid mob)
    {
        var entMan = IoCManager.Resolve<IEntityManager>();
        var effectSystem = entMan.System<SharedEntityEffectsSystem>();

        effectSystem.TryApplyEffects(mob, Effects);
    }
}
