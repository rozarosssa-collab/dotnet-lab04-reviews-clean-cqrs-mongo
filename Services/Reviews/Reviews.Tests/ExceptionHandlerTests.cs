using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Reviews.Domain.Exceptions;
using Reviews.WebApi.ExceptionHandling;

namespace Reviews.Tests;

public class ExceptionHandlerTests
{
    private static async Task<(int Status, ProblemDetails Problem)> Handle(Exception exception)
    {
        ProblemDetails? written = null;
        var service = Substitute.For<IProblemDetailsService>();
        service.TryWriteAsync(Arg.Do<ProblemDetailsContext>(c => written = c.ProblemDetails))
            .Returns(new ValueTask<bool>(true));
        var env = Substitute.For<IHostEnvironment>();
        env.EnvironmentName.Returns(Environments.Production);
        var handler = new GlobalExceptionHandler(service, env, NullLogger<GlobalExceptionHandler>.Instance);
        var http = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(http, exception, default);

        Assert.True(handled);
        return (http.Response.StatusCode, written!);
    }

    [Fact]
    public async Task Not_found_is_404() =>
        Assert.Equal(404, (await Handle(new NotFoundException("Review", "1"))).Status);

    [Fact]
    public async Task Conflict_is_409() =>
        Assert.Equal(409, (await Handle(new ConflictException("версії розійшлися"))).Status);

    [Fact]
    public async Task Domain_exception_is_400() =>
        Assert.Equal(400, (await Handle(new DomainException("Rating must be between 1 and 5"))).Status);

    [Fact]
    public async Task Validation_exception_is_400_with_errors_grouped_by_property()
    {
        var failures = new[]
        {
            new ValidationFailure("Rating", "bad rating"),
            new ValidationFailure("Text", "empty text"),
            new ValidationFailure("Text", "too long")
        };

        var (status, problem) = await Handle(new ValidationException(failures));

        Assert.Equal(400, status);
        var validation = Assert.IsType<ValidationProblemDetails>(problem);
        Assert.Equal(2, validation.Errors["Text"].Length);
        Assert.Single(validation.Errors["Rating"]);
    }

    [Fact]
    public async Task Server_selection_timeout_is_503()
    {
        var timeout = new TimeoutException("A timeout occurred after 3000ms selecting a server using ...");

        Assert.Equal(503, (await Handle(timeout)).Status);
    }

    [Fact]
    public async Task Other_timeouts_are_not_mistaken_for_database_outage() =>
        Assert.Equal(500, (await Handle(new TimeoutException("something else"))).Status);

    [Fact]
    public async Task Unexpected_error_is_500_without_leaking_details_in_production()
    {
        var (status, problem) = await Handle(new InvalidOperationException("secret connection string"));

        Assert.Equal(500, status);
        Assert.DoesNotContain("secret", problem.Detail);
    }
}
