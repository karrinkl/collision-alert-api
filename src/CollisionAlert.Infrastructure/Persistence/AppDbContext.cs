using CollisionAlert.Domain;
using Microsoft.EntityFrameworkCore;

namespace CollisionAlert.Infrastructure.Persistence;

/// <summary>Контекст EF Core. Требует базу данных PostgreSQL, поэтому
/// тестами не проверяется.</summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Operator> Operators => Set<Operator>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Camera> Cameras => Set<Camera>();
    public DbSet<RejectReason> RejectReasons => Set<RejectReason>();
    public DbSet<EmergencyService> EmergencyServices =>
        Set<EmergencyService>();
    public DbSet<DetectorModel> DetectorModels => Set<DetectorModel>();
    public DbSet<Alarm> Alarms => Set<Alarm>();
    public DbSet<AlarmParticipant> AlarmParticipants =>
        Set<AlarmParticipant>();
    public DbSet<VideoSegment> VideoSegments => Set<VideoSegment>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentNotification> IncidentNotifications =>
        Set<IncidentNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Alarm>(entity =>
        {
            entity.HasOne(a => a.Camera)
                .WithMany()
                .HasForeignKey(a => a.CameraId);
            entity.HasOne(a => a.Model)
                .WithMany()
                .HasForeignKey(a => a.ModelId);
            entity.HasOne(a => a.Reason)
                .WithMany()
                .HasForeignKey(a => a.ReasonId);
            entity.HasOne(a => a.Segment)
                .WithOne()
                .HasForeignKey<VideoSegment>(s => s.AlarmId);
            entity.HasMany(a => a.Participants)
                .WithOne()
                .HasForeignKey(p => p.AlarmId);
        });
        modelBuilder.Entity<Incident>(entity =>
        {
            entity.HasMany(i => i.Notifications)
                .WithOne()
                .HasForeignKey(n => n.IncidentId);
        });
        modelBuilder.Entity<Camera>(entity =>
        {
            entity.HasOne(c => c.Location)
                .WithMany()
                .HasForeignKey(c => c.LocationId);
        });
        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasOne(l => l.District)
                .WithMany()
                .HasForeignKey(l => l.DistrictId);
        });
    }
}
