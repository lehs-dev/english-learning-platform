namespace EStudy.Application.Engagement.Planning;

public sealed record PlanningSettings(
    short[] MinutesPerDayOptions,
    byte[] Stamp
);
