using IncidentFlow.Application.Seguridad;
using IncidentFlow.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace IncidentFlow.Api.Autorizacion;

public static class ConfiguracionJwt
{
    public static IServiceCollection AgregarAutenticacionJwt(this IServiceCollection servicios)
    {
        servicios.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        servicios.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesJwt>>((opciones, jwt) =>
            {
                opciones.MapInboundClaims = false;
                opciones.IncludeErrorDetails = false;
                opciones.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = jwt.Value.Llave(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = Reclamos.Usuario,
                };
                opciones.Events = new JwtBearerEvents { OnMessageReceived = LeerCookie, OnTokenValidated = ValidarSesionAsync };
            });

        // Todo exige autenticación salvo lo marcado con [AllowAnonymous].
        servicios.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return servicios;
    }

    /// <summary>El token solo se acepta en su cookie; la cabecera Authorization se ignora.</summary>
    private static Task LeerCookie(MessageReceivedContext contexto)
    {
        if (contexto.Request.Cookies[CookiesSesion.Acceso] is { Length: > 0 } token)
            contexto.Token = token;
        else
            contexto.NoResult();
        return Task.CompletedTask;
    }

    /// <summary>Un token vigente deja de servir si su sesión se cerró o el usuario perdió el acceso.</summary>
    private static async Task ValidarSesionAsync(TokenValidatedContext contexto)
    {
        var servicios = contexto.HttpContext.RequestServices;
        var ct = contexto.HttpContext.RequestAborted;
        if (!Guid.TryParse(contexto.Principal?.FindFirst(Reclamos.Usuario)?.Value, out var usuarioId)
            || !Guid.TryParse(contexto.Principal?.FindFirst(Reclamos.Sesion)?.Value, out var sesionId)
            || !await servicios.GetRequiredService<IValidadorSesiones>().EstaActivaAsync(sesionId, usuarioId, ct)
            || await servicios.GetRequiredService<IServicioPermisos>().ObtenerAsync(usuarioId, ct) is null)
        {
            contexto.Fail("La sesión no está activa.");
        }
    }
}
