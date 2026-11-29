using System.Reflection;
using Ardalis.Result;
using FluentValidation;
using MediatR;

namespace EduPlatform.Application.Common.Behaviors;

/// <summary>
/// Runs every registered <see cref="IValidator{T}"/> for the request (Ch.06 §6.5).
/// Handlers that return Ardalis <c>Result</c>/<c>Result&lt;T&gt;</c> get <c>Result.Invalid(...)</c> back,
/// so controllers show the messages in the form like any other validation error.
/// Other response types still throw <see cref="ValidationException"/> (→ 400 via GlobalExceptionFilter).
/// </summary>
public class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => _validators = validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!_validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, ct)));
        var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();

        if (failures.Count == 0) return await next();

        var errors = failures
            .Select(f => new ValidationError(f.PropertyName, f.ErrorMessage, f.ErrorCode, ValidationSeverity.Error))
            .ToList();

        if (typeof(TResponse) == typeof(Result))
            return (TResponse)(object)Result.Invalid(errors);

        if (typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
            return (TResponse)InvalidFactory.MakeGenericMethod(typeof(TResponse).GetGenericArguments()[0])
                                            .Invoke(null, new object[] { errors })!;

        throw new ValidationException(failures);
    }

    private static readonly MethodInfo InvalidFactory =
        typeof(ValidationBehavior<TRequest, TResponse>).GetMethod(nameof(MakeInvalid), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static Result<T> MakeInvalid<T>(List<ValidationError> errors) => Result<T>.Invalid(errors);
}

/// <summary>Registers every concrete <see cref="AbstractValidator{T}"/> in an assembly as a scoped <see cref="IValidator{T}"/>.</summary>
public static class ValidatorRegistration
{
    public static IEnumerable<(Type Service, Type Implementation)> Scan(Assembly assembly) =>
        from type in assembly.GetTypes()
        where type is { IsAbstract: false, IsGenericTypeDefinition: false }
        from iface in type.GetInterfaces()
        where iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IValidator<>)
        select (iface, type);
}
