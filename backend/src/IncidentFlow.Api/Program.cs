using System.Net;
using System.Text.Json;
using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Api.Http;
using IncidentFlow.Application;
using IncidentFlow.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 1024 * 1024;
});

builder.Services.AgregarAplicacion();
builder.Services.AgregarInfraestructura(builder.Configuration);
builder.Services.AgregarAutenticacionJwt();

builder.Services
    .AddControllers(mvc =>
    {
        mvc.Filters.Add<FiltroClaveTemporal>();
        // Los datos obligatorios los valida el dominio, con mensajes en español.
        mvc.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .ConfigureApiBehaviorOptions(api => api.InvalidModelStateResponseFactory = RespuestasError.DatosIlegibles)
    .AddJsonOptions(json => json.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

builder.Services.AddProblemDetails(opciones => opciones.CustomizeProblemDetails = RespuestasError.Completar);
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddHealthChecks().AddCheck<SaludBases>("bases", timeout: TimeSpan.FromSeconds(4));

// Solo Nginx, desde la red interna, puede indicar la IP del cliente. Con un único salto se toma el
// valor que añadió Nginx y se ignora lo que el cliente haya escrito en la cabecera.
builder.Services.Configure<ForwardedHeadersOptions>(opciones =>
{
    opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    opciones.ForwardLimit = 1;
    foreach (var red in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "fc00::/7" })
        opciones.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(red));
});

builder.Services.AddOpenApi(opciones => opciones.AddDocumentTransformer((documento, _, _) =>
{
    documento.Info.Title = "IncidentFlow API";
    documento.Components ??= new OpenApiComponents();
    documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    documento.Components.SecuritySchemes["Cookie"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Cookie,
        Name = CookiesSesion.Acceso,
        Description = "Cookie que entrega /api/auth/login. El navegador la envía sola.",
    };
    return Task.CompletedTask;
}));

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<RegistroPeticiones>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<ProteccionOrigen>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = SaludBases.EscribirAsync }).AllowAnonymous();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/api/openapi/{documentName}.json").AllowAnonymous();
    app.MapScalarApiReference("/api/docs", o => o.WithOpenApiRoutePattern("/api/openapi/{documentName}.json")).AllowAnonymous();
}

try
{
    await app.Services.InicializarBasesAsync();
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "La API no puede arrancar: {Motivo}", ex.Message);
    await app.DisposeAsync();
    return 1;
}

await app.RunAsync();
return 0;
