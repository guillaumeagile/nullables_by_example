using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GlobalExceptionHandling.Tests;

// WebApplicationFactory<Program> spins up the real ASP.NET Core pipeline in memory.
public class GlobalExceptionHandlerTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // ── What the compiler tells you about TryHandleAsync parameters ───────────
    //
    // Open GlobalExceptionApiHandler.cs and look at the method signature:
    //
    //   public async ValueTask<bool> TryHandleAsync(
    //       HttpContext httpContext,    ← HttpContext   (non-nullable)
    //       Exception   exception,     ← Exception     (non-nullable)
    //       CancellationToken ...)
    //
    // Both parameters are NON-NULLABLE by contract (IExceptionHandler interface).
    // The framework guarantees it calls this method only when both exist.
    //
    // Try adding these "defensive" checks inside TryHandleAsync and observe:
    //
    //   if (httpContext is null) ...
    //     → compiler hint: "Expression is always false"  ← defensive check = noise
    //
    //   if (exception is null) ...
    //     → compiler hint: "Expression is always false"  ← defensive check = noise
    //
    // Contrast with IProblemDetailsService, which IS nullable (GetService<T>() → T?).
    // There the compiler REQUIRES the null-check — remove 'is { }' and you get CS8602.
    //
    // The tests below prove the runtime behaviour matches the compiler's promise.

    // ── Happy path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task HappyPath_Returns200()
    {
        var response = await factory.CreateClient().GetAsync("/throwing/ok");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ── httpContext is always provided by the framework ───────────────────────
    // The handler receives a real, fully-initialised HttpContext — never null.
    // The status code set inside TryHandleAsync proves we got there.

    [Fact]
    public async Task TryHandleAsync_HttpContext_IsNeverNull_FrameworkGuarantee()
    {
        var response = await factory.CreateClient().GetAsync("/throwing/normal");

        // If httpContext were null, writing Response.StatusCode would throw before
        // we got a response at all. Getting 500 here proves it was non-null.
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    // ── exception is always the real thrown exception ─────────────────────────
    // The handler receives the actual exception — never null.
    // We can read exception.Message safely without any null-check.

    [Fact]
    public async Task TryHandleAsync_Exception_IsNeverNull_MessageIsReadable()
    {
        var response = await factory.CreateClient().GetAsync("/throwing/normal");
        var body = await response.Content.ReadAsStringAsync();

        // exception.Message was read directly (no null-check) inside the handler
        // and written to ProblemDetails.Detail. If exception were null that line
        // would throw — but we receive a proper JSON body instead.
        body.Should().Contain("Something went wrong");
    }

    // ── The "infinity" branch — exception.Message used without a null-check ──

    [Fact]
    public async Task TryHandleAsync_Exception_MessageContainsInfinity_SpecialTitle()
    {
        var response = await factory.CreateClient().GetAsync("/throwing/infinity");
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        body.Should().Contain("Argument exception");
    }

    // ── IProblemDetailsService IS nullable — the guard IS required ────────────
    //
    // GetService<T>() returns T? because the service might not be registered.
    // Without 'is { } problemDetailsService' the compiler emits CS8602.
    // This test proves the handler degrades gracefully when the service is absent.

    // ── What happens when IProblemDetailsService is absent ───────────────────
    //
    // We cannot simply remove IProblemDetailsService from DI in integration tests
    // because UseExceptionHandler() (no-arg form) validates at startup that at
    // least one IExceptionHandler is registered — and AddProblemDetails() wires
    // several of them internally. Stripping it breaks the pipeline before any
    // request is processed.
    //
    // Instead we test the guard directly as a unit test: call TryHandleAsync
    // with a hand-crafted HttpContext whose RequestServices has NO IProblemDetailsService.
    // This is exactly the scenario the 'is { }' guard protects against.

    [Fact]
    public async Task WhenProblemDetailsServiceMissing_GuardShortCircuits_ReturnsFalse()
    {
        // Build a minimal DI container without IProblemDetailsService
        var services = new ServiceCollection();
        services.AddLogging();
        var provider = services.BuildServiceProvider();

        var handler = new GlobalExceptionApiHandler(
            provider.GetRequiredService<ILogger<GlobalExceptionApiHandler>>());

        var httpContext = new DefaultHttpContext
        {
            RequestServices = provider  // no IProblemDetailsService here
        };
        httpContext.Response.Body = new MemoryStream();

        var exception = new InvalidOperationException("Something went wrong");

        // 'is { }' guard: GetService<IProblemDetailsService>() returns null →
        // the if-block is skipped → method returns false gracefully.
        var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        handled.Should().BeFalse();
    }
}
