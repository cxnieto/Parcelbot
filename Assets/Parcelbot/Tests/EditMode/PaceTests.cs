using NUnit.Framework;

public class PaceTests
{
    [Test]
    public void SpeedRampsAndCaps()
    {
        Assert.AreEqual(Pace.StartSpeed, Pace.Speed(0f), 1e-4f);
        Assert.Greater(Pace.Speed(20f), Pace.Speed(0f));
        Assert.AreEqual(Pace.MaxSpeed, Pace.Speed(9999f), 1e-4f);
    }

    [Test]
    public void GapGrowsWithSpeedSoJumpsStayFair()
    {
        Assert.Greater(Pace.MinGap(Pace.MaxSpeed), Pace.MinGap(Pace.StartSpeed));
    }

    [Test]
    public void FullJumpClearsTallestObstacle()
    {
        Assert.Greater(Pace.JumpApex, Pace.TallestObstacle + 0.3f);
    }

    [Test]
    public void AirTimeCoversWidestObstacleAtStartSpeed()
    {
        Assert.Greater(Pace.AirTime * Pace.StartSpeed, Pace.WidestObstacle * 2f);
    }

    [TestCase(0f, 0, 0)]
    [TestCase(120.7f, 0, 120)]
    [TestCase(50f, 2, 100)]
    [TestCase(-5f, -1, 0)]
    public void ScoreCombinesDistanceAndParcels(float meters, int parcels, int expected)
    {
        Assert.AreEqual(expected, Pace.Score(meters, parcels));
    }
}
