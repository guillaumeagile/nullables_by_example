using Microsoft.AspNetCore.Diagnostics;

namespace GlobalExceptionHandling;

// IExceptionHandler is the clean, modern way to handle exceptions globally in ASP.NET Core 8+.
// It replaces the inline UseExceptionHandler(app => app.Run(...)) lambda approach.
//
// The interface contract (from Microsoft.AspNetCore.Diagnostics):
//
//   ValueTask<bool> TryHandleAsync(
//       HttpContext httpContext,       ← non-nullable  (HttpContext, not HttpContext?)
//       Exception   exception,        ← non-nullable  (Exception,   not Exception?)
//       CancellationToken cancellationToken)
//
// The framework GUARANTEES both are non-null before calling this method.
// Nullable analysis confirms this: if you write httpContext?, exception? the compiler
// warns "parameter declared non-nullable — check is always true / always non-null".
//
// Lesson: defensive null-checks on httpContext and exception are NOISE here.
//         The compiler, not just documentation, tells you they are unnecessary.

public class GlobalExceptionApiHandler(ILogger<GlobalExceptionApiHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // ── httpContext is HttpContext (non-nullable) ──────────────────────────
        // Adding a null check here:
         if (httpContext is null)
             return false;
        // would make the IDE say: "Expression is always false" (CS8073 / hint)
        // because the parameter type is HttpContext, not HttpContext?.
        // The framework never passes null here — the compiler backs that up.

        // ── exception is Exception (non-nullable) ─────────────────────────────
        // Same story: no need to check exception != null.
        // The IDE would flag it as always-true.

        logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // ── IProblemDetailsService is still nullable ───────────────────────────
        // GetService<T>() returns T? — the service might not be registered.
        // THIS check IS needed: the compiler type is IProblemDetailsService?, not
        // IProblemDetailsService. Remove the guard and you get CS8602.
        if (httpContext.RequestServices.GetService<IProblemDetailsService>() is
            { } problemDetailsService)
         // Not null (the { } pattern matches any non-null object)
         // Binds the non-null value to problemDetailsService which is typed as IProblemDetailsService (non-nullable)
        {
            var title  = "Unexpected error";
            var detail = exception.Message;
            var type   = "https://errors.example.com/unexpected";

            if (exception.Message.Contains("infinity"))
            {
                title = "Argument exception";
                type  = "https://errors.example.com/argumentException";
            }

            await problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails =
                {
                    Title  = title,
                    Detail = detail,
                    Type   = type
                }
            });

            return true; // handled
        }

        return false; // let the next handler try
    }
}
