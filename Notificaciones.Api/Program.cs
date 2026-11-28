using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Data;
using Notificaciones.Api.Security;
using Notificaciones.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("NotificacionesDB");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Configura ConnectionStrings:NotificacionesDB mediante User Secrets o variables de entorno.");

builder.Services.AddDbContext<NotificacionesDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, InternalApiKeyHandler>("InternalKey", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificacionesDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { servicio = "Notificaciones.Api", estado = "disponible" }));
app.Run();
