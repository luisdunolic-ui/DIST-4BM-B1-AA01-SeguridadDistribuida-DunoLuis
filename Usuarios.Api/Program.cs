using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Security;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("UsuariosDB");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Configura ConnectionStrings:UsuariosDB mediante User Secrets o variables de entorno.");
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key debe tener al menos 32 bytes y coincidir con Auth.Api.");

builder.Services.AddDbContext<UsuariosDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddHttpClient("AuthInternal", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Auth:BaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(builder.Configuration.GetValue<int>("Services:Auth:TimeoutSeconds", 5), 1, 30));
});

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    context.Fail("JWT sin sujeto.");
                    return;
                }

                var roles = context.Principal!.FindAll("role").Select(x => x.Value).ToArray();
                var factory = context.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>();
                var client = factory.CreateClient("AuthInternal");
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/internal/validate-access")
                {
                    Content = JsonContent.Create(new ValidateAccessRequest(userId, roles))
                };
                request.Headers.Add("X-Internal-Api-Key", builder.Configuration["Internal:ApiKey"]);
                try
                {
                    using var response = await client.SendAsync(request, context.HttpContext.RequestAborted);
                    if (!response.IsSuccessStatusCode)
                    {
                        context.Fail("Auth.Api no pudo validar el estado y los roles del usuario.");
                        return;
                    }
                    var result = await response.Content.ReadFromJsonAsync<ValidateAccessResponse>(cancellationToken: context.HttpContext.RequestAborted);
                    if (result?.IsValid != true)
                        context.Fail("La cuenta está deshabilitada o los roles del JWT están desactualizados.");
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                        .CreateLogger("AuthTokenValidation")
                        .LogWarning("Auth.Api no respondió durante la validación de JWT. Tipo {ErrorType}.", ex.GetType().Name);
                    context.Fail("No fue posible validar el estado actual de la cuenta.");
                }
            }
        };
    })
    .AddScheme<AuthenticationSchemeOptions, InternalApiKeyHandler>("InternalKey", _ => { });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<UsuariosDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { servicio = "Usuarios.Api", estado = "disponible" }));
app.Run();
