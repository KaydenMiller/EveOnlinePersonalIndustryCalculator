using System;
using System.Diagnostics;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Observability;

/// <summary>
/// Extension methods for Activity (span) instrumentation.
/// </summary>
public static class SpanHelpers
{
    /// <summary>
    /// Records an error on the span: sets status to Error, tags error.type and error.message.
    /// </summary>
    public static Activity? RecordError(this Activity? activity, Exception exception)
    {
        if (activity is null) return null;

        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.SetTag("error.type", exception.GetType().FullName);
        activity.SetTag("error.message", exception.Message);

        return activity;
    }

    /// <summary>
    /// Sets user context tags on the span following OTel semantic conventions.
    /// </summary>
    public static Activity? SetUserContext(this Activity? activity, CharacterId? characterId, string? characterName)
    {
        if (activity is null) return null;

        if (characterId.HasValue)
            activity.SetTag("user.id", characterId.Value.Value.ToString());

        if (characterName is not null)
            activity.SetTag("user.name", characterName);

        return activity;
    }
}
