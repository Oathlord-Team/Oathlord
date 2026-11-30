using System.Collections.Generic;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Oathlord.Shared.Economy.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Oathlord.Economy;

public sealed class VaultTest : InteractionTest
{
    [SidedDependency(Side.Server)] private OathlordEconomySystem _economy = default!;
    [SidedDependency(Side.Server)] private EconomyVaultSystem _vault = default!;

    private readonly EntProtoId _floorVault = "FloorVaultEntity";
    private readonly EntProtoId _coin = "Na";

    /// <summary>
    /// The starting currencies of the economy we're gonna test against.
    /// </summary>
    private static readonly Dictionary<ProtoId<EconomyCurrencyPrototype>, int> StartingEconomy = new()
    {
        { "Na", 0 },
        { "Nar", 0},
        { "Nara", 0},
    };

    [Test]
    [Description("Checks that entities get registered and de-registered correctly to the vault")]
    public async Task VaultTileTest()
    {
        var pair = Pair;
        var map = await pair.CreateTestMap();

        var mapUid = map.MapUid;
        Entity<EconomyMapComponent> econMap = default!;

        await Server.WaitPost(() =>
        {
            // Setup the economy
            var econMapComp = SEntMan.EnsureComponent<EconomyMapComponent>(mapUid);
            econMap = (mapUid, econMapComp);
            _economy.SetStoredCurrencies(econMap.AsNullable(), StartingEconomy);
        });

        await Server.WaitAssertion(() =>
        {
            var na = SSpawnAtPosition(_coin, map.GridCoords);
            Assert.That(SEntMan.HasComponent<EconomyValueComponent>(na), Is.True);
            Assert.That(SEntMan.TryGetComponent<EconomyCurrencyComponent>(na, out var currency), Is.True);

            var vault = SSpawnAtPosition(_floorVault, map.GridCoords);
            Assert.That(SEntMan.HasComponent<VaultTileComponent>(vault), Is.True);

            _vault.AddToVault(vault, econMap, na);
            Assert.That(SEntMan.HasComponent<ActiveVaultEntityComponent>(na), Is.True);

            var addedVault = _economy.GetStoredCurrencies(econMap.AsNullable());
            Assert.Multiple(() =>
            {
                Assert.That(addedVault.TryGetValue(currency.Currency, out var value), Is.True);
                Assert.That(value, Is.GreaterThan(0));
            });

            _vault.RemoveFromVault(vault, econMap, na);

            var removedVault = _economy.GetStoredCurrencies(econMap.AsNullable());
            Assert.Multiple(() =>
            {
                Assert.That(removedVault.TryGetValue(currency.Currency, out var value), Is.True);
                Assert.That(value, Is.Zero);
            });
        });
    }
}
