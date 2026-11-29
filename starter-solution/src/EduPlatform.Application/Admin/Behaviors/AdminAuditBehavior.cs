using System.Text.Json;
using Ardalis.Result;
using EduPlatform.Application.Common.Interfaces;
using EduPlatform.Domain.Admin;
using MediatR;

namespace EduPlatform.Application.Admin.Behaviors;

/// <summary>
/// Writes an AdminActionLog row for every <see cref="IAdminCommand"/> (Ch.20 §20.6).
/// Registered after TransactionBehavior, so it runs inside the same transaction:
/// the log row is saved together with the command's changes (or rolled back with them).
/// The generic constraint means MediatR only applies it to admin commands.
/// </summary>
public class AdminAuditBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IAdminCommand
{
    private readonly IRepository<AdminActionLog> _logRepo;
    private readonly ICurrentUserService _currentUser;

    public AdminAuditBehavior(IRepository<AdminActionLog> logRepo, ICurrentUserService currentUser)
    {
        _logRepo = logRepo;
        _currentUser = currentUser;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var response = await next(); // run the command first

        if (_currentUser.UserId is { } adminId)
        {
            var name = typeof(TRequest).Name;
            var outcome = response is IResult r ? r.Status.ToString() : "Completed";
            var details = JsonSerializer.Serialize(new { Request = request, Outcome = outcome });

            await _logRepo.AddAsync(new AdminActionLog(
                adminId,
                action: name,
                entityType: name.Replace("Command", ""),
                entityId: request.EntityId,
                details: details), ct);
        }

        return response;
    }
}
