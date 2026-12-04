using Agenda.Application.Abstractions.Behaviors;
using Agenda.Application.Common.Exceptions;
using FluentValidation;
using MediatR;

namespace Agenda.Application.Tests.Infrastructure;

public sealed class ValidationBehaviorTests
{
    private sealed record Ping(string? Name) : IRequest<string>;

    private sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() => RuleFor(p => p.Name).NotEmpty().WithMessage("Name is required.");
    }

    private static RequestHandlerDelegate<string> Next(string value = "pong") => _ => Task.FromResult(value);

    [Fact]
    public async Task Calls_the_handler_when_there_is_no_validator()
    {
        var behavior = new ValidationBehavior<Ping, string>([]);

        var result = await behavior.Handle(new Ping(null), Next(), CancellationToken.None);

        result.Should().Be("pong");
    }

    [Fact]
    public async Task Calls_the_handler_when_the_request_is_valid()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);

        var result = await behavior.Handle(new Ping("ok"), Next(), CancellationToken.None);

        result.Should().Be("pong");
    }

    [Fact]
    public async Task Collects_the_failures_per_property_and_stops_the_pipeline()
    {
        var behavior = new ValidationBehavior<Ping, string>([new PingValidator()]);
        var handlerWasCalled = false;

        var act = () => behavior.Handle(
            new Ping(null),
            _ =>
            {
                handlerWasCalled = true;
                return Task.FromResult("pong");
            },
            CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<InputValidationException>()).Which;

        exception.Errors.Should().ContainKey("Name");
        exception.Errors["Name"].Should().Contain("Name is required.");
        handlerWasCalled.Should().BeFalse();
    }
}
