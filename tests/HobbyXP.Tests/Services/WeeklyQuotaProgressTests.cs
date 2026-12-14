using HobbyXP.Helpers;
using HobbyXP.Models.Enums;
using HobbyXP.Services;
using HobbyXP.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace HobbyXP.Tests.Services;

public sealed class WeeklyQuotaProgressTests : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly WeeklyQuotaService _sut;

    public WeeklyQuotaProgressTests()
    {
        _factory = new TestDbContextFactory();
        var xp = new XpService(_factory, new FakeLevelUpMessenger());
        _sut = new WeeklyQuotaService(_factory, xp);
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task CurrentWeekProgress_ReturnsEmpty_WhenDisciplineDisabled()
    {
        var progress = await _sut.GetCurrentWeekProgressAsync();
        Assert.Empty(progress);
        Assert.Empty(WeeklyQuotaRules.TrackedSources);
        Assert.Empty(DailyQuotaRules.TrackedSources);
    }

    [Fact]
    public async Task EvaluateClosedWeeks_DoesNotPenalizeAnyHobby()
    {
        await using (var db = _factory.CreateDbContext())
        {
            var profile = await db.PlayerProfiles.SingleAsync();
            profile.WeeklyQuotaTrackingStartedAtUtc = DateTime.SpecifyKind(
                DateTime.Today.AddDays(-21),
                DateTimeKind.Utc);
            profile.DailyQuotaTrackingStartedAtUtc = DateTimeHelper.ToUtcFromLocalDate(DateTime.Today.AddDays(-7));
            db.HobbyProgresses.Add(new Models.Core.HobbyProgress
            {
                PlayerProfileId = profile.Id,
                SourceType = MilestoneSourceType.Gym,
                TotalXp = 1500,
                CurrentLevel = 2,
                SpendableXp = 1500
            });
            await db.SaveChangesAsync();
        }

        await _sut.EvaluateClosedWeeksAsync();

        await using (var db = _factory.CreateDbContext())
        {
            Assert.False(await db.WeeklyQuotaEvaluations.AnyAsync());
            Assert.False(await db.DailyQuotaEvaluations.AnyAsync());
        }
    }

    [Fact]
    public async Task NotifyActivity_OnAnyHobby_DoesNotCreateEvaluations()
    {
        await _sut.NotifyActivityAsync(MilestoneSourceType.Running, DateTime.Today);
        await _sut.NotifyActivityAsync(MilestoneSourceType.Gym, DateTime.Today);
        await _sut.NotifyActivityAsync(MilestoneSourceType.Diet, DateTime.Today);
        await _sut.NotifyActivityAsync(MilestoneSourceType.Book, DateTime.Today);
        await _sut.NotifyActivityAsync(MilestoneSourceType.Media, DateTime.Today);
        await _sut.NotifyActivityAsync(MilestoneSourceType.Puzzle, DateTime.Today);

        await using var db = _factory.CreateDbContext();
        Assert.False(await db.WeeklyQuotaEvaluations.AnyAsync());
        Assert.False(await db.DailyQuotaEvaluations.AnyAsync());
    }
}
