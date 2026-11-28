using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Auth.Api.Data;
using Auth.Api.Models;
using Auth.Api.Security;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("AuthDB");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Configura ConnectionStrings:AuthDB mediante User Secrets o variables de entorno.");

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key debe ser un secreto aleatorio de al menos 32 bytes.");

builder.Services.AddDbContext<AuthDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AuthDbContext>()
.AddDefaultTokenProviders();

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromMinutes(30));

var issuer = builder.Configuration["Jwt:Issuer"]!;
var audience = builder.Configuration["Jwt:Audience"]!;
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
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
            var idText = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!Guid.TryParse(idText, out var id))
            {
                context.Fail("El JWT no contiene un sujeto válido.");
                return;
            }

            var manager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
            var user = await manager.FindByIdAsync(id.ToString());
            if (user is null || !user.IsActive || !user.ProvisioningCompleted)
            {
                context.Fail("La cuenta no está habilitada.");
                return;
            }

            var tokenRoles = context.Principal!.FindAll("role").Select(x => x.Value).OrderBy(x => x).ToArray();
            var currentRoles = (await manager.GetRolesAsync(user)).OrderBy(x => x).ToArray();
            if (!tokenRoles.SequenceEqual(currentRoles, StringComparer.Ordinal))
                context.Fail("Los roles del JWT están desactualizados; inicia sesión nuevamente.");
        }
    };
})
.AddScheme<AuthenticationSchemeOptions, InternalApiKeyHandler>("InternalKey", _ => { });

var googleClientId = builder.Configuration["Google:ClientId"];
var googleClientSecret = builder.Configuration["Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication().AddOpenIdConnect("Google", options =>
    {
        options.Authority = "https://accounts.google.com";
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.ResponseType = "code";
        options.CallbackPath = "/signin-google";
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("email");
        options.Scope.Add("profile");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ["https://accounts.google.com", "accounts.google.com"],
            ValidateAudience = true,
            ValidAudience = googleClientId,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            ValidateLifetime = true
        };
        options.Events = new Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectEvents
        {
            OnTokenValidated = context =>
            {
                var verified = context.Principal?.FindFirst("email_verified")?.Value;
                if (!string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase))
                    context.Fail("Google no confirmó el correo de la identidad externa.");
                return Task.CompletedTask;
            },
            OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(new { mensaje = "No se pudo validar la respuesta de Google/OpenID Connect." });
            }
        };
    });
}

var usersBase = builder.Configuration["Services:Usuarios:BaseUrl"]!;
var notificationsBase = builder.Configuration["Services:Notificaciones:BaseUrl"]!;
var usersTimeout = builder.Configuration.GetValue<int>("Services:Usuarios:TimeoutSeconds", 5);
var notificationsTimeout = builder.Configuration.GetValue<int>("Services:Notificaciones:TimeoutSeconds", 5);
builder.Services.AddHttpClient<IUsuariosApiClient, UsuariosApiClient>(client =>
{
    client.BaseAddress = new Uri(usersBase);
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(usersTimeout, 1, 30));
});
builder.Services.AddHttpClient<INotificacionesApiClient, NotificacionesApiClient>(client =>
{
    client.BaseAddress = new Uri(notificationsBase);
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(notificationsTimeout, 1, 30));
});
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await db.Database.MigrateAsync();

    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    foreach (var roleName in new[] { "Cliente", "Administrador" })
    {
        if (!await roles.RoleExistsAsync(roleName))
            await roles.CreateAsync(new IdentityRole<Guid>(roleName));
    }

    var adminEmail = app.Configuration["BootstrapAdmin:Email"];
    var adminPassword = app.Configuration["BootstrapAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var admin = await users.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new AppUser
            {
                UserName = adminEmail.Trim().ToLowerInvariant(),
                Email = adminEmail.Trim().ToLowerInvariant(),
                FullName = "Administrador inicial",
                EmailConfirmed = true,
                IsActive = false,
                ProvisioningCompleted = false
            };
            var created = await users.CreateAsync(admin, adminPassword);
            if (!created.Succeeded)
                throw new InvalidOperationException("No se pudo crear el administrador inicial: " + string.Join("; ", created.Errors.Select(x => x.Code)));
            var roleResult = await users.AddToRoleAsync(admin, "Administrador");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException("No se pudo asignar el rol Administrador inicial.");
        }
        else if (!await users.IsInRoleAsync(admin, "Administrador"))
        {
            app.Logger.LogWarning("La cuenta configurada como BootstrapAdmin existe, pero ya no tiene el rol Administrador. No se restaura el privilegio automáticamente.");
        }

        if (!admin.ProvisioningCompleted)
        {
            try
            {
                var profileClient = scope.ServiceProvider.GetRequiredService<IUsuariosApiClient>();
                await profileClient.CreateProfileAsync(admin.Id, admin.FullName, CancellationToken.None);
                admin.ProvisioningCompleted = true;
                admin.IsActive = true;
                await users.UpdateAsync(admin);
            }
            catch (RemoteApiException ex)
            {
                app.Logger.LogError("El administrador inicial quedó deshabilitado porque no se pudo crear su perfil. Servicio {Service}; tipo {Kind}.", ex.Service, ex.Kind);
            }
        }
    }
    else
    {
        app.Logger.LogWarning("BootstrapAdmin no está configurado. Define correo y contraseña de administrador en User Secrets antes de usar la administración.");
    }
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { servicio = "Auth.Api", estado = "disponible" }));

app.Run();
