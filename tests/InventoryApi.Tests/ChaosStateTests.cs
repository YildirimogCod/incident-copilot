using InventoryApi.Chaos;

namespace InventoryApi.Tests;

public sealed class ChaosStateTests
{
    [Fact]
    public void Update_ThenReset_ReturnsUpdatedSnapshotAndThenResetsToDefaults()
    {
        // Arrange
        var chaosState = new ChaosState();

        // Act - Update
        var updated = chaosState.Update(latencyMs: 2500, forceError500: true, simulateDbLock: true);
        var snapshotAfterUpdate = chaosState.GetSnapshot();

        // Assert - Update
        Assert.Equal(new ChaosSettings(2500, true, true), updated);
        Assert.Equal(new ChaosSettings(2500, true, true), snapshotAfterUpdate);

        // Act - Reset
        var reset = chaosState.Reset();
        var snapshotAfterReset = chaosState.GetSnapshot();

        // Assert - Reset
        Assert.Equal(new ChaosSettings(0, false, false), reset);
        Assert.Equal(new ChaosSettings(0, false, false), snapshotAfterReset);
    }
}
