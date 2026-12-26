namespace Dafter.Application.Sections.Interfaces;

/// <summary>One answer for the filter row every section shares.</summary>
public interface ISectionsService
{
    Task<SectionYearsDto> YearsAsync(string? section, CancellationToken ct);
}
