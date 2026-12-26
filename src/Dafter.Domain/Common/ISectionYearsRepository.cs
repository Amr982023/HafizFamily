namespace Dafter.Domain.Common;

/// <summary>Which years each section actually holds, for the filter row they all share.</summary>
public interface ISectionYearsRepository
{
    Task<IReadOnlyList<int>> YearsAsync(string section, int take, CancellationToken ct);
}
