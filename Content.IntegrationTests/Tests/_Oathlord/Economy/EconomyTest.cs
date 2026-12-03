using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Oathlord.Shared.Economy;
using Content.Oathlord.Shared.Economy.Components;
using Content.Oathlord.Shared.Economy.Prototypes;
using Content.Oathlord.Shared.Economy.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Oathlord.Economy;

/// TODO: Add loan support sometime
public sealed class EconomyTest : GameTest
{
    [SidedDependency(Side.Server)] private OathlordEconomySystem _economy = default!;

    private const string AccountName = "dummy";

    /// <summary>
    /// The starting currencies of the economy we're gonna test against.
    /// </summary>
    private static readonly Dictionary<ProtoId<EconomyCurrencyPrototype>, int> StartingEconomy = new()
    {
        { "Na", 100 },
        { "Nar", 2},
        { "Nara", 20},
    };

    [Test]
    [Description("Tests that depositing and withdrawing work on an account within a given economy")]
    public async Task TransactionsTest()
    {
        var pair = Pair;
        var map = await pair.CreateTestMap();

        var uid = EntityUid.Invalid;
        var mapUid = map.MapUid;
        AccountData acc = default!;
        Entity<EconomyMapComponent> econMap = default!;

        await Server.WaitPost(() =>
        {
            var econMapComp = SEntMan.EnsureComponent<EconomyMapComponent>(mapUid);
            uid = SEntMan.SpawnAtPosition(null, map.GridCoords);
            econMap = (mapUid, econMapComp);

            acc = _economy.CreateAccount(econMap.AsNullable(), AccountName, 0);
            _economy.AddAccountToEconomy(econMap.AsNullable(), acc);

            _economy.SetStoredCurrencies(econMap.AsNullable(), StartingEconomy);
        });
        await pair.RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            //  Test that a second account with same name has different password
            var dummy = _economy.CreateAccount(econMap.AsNullable(), AccountName, 0);
            Assert.That(dummy.Equals(acc), Is.False);

            // Test depositing on an account
            _economy.AddCurrencyToAccount(econMap.AsNullable(), acc.Name, 10);

            var currency = _economy.GetAccount(econMap.AsNullable(), AccountName);
            Assert.That(currency?.Stored, Is.EqualTo(10));

            // Test withdrawing on an account
            _economy.WithdrawFromAccount(econMap.AsNullable(), acc.Name, 2);

            var withdrawn = _economy.GetAccount(econMap.AsNullable(), AccountName);
            Assert.That(withdrawn?.Stored, Is.EqualTo(8));

            // Try deposit more than economy total stored
            var total = _economy.GetTotalEconomyStored(econMap.AsNullable()) + 1;
            _economy.AddCurrencyToAccount(econMap.AsNullable(), acc.Name, total);

            var totalAcc = _economy.GetAccount(econMap.AsNullable(), AccountName);
            Assert.That(totalAcc?.Stored, Is.EqualTo(8)); // should stay the same

            // Try to withdraw more than we have stored
            var previousStored = _economy.GetTotalEconomyStored(econMap.AsNullable());
            _economy.TryWithdrawFromEconomy(econMap.AsNullable(),
                new Dictionary<ProtoId<EconomyCurrencyPrototype>, int>
            {
                { "Nara", 10000 }
            });
            Assert.That(econMap.Comp.TotalStored, Is.EqualTo(previousStored)); // should stay the same
        });

        await Server.WaitPost(() =>
        {
            SEntMan.DeleteEntity(uid);
            SEntMan.DeleteEntity(map.MapUid);
        });

        await pair.RunTicksSync(5);
    }
}
