namespace Dafter.Application.Common;

/// <summary>
/// The date and member filter that sits above the feed and the kitchen. Every part is
/// optional; an empty filter means "the default view", and each part that is set is
/// applied to the query itself, never to a list already loaded.
/// </summary>
public sealed record SectionFilter(int? Year, int? Month, int? Day, Guid? MemberId)
{
    public static readonly SectionFilter None = new(null, null, null, null);

    public bool IsEmpty => Year is null && Month is null && Day is null && MemberId is null;
}
