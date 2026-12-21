// Esqueleto temporal: solo sirve para probar contenedores, Nginx y pipeline.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", (ILogger<Program> log) =>
{
    log.LogInformation("Health check solicitado");
    return Results.Ok(new { status = "Healthy", service = "backend-skeleton", utc = DateTime.UtcNow });
});
app.MapGet("/api/ping", () => Results.Ok(new { message = "pong" }));

app.Run();
