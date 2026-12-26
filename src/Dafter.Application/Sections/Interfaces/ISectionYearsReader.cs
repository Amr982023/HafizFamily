using Dafter.Application.Common;

namespace Dafter.Application.Sections.Interfaces;

public interface ISectionYearsReader
{
    Task<SectionYearsDto> HandleAsync(string? section, CancellationToken ct);
}
