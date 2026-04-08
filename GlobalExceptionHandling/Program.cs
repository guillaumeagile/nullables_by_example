using GlobalExceptionHandling;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

// Register our IExceptionHandler implementation
builder.Services.AddExceptionHandler<GlobalExceptionApiHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();
app.Run();

// Make Program visible to the test project
public partial class Program { }
