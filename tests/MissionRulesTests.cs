using JuegoChoques.Core;
using Xunit;

public class MissionRulesTests
{
    [Fact]
    public void Pending_while_the_tank_is_still_ahead()
    {
        Assert.Equal(MissionState.Pending, MissionRules.Update(MissionState.Pending, carZ: 100f, damage: 0, truckZ: 95f, tankZ: 120f));
    }

    [Fact]
    public void Passed_when_leaving_the_tank_behind_next_to_the_truck()
    {
        Assert.Equal(MissionState.Passed, MissionRules.Update(MissionState.Pending, carZ: 116f, damage: 0, truckZ: 102f, tankZ: 110f));
    }

    [Fact]
    public void Passed_when_the_truck_is_still_alongside()
    {
        Assert.Equal(MissionState.Passed, MissionRules.Update(MissionState.Pending, carZ: 114f, damage: 0, truckZ: 112f, tankZ: 108f));
    }

    [Fact]
    public void Failed_after_any_damage_before_the_crossing()
    {
        Assert.Equal(MissionState.Failed, MissionRules.Update(MissionState.Pending, carZ: 90f, damage: 1, truckZ: 95f, tankZ: 120f));
    }

    [Fact]
    public void Failed_when_the_truck_was_left_far_behind()
    {
        Assert.Equal(MissionState.Failed, MissionRules.Update(MissionState.Pending, carZ: 200f, damage: 0, truckZ: 120f, tankZ: 190f));
    }

    [Fact]
    public void Failed_when_crossing_the_tank_still_behind_the_truck()
    {
        Assert.Equal(MissionState.Failed, MissionRules.Update(MissionState.Pending, carZ: 100f, damage: 0, truckZ: 115f, tankZ: 90f));
    }

    [Theory]
    [InlineData(MissionState.Passed)]
    [InlineData(MissionState.Failed)]
    public void Result_does_not_change_once_decided(MissionState decided)
    {
        Assert.Equal(decided, MissionRules.Update(decided, carZ: 300f, damage: 5000, truckZ: 100f, tankZ: 50f));
    }
}
