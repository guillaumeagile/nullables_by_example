using Microsoft.AspNetCore.Mvc;

namespace GlobalExceptionHandling.Controllers;

[ApiController]
[Route("[controller]")]
public class ThrowingController : ControllerBase
{
    // GET /throwing/normal  → throws a plain exception
    [HttpGet("normal")]
    public IActionResult ThrowNormal()
        => throw new InvalidOperationException("Something went wrong");

    // GET /throwing/infinity  → throws with "infinity" in the message
    //                           triggers the special branch in the exception handler
    [HttpGet("infinity")]
    public IActionResult ThrowInfinity()
        => throw new ArgumentException("Division by infinity is not allowed");

    // GET /throwing/ok  → happy path, no exception
    [HttpGet("ok")]
    public IActionResult Ok2() => Ok(new { message = "all good" });
}
