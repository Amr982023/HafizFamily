using Dafter.Application.Common;

namespace Dafter.Application.Sections;

/// <summary>The years a section really holds, newest first.</summary>
public sealed record SectionYearsDto(IReadOnlyList<int> Years);
