using TaskHandler.Services.Rates;

namespace TaskHandler.Tests.Rates;

public class HourlyRateResolverTests
{
    [Fact]
    public void Resolve_MemberRateWins()
    {
        Assert.Equal(50m, HourlyRateResolver.Resolve(50m, 40m, 30m));
        Assert.Equal(HourlyRateSource.Member, HourlyRateResolver.GetSource(50m, 40m, 30m));
    }

    [Fact]
    public void Resolve_WithoutMemberRate_UsesProjectRate()
    {
        Assert.Equal(40m, HourlyRateResolver.Resolve(null, 40m, 30m));
        Assert.Equal(HourlyRateSource.Project, HourlyRateResolver.GetSource(null, 40m, 30m));
    }

    [Fact]
    public void Resolve_WithOnlyUserDefault_UsesUserDefault()
    {
        Assert.Equal(30m, HourlyRateResolver.Resolve(null, null, 30m));
        Assert.Equal(HourlyRateSource.UserDefault, HourlyRateResolver.GetSource(null, null, 30m));
    }

    [Fact]
    public void Resolve_WithoutAnyRate_ReturnsNull()
    {
        Assert.Null(HourlyRateResolver.Resolve(null, null, null));
        Assert.Equal(HourlyRateSource.None, HourlyRateResolver.GetSource(null, null, null));
    }

    [Fact]
    public void Resolve_ZeroMemberRate_IsStillAnExplicitRate()
    {
        Assert.Equal(0m, HourlyRateResolver.Resolve(0m, 40m, 30m));
        Assert.Equal(HourlyRateSource.Member, HourlyRateResolver.GetSource(0m, 40m, 30m));
    }
}
