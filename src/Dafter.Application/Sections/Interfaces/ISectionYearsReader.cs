using Dafter.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Sections.Interfaces;

public interface ISectionYearsReader
{
    Task<SectionYearsDto> HandleAsync(string? section, CancellationToken ct);
}
