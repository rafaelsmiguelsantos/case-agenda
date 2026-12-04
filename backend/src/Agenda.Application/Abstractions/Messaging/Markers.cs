using MediatR;

namespace Agenda.Application.Abstractions.Messaging;

/// <summary>
/// A request that changes state. Separating the two marker interfaces keeps the
/// CQRS split explicit and lets the pipeline treat writes and reads differently.
/// </summary>
public interface ICommand<out TResponse> : IRequest<TResponse>;

/// <summary>A request that only reads state.</summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;

public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>;

public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>;
