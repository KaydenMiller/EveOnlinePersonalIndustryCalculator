using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using NodaTime;

namespace EveOnline.Industry.Tests.Unit;

public class IndustryJobTests
{
    // --- GetProgressPercent ---

    [Test]
    public async Task GetProgressPercent_ActiveJob_Halfway_Returns50()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 2, 0, 0); // 2 hours
        var now = Instant.FromUtc(2026, 3, 1, 1, 0, 0); // 1 hour in

        var job = CreateActiveJob(start, end, durationSeconds: 7200);

        var progress = job.GetProgressPercent(now);

        await Assert.That(progress).IsEqualTo(50.0);
    }

    [Test]
    public async Task GetProgressPercent_ActiveJob_AtStart_Returns0()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 2, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: 7200);

        var progress = job.GetProgressPercent(start);

        await Assert.That(progress).IsEqualTo(0.0);
    }

    [Test]
    public async Task GetProgressPercent_ActiveJob_PastEnd_ClampedAt100()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 2, 0, 0);
        var now = Instant.FromUtc(2026, 3, 1, 3, 0, 0); // past end

        var job = CreateActiveJob(start, end, durationSeconds: 7200);

        var progress = job.GetProgressPercent(now);

        await Assert.That(progress).IsEqualTo(100.0);
    }

    [Test]
    public async Task GetProgressPercent_DeliveredJob_Returns100()
    {
        var job = new IndustryJob(1)
        {
            Status = IndustryJobStatus.Delivered,
            StartDate = Instant.FromUtc(2026, 3, 1, 0, 0, 0),
            EndDate = Instant.FromUtc(2026, 3, 1, 2, 0, 0),
            DurationSeconds = 7200
        };

        var progress = job.GetProgressPercent(Instant.FromUtc(2026, 3, 1, 1, 0, 0));

        await Assert.That(progress).IsEqualTo(100.0);
    }

    [Test]
    public async Task GetProgressPercent_ReadyJob_Returns100()
    {
        var job = new IndustryJob(1)
        {
            Status = IndustryJobStatus.Ready,
            StartDate = Instant.FromUtc(2026, 3, 1, 0, 0, 0),
            EndDate = Instant.FromUtc(2026, 3, 1, 2, 0, 0),
            DurationSeconds = 7200
        };

        var progress = job.GetProgressPercent(Instant.FromUtc(2026, 3, 1, 0, 30, 0));

        await Assert.That(progress).IsEqualTo(100.0);
    }

    [Test]
    public async Task GetProgressPercent_CancelledJob_Returns0()
    {
        var job = new IndustryJob(1)
        {
            Status = IndustryJobStatus.Cancelled,
            StartDate = Instant.FromUtc(2026, 3, 1, 0, 0, 0),
            EndDate = Instant.FromUtc(2026, 3, 1, 2, 0, 0),
            DurationSeconds = 7200
        };

        var progress = job.GetProgressPercent(Instant.FromUtc(2026, 3, 1, 1, 0, 0));

        await Assert.That(progress).IsEqualTo(0.0);
    }

    [Test]
    public async Task GetProgressPercent_ActiveJob_QuarterDone()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 4, 0, 0); // 4 hours
        var now = Instant.FromUtc(2026, 3, 1, 1, 0, 0); // 1 hour in

        var job = CreateActiveJob(start, end, durationSeconds: 14400);

        var progress = job.GetProgressPercent(now);

        await Assert.That(progress).IsEqualTo(25.0);
    }

    // --- GetRemainingTime ---

    [Test]
    public async Task GetRemainingTime_ActiveJob_ReturnsCorrectDuration()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 2, 0, 0);
        var now = Instant.FromUtc(2026, 3, 1, 1, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: 7200);

        var remaining = job.GetRemainingTime(now);

        await Assert.That(remaining.TotalHours).IsEqualTo(1.0);
    }

    [Test]
    public async Task GetRemainingTime_CompletedJob_ReturnsZero()
    {
        var job = new IndustryJob(1)
        {
            Status = IndustryJobStatus.Delivered,
            StartDate = Instant.FromUtc(2026, 3, 1, 0, 0, 0),
            EndDate = Instant.FromUtc(2026, 3, 1, 2, 0, 0),
            DurationSeconds = 7200
        };

        var remaining = job.GetRemainingTime(Instant.FromUtc(2026, 3, 1, 1, 0, 0));

        await Assert.That(remaining).IsEqualTo(Duration.Zero);
    }

    [Test]
    public async Task GetRemainingTime_ActiveJobPastEnd_ReturnsZero()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 2, 0, 0);
        var now = Instant.FromUtc(2026, 3, 1, 3, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: 7200);

        var remaining = job.GetRemainingTime(now);

        await Assert.That(remaining).IsEqualTo(Duration.Zero);
    }

    // --- GetRemainingTimeFormatted ---

    [Test]
    public async Task GetRemainingTimeFormatted_Days()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 3, 6, 30, 0); // 2d 6h 30m from start
        var now = Instant.FromUtc(2026, 3, 1, 0, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: (int)(end - start).TotalSeconds);

        var formatted = job.GetRemainingTimeFormatted(now);

        await Assert.That(formatted).IsEqualTo("2d 6h 30m");
    }

    [Test]
    public async Task GetRemainingTimeFormatted_Hours()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 5, 45, 30);
        var now = Instant.FromUtc(2026, 3, 1, 0, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: (int)(end - start).TotalSeconds);

        var formatted = job.GetRemainingTimeFormatted(now);

        await Assert.That(formatted).IsEqualTo("5h 45m 30s");
    }

    [Test]
    public async Task GetRemainingTimeFormatted_Minutes()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 0, 15, 20);
        var now = Instant.FromUtc(2026, 3, 1, 0, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: (int)(end - start).TotalSeconds);

        var formatted = job.GetRemainingTimeFormatted(now);

        await Assert.That(formatted).IsEqualTo("15m 20s");
    }

    [Test]
    public async Task GetRemainingTimeFormatted_Seconds()
    {
        var start = Instant.FromUtc(2026, 3, 1, 0, 0, 0);
        var end = Instant.FromUtc(2026, 3, 1, 0, 0, 45);
        var now = Instant.FromUtc(2026, 3, 1, 0, 0, 0);

        var job = CreateActiveJob(start, end, durationSeconds: 45);

        var formatted = job.GetRemainingTimeFormatted(now);

        await Assert.That(formatted).IsEqualTo("45s");
    }

    [Test]
    public async Task GetRemainingTimeFormatted_Complete()
    {
        var job = new IndustryJob(1)
        {
            Status = IndustryJobStatus.Delivered,
            StartDate = Instant.FromUtc(2026, 3, 1, 0, 0, 0),
            EndDate = Instant.FromUtc(2026, 3, 1, 2, 0, 0),
            DurationSeconds = 7200
        };

        var formatted = job.GetRemainingTimeFormatted(Instant.FromUtc(2026, 3, 1, 1, 0, 0));

        await Assert.That(formatted).IsEqualTo("Complete");
    }

    // --- GetActivityDisplayName ---

    [Test]
    public async Task GetActivityDisplayName_Manufacturing()
    {
        var job = new IndustryJob(1) { ActivityType = IndustryActivityType.Manufacturing };
        await Assert.That(job.GetActivityDisplayName()).IsEqualTo("Manufacturing");
    }

    [Test]
    public async Task GetActivityDisplayName_Invention()
    {
        var job = new IndustryJob(1) { ActivityType = IndustryActivityType.Invention };
        await Assert.That(job.GetActivityDisplayName()).IsEqualTo("Invention");
    }

    [Test]
    public async Task GetActivityDisplayName_Reaction()
    {
        var job = new IndustryJob(1) { ActivityType = IndustryActivityType.Reaction };
        await Assert.That(job.GetActivityDisplayName()).IsEqualTo("Reaction");
    }

    [Test]
    public async Task GetActivityDisplayName_ResearchME()
    {
        var job = new IndustryJob(1) { ActivityType = IndustryActivityType.ResearchME };
        await Assert.That(job.GetActivityDisplayName()).IsEqualTo("ME Research");
    }

    [Test]
    public async Task GetActivityDisplayName_ResearchTE()
    {
        var job = new IndustryJob(1) { ActivityType = IndustryActivityType.ResearchTE };
        await Assert.That(job.GetActivityDisplayName()).IsEqualTo("TE Research");
    }

    [Test]
    public async Task GetActivityDisplayName_Copying()
    {
        var job = new IndustryJob(1) { ActivityType = IndustryActivityType.Copying };
        await Assert.That(job.GetActivityDisplayName()).IsEqualTo("Copying");
    }

    // --- ParseStatus ---

    [Test]
    public async Task ParseStatus_Active()
    {
        await Assert.That(IndustryJob.ParseStatus("active")).IsEqualTo(IndustryJobStatus.Active);
    }

    [Test]
    public async Task ParseStatus_Delivered()
    {
        await Assert.That(IndustryJob.ParseStatus("delivered")).IsEqualTo(IndustryJobStatus.Delivered);
    }

    [Test]
    public async Task ParseStatus_Cancelled()
    {
        await Assert.That(IndustryJob.ParseStatus("cancelled")).IsEqualTo(IndustryJobStatus.Cancelled);
    }

    [Test]
    public async Task ParseStatus_Paused()
    {
        await Assert.That(IndustryJob.ParseStatus("paused")).IsEqualTo(IndustryJobStatus.Paused);
    }

    [Test]
    public async Task ParseStatus_Ready()
    {
        await Assert.That(IndustryJob.ParseStatus("ready")).IsEqualTo(IndustryJobStatus.Ready);
    }

    [Test]
    public async Task ParseStatus_Reverted()
    {
        await Assert.That(IndustryJob.ParseStatus("reverted")).IsEqualTo(IndustryJobStatus.Reverted);
    }

    [Test]
    public async Task ParseStatus_Unknown_DefaultsToActive()
    {
        await Assert.That(IndustryJob.ParseStatus("unknown_status")).IsEqualTo(IndustryJobStatus.Active);
    }

    [Test]
    public async Task ParseStatus_CaseInsensitive()
    {
        await Assert.That(IndustryJob.ParseStatus("ACTIVE")).IsEqualTo(IndustryJobStatus.Active);
        await Assert.That(IndustryJob.ParseStatus("Delivered")).IsEqualTo(IndustryJobStatus.Delivered);
    }

    // --- IndustryActivityType enum values ---

    [Test]
    public async Task ActivityType_EnumValues_MatchEve()
    {
        await Assert.That((int)IndustryActivityType.Manufacturing).IsEqualTo(1);
        await Assert.That((int)IndustryActivityType.ResearchTE).IsEqualTo(3);
        await Assert.That((int)IndustryActivityType.ResearchME).IsEqualTo(4);
        await Assert.That((int)IndustryActivityType.Copying).IsEqualTo(5);
        await Assert.That((int)IndustryActivityType.Invention).IsEqualTo(8);
        await Assert.That((int)IndustryActivityType.Reaction).IsEqualTo(11);
    }

    // --- CharacterBlueprint ---

    [Test]
    public async Task CharacterBlueprint_ParseQuantityToType_BPO()
    {
        await Assert.That(CharacterBlueprint.ParseQuantityToType(-2)).IsEqualTo(BlueprintType.Original);
    }

    [Test]
    public async Task CharacterBlueprint_ParseQuantityToType_BPC()
    {
        await Assert.That(CharacterBlueprint.ParseQuantityToType(-1)).IsEqualTo(BlueprintType.Copy);
    }

    [Test]
    public async Task CharacterBlueprint_ParseQuantityToType_StackedBPC()
    {
        await Assert.That(CharacterBlueprint.ParseQuantityToType(10)).IsEqualTo(BlueprintType.Copy);
    }

    // --- Helper ---

    private static IndustryJob CreateActiveJob(Instant start, Instant end, int durationSeconds)
    {
        return new IndustryJob(1)
        {
            JobId = 1,
            InstallerId = (CharacterId)12345L,
            Status = IndustryJobStatus.Active,
            ActivityType = IndustryActivityType.Manufacturing,
            StartDate = start,
            EndDate = end,
            DurationSeconds = durationSeconds,
            BlueprintTypeId = 24692,
            BlueprintTypeName = "Drake Blueprint",
            ProductTypeName = "Drake",
            Runs = 1
        };
    }
}
