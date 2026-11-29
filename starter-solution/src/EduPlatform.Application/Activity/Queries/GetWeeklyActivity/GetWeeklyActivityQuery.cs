using Ardalis.Result;
using EduPlatform.Application.Common.Caching;
using MediatR;

namespace EduPlatform.Application.Activity.Queries.GetWeeklyActivity;

/// <summary>Sidebar activity widget (Ch.18/21). Cached 5 min per user; progress commands invalidate it.</summary>
[Cached(300, Key = "WeeklyActivity:{UserId}")]
public record GetWeeklyActivityQuery : IRequest<Result<WeeklyActivityDto>>;

public record WeeklyActivityDto(
    int[]  MinutesByDay,     // 7 values: Mon=0 … Sun=6
    int    TotalMinutes,
    string PerformanceLabel);
