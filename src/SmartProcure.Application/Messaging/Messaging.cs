using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace SmartProcure.Application.Messaging;

// In-house dispatching (Phase 1 decision 12): small, no licensing question, easy to decorate.

public interface ICommand<TResult>;

public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken ct);
}

public interface IDispatcher
{
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default);
    Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}

/// <summary>Resolves the handler, runs FluentValidation validators first, then the handler.</summary>
public sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    public async Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        await ValidateAsync(command, ct);
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        dynamic handler = services.GetRequiredService(handlerType);
        return await handler.HandleAsync((dynamic)command, ct);
    }

    public async Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        await ValidateAsync(query, ct);
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        dynamic handler = services.GetRequiredService(handlerType);
        return await handler.HandleAsync((dynamic)query, ct);
    }

    private async Task ValidateAsync(object message, CancellationToken ct)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(message.GetType());
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (IValidator validator in services.GetServices(validatorType).OfType<IValidator>())
        {
            var context = new ValidationContext<object>(message);
            var result = await validator.ValidateAsync(context, ct);
            failures.AddRange(result.Errors);
        }
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }
}
