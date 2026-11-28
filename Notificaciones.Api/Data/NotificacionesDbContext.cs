using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Models;

namespace Notificaciones.Api.Data;

public sealed class NotificacionesDbContext(DbContextOptions<NotificacionesDbContext> options) : DbContext(options)
{
    public DbSet<EmailDelivery> EmailDeliveries => Set<EmailDelivery>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<EmailDelivery>(entity =>
        {
            entity.ToTable("EnviosCorreo");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ToEmail).HasMaxLength(256).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ErrorCode).HasMaxLength(80);
            entity.HasIndex(x => x.CreatedAtUtc);
        });
    }
}
