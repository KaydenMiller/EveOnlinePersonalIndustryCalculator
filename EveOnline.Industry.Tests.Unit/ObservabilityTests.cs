using System.Diagnostics;
using System.Diagnostics.Metrics;
using EveOnline.Core.Ids;
using EveOnline.Industry.Observability;

namespace EveOnline.Industry.Tests.Unit;

public class ObservabilityTests
{
    [Test]
    public async Task SpanHelpers_RecordError_SetsStatusAndTags()
    {
        using var activitySource = new ActivitySource("Test.RecordError");
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Test.RecordError",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("TestOperation");
        await Assert.That(activity).IsNotNull();

        var exception = new InvalidOperationException("Something went wrong");
        var result = activity!.RecordError(exception);

        await Assert.That(result).IsNotNull();
        await Assert.That(activity.Status).IsEqualTo(ActivityStatusCode.Error);
        await Assert.That(activity.StatusDescription).IsEqualTo("Something went wrong");

        var errorType = activity.GetTagItem("error.type") as string;
        var errorMessage = activity.GetTagItem("error.message") as string;

        await Assert.That(errorType).IsEqualTo(typeof(InvalidOperationException).FullName);
        await Assert.That(errorMessage).IsEqualTo("Something went wrong");
    }

    [Test]
    public async Task SpanHelpers_SetUserContext_SetsUserTags()
    {
        using var activitySource = new ActivitySource("Test.SetUserContext");
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Test.SetUserContext",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("TestOperation");
        await Assert.That(activity).IsNotNull();

        var characterId = new CharacterId(123456789);
        var result = activity!.SetUserContext(characterId, "Test Pilot");

        await Assert.That(result).IsNotNull();

        var userId = activity.GetTagItem("user.id") as string;
        var userName = activity.GetTagItem("user.name") as string;

        await Assert.That(userId).IsEqualTo("123456789");
        await Assert.That(userName).IsEqualTo("Test Pilot");
    }

    [Test]
    public async Task SpanHelpers_RecordError_NullActivity_ReturnsNull()
    {
        Activity? nullActivity = null;
        var exception = new Exception("Test error");

        var result = nullActivity.RecordError(exception);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task AppObservability_MetricInstruments_Exist()
    {
        await Assert.That(AppObservability.EsiRequestsCounter).IsNotNull();
        await Assert.That(AppObservability.DbQueriesCounter).IsNotNull();
        await Assert.That(AppObservability.SyncOperationsCounter).IsNotNull();
        await Assert.That(AppObservability.SyncErrorsCounter).IsNotNull();
        await Assert.That(AppObservability.EsiRequestDuration).IsNotNull();
        await Assert.That(AppObservability.DbQueryDuration).IsNotNull();
        await Assert.That(AppObservability.SyncDuration).IsNotNull();
        await Assert.That(AppObservability.Tracer).IsNotNull();
        await Assert.That(AppObservability.AppMeter).IsNotNull();
    }

    [Test]
    public async Task AppObservability_Counter_CanRecord()
    {
        // Verify that calling Add on counters does not throw.
        // If any of these throw, the test will fail with an unhandled exception.
        AppObservability.EsiRequestsCounter.Add(1);
        AppObservability.DbQueriesCounter.Add(1);
        AppObservability.SyncOperationsCounter.Add(1);
        AppObservability.SyncErrorsCounter.Add(1);

        // If we reach here, no exceptions were thrown
        await Assert.That(true).IsTrue();
    }
}
