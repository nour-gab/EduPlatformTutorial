using Ardalis.Result;
using EduPlatform.Application.Common.Exceptions;
using EduPlatform.Application.Common.Interfaces;
using MediatR;

namespace EduPlatform.Application.Common.Behaviors;

public class TransactionBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IUnitOfWork _uow;

    public TransactionBehavior(IUnitOfWork uow) => _uow = uow;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (typeof(TRequest).Name.EndsWith("Query")) return await next();

        await _uow.BeginTransactionAsync(ct);
        try
        {
            var response = await next();
            await _uow.SaveChangesAsync(ct);
            await _uow.CommitAsync(ct);
            return response;
        }
        catch (ConcurrencyConflictException) when (typeof(TResponse) == typeof(Result))
        {
            // Two users saved the same row: a user error, not a bug (Ch.19 §19.3).
            await _uow.RollbackAsync(ct);
            return (TResponse)(object)Result.Conflict();
        }
        catch
        {
            await _uow.RollbackAsync(ct);
            throw;
        }
    }
}
