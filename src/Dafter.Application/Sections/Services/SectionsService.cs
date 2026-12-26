using Dafter.Application.Sections.Interfaces;
using Dafter.Domain.Common;

namespace Dafter.Application.Sections;

/// <summary>
/// One answer for the filter row every section shares: which years are worth offering.
/// The years come from what is actually stored, so a year with nothing in it is never
/// shown, and a memory written for an old year shows up as soon as it is saved.
/// </summary>
public sealed class SectionsService(IUnitOfWork unitOfWork) : ISectionsService
{
    public async Task<SectionYearsDto> YearsAsync(string? section, CancellationToken ct)
    {
        var list = await unitOfWork.SectionYears.YearsAsync(section?.Trim().ToLowerInvariant() ?? "", 60, ct);
        return new SectionYearsDto(list);
    }
}
