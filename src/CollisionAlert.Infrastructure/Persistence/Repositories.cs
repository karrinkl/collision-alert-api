using CollisionAlert.Application;
using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Domain;
using CollisionAlert.Application.Mapping;
using Microsoft.EntityFrameworkCore;

namespace CollisionAlert.Infrastructure.Persistence;

/// <summary>Репозитории поверх EF Core. Требуют базу данных PostgreSQL,
/// поэтому тестами не проверяются.</summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db) => _db = db;

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);
}

public sealed class AlarmRepository : IAlarmRepository
{
    private readonly AppDbContext _db;

    public AlarmRepository(AppDbContext db) => _db = db;

    public Task<Alarm?> GetByIdAsync(long id, CancellationToken ct) =>
        _db.Alarms
            .Include(a => a.Camera)
            .ThenInclude(c => c!.Location)
            .ThenInclude(l => l!.District)
            .Include(a => a.Model)
            .Include(a => a.Reason)
            .Include(a => a.Participants)
            .Include(a => a.Segment)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Alarm>> GetFeedAsync(
        IReadOnlyCollection<AlarmStatus> statuses, int limit,
        CancellationToken ct) =>
        await _db.Alarms
            .Where(a => statuses.Contains(a.Status))
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(limit)
            .ToListAsync(ct);

    public async Task AddAsync(Alarm alarm, CancellationToken ct) =>
        await _db.Alarms.AddAsync(alarm, ct);
}

public sealed class CameraRepository : ICameraRepository
{
    private readonly AppDbContext _db;

    public CameraRepository(AppDbContext db) => _db = db;

    public Task<Camera?> GetByIdAsync(int id, CancellationToken ct) =>
        _db.Cameras
            .Include(c => c.Location)
            .ThenInclude(l => l!.District)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Camera>> GetListAsync(short? districtId,
        CameraStatus? status, CancellationToken ct) =>
        await _db.Cameras
            .Include(c => c.Location)
            .ThenInclude(l => l!.District)
            .Where(c => (districtId == null ||
                c.Location!.DistrictId == districtId) &&
                (status == null || c.Status == status))
            .OrderBy(c => c.Code)
            .ToListAsync(ct);

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct) =>
        _db.Cameras.AnyAsync(c => c.Code == code, ct);

    public Task<bool> LocationExistsAsync(int locationId,
        CancellationToken ct) =>
        _db.Locations.AnyAsync(l => l.Id == locationId, ct);

    public async Task AddAsync(Camera camera, CancellationToken ct) =>
        await _db.Cameras.AddAsync(camera, ct);
}

public sealed class IncidentRepository : IIncidentRepository
{
    private readonly AppDbContext _db;

    public IncidentRepository(AppDbContext db) => _db = db;

    public Task<Incident?> GetByIdAsync(long id, CancellationToken ct) =>
        _db.Incidents
            .Include(i => i.Notifications)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<(IReadOnlyList<Incident> Items, int Total)> GetPageAsync(
        IncidentFilter filter, CancellationToken ct)
    {
        var query = _db.Incidents.AsQueryable();
        if (filter.From is { } from)
            query = query.Where(i => i.OpenedAt >= from);
        if (filter.To is { } to)
            query = query.Where(i => i.OpenedAt <= to);
        if (filter.Status is not null &&
            EnumNames.TryParse<IncidentStatus>(filter.Status, out var status))
            query = query.Where(i => i.Status == status);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(i => i.OpenedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task AddAsync(Incident incident, CancellationToken ct) =>
        await _db.Incidents.AddAsync(incident, ct);
}

public sealed class OperatorRepository : IOperatorRepository
{
    private readonly AppDbContext _db;

    public OperatorRepository(AppDbContext db) => _db = db;

    public Task<Operator?> GetByLoginAsync(string login,
        CancellationToken ct) =>
        _db.Operators
            .Include(o => o.Role)
            .FirstOrDefaultAsync(o => o.Login == login, ct);
}

public sealed class DictionaryRepository : IDictionaryRepository
{
    private readonly AppDbContext _db;

    public DictionaryRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<District>> GetDistrictsAsync(
        CancellationToken ct) =>
        await _db.Districts.OrderBy(d => d.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<RejectReason>> GetRejectReasonsAsync(
        CancellationToken ct) =>
        await _db.RejectReasons.OrderBy(r => r.Hotkey).ToListAsync(ct);

    public async Task<IReadOnlyList<EmergencyService>> GetServicesAsync(
        CancellationToken ct) =>
        await _db.EmergencyServices.OrderBy(s => s.Name).ToListAsync(ct);

    public Task<bool> ModelExistsAsync(short modelId, CancellationToken ct) =>
        _db.DetectorModels.AnyAsync(m => m.Id == modelId, ct);
}
