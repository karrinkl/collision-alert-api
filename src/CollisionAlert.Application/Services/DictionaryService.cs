using CollisionAlert.Application.Abstractions;
using CollisionAlert.Application.Dtos;
using CollisionAlert.Application.Mapping;

namespace CollisionAlert.Application.Services;

/// <summary>ФТ-16: справочники интерфейса (районы, причины отклонения,
/// экстренные службы).</summary>
public sealed class DictionaryService
{
    private readonly IDictionaryRepository _dictionaries;

    public DictionaryService(IDictionaryRepository dictionaries) =>
        _dictionaries = dictionaries;

    public async Task<DictionariesDto> GetAsync(CancellationToken ct)
    {
        var districts = await _dictionaries.GetDistrictsAsync(ct);
        var reasons = await _dictionaries.GetRejectReasonsAsync(ct);
        var services = await _dictionaries.GetServicesAsync(ct);
        return new DictionariesDto(
            districts.OrderBy(d => d.Id)
                .Select(d => new DistrictDto(d.Id, d.Name)).ToList(),
            reasons.OrderBy(r => r.Hotkey).Select(r => new RejectReasonDto(
                r.Id, r.Name, r.Hotkey)).ToList(),
            services.OrderBy(s => s.Name).Select(s =>
                new EmergencyServiceDto(s.Id, s.Name, s.Phone)).ToList());
    }
}
