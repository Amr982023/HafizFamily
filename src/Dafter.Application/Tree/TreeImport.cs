using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

/// <summary>One line of a dictated family: a name, who it hangs under, and the rest when it is known.
/// <c>key</c> is only a handle inside the file, so children can point at their parent.</summary>
public sealed record TreeImportPerson(
    string? Key = null,
    Guid? Id = null,
    string FullName = "",
    string? ParentKey = null,
    Guid? ParentId = null,
    string? Relation = null,
    string? SpouseName = null,
    string? Gender = null,
    int? BirthYear = null,
    int? DeathYear = null,
    string? City = null,
    string? Note = null,
    Guid? PhotoImageId = null,
    Guid? MemberId = null);

public sealed record TreeImportRequest(IReadOnlyList<TreeImportPerson>? People = null, bool DryRun = false);

public sealed record TreeImportProblem(string Path, string Code, string Message);

public sealed record TreeImportRow(string? Key, Guid Id, string FullName, string Action);

public sealed record TreeImportResult(bool DryRun, int Created, int Updated, int Unchanged, IReadOnlyList<TreeImportRow> People);

/// <summary>Either a finished import or the list of lines that stop it. Nothing is written while any line is wrong.</summary>
public sealed record TreeImportOutcome(TreeImportResult? Result, IReadOnlyList<TreeImportProblem> Problems)
{
    public static TreeImportOutcome Ok(TreeImportResult result) => new(result, []);
    public static TreeImportOutcome Invalid(List<TreeImportProblem> problems) => new(null, problems);
}

/// <summary>
/// Loads a whole family at once. Every person is matched to an existing one by <c>id</c>, or by the
/// same name under the same parent, so running the same file twice corrects instead of duplicating.
/// </summary>
public sealed class TreeImportHandler(IAppDbContext db)
{
    public const int MaxPeople = 500;
    private const int MaxDepth = 64;

    public async Task<TreeImportOutcome> HandleAsync(TreeImportRequest request, CancellationToken ct)
    {
        var lines = request.People ?? [];
        var problems = new List<TreeImportProblem>();

        if (lines.Count == 0)
            return TreeImportOutcome.Invalid([new("people", "empty", "الملف مفيهوش ولا اسم.")]);
        if (lines.Count > MaxPeople)
            return TreeImportOutcome.Invalid([new("people", "too_many", $"أكتر من {MaxPeople} اسم في مرة واحدة. قسّمهم على ملفين.")]);

        var people = await db.People.ToListAsync(ct);
        var byId = people.ToDictionary(p => p.Id);

        // Keys are how a child names its parent inside one file; they have to be unique and present.
        var keys = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < lines.Count; i++)
        {
            var key = Trimmed(lines[i].Key);
            if (key is null) continue;
            if (key.Length > 64)
            {
                problems.Add(new($"people[{i}].key", "key_too_long", "المفتاح أطول من ٦٤ حرف."));
                continue;
            }
            if (!keys.TryAdd(key, i))
                problems.Add(new($"people[{i}].key", "duplicate_key", $"المفتاح «{key}» متكرر في نفس الملف."));
        }

        var memberIds = lines.Where(l => l.MemberId is not null).Select(l => l.MemberId!.Value).Distinct().ToList();
        var knownMembers = memberIds.Count == 0
            ? new List<Guid>()
            : await db.Members.Where(m => memberIds.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var path = $"people[{i}]";

            if (string.IsNullOrWhiteSpace(line.FullName))
                problems.Add(new($"{path}.fullName", "name_required", "كل سطر لازم يكون فيه اسم."));
            else if (line.FullName.Trim().Length > 200)
                problems.Add(new($"{path}.fullName", "name_too_long", "الاسم أطول من ٢٠٠ حرف."));

            if (line.Relation is { Length: > 80 })
                problems.Add(new($"{path}.relation", "relation_too_long", "صلة القرابة أطول من ٨٠ حرف."));
            if (Trimmed(line.Gender) is not null && ParseGender(line.Gender) is null)
                problems.Add(new($"{path}.gender", "gender_invalid", "الجنس لازم يكون male أو female، أو ذكر/أنثى."));
            if (line.SpouseName is { Length: > 200 })
                problems.Add(new($"{path}.spouseName", "spouse_too_long", "اسم الزوج/الزوجة أطول من ٢٠٠ حرف."));
            if (line.City is { Length: > 120 })
                problems.Add(new($"{path}.city", "city_too_long", "المدينة أطول من ١٢٠ حرف."));
            if (line.Note is { Length: > 1000 })
                problems.Add(new($"{path}.note", "note_too_long", "الملاحظة أطول من ١٠٠٠ حرف."));

            if (line.BirthYear is < 1000 or > 2100)
                problems.Add(new($"{path}.birthYear", "year_out_of_range", "سنة الميلاد مش منطقية."));
            if (line.DeathYear is < 1000 or > 2100)
                problems.Add(new($"{path}.deathYear", "year_out_of_range", "سنة الوفاة مش منطقية."));
            if (line.BirthYear is not null && line.DeathYear is not null && line.DeathYear < line.BirthYear)
                problems.Add(new($"{path}.deathYear", "death_before_birth", "سنة الوفاة قبل سنة الميلاد."));

            var parentKey = Trimmed(line.ParentKey);
            if (parentKey is not null && line.ParentId is not null)
                problems.Add(new($"{path}.parentKey", "two_parents", "حدد الأب إما parentKey أو parentId، مش الاتنين."));
            else if (parentKey is not null && !keys.ContainsKey(parentKey))
                problems.Add(new($"{path}.parentKey", "parent_key_missing", $"مفيش سطر بالمفتاح «{parentKey}» في نفس الملف."));
            else if (line.ParentId is not null && !byId.ContainsKey(line.ParentId.Value))
                problems.Add(new($"{path}.parentId", "parent_missing", "الشخص اللي في parentId مش موجود في الشجرة."));

            if (line.Id is not null && !byId.ContainsKey(line.Id.Value))
                problems.Add(new($"{path}.id", "id_missing", "الشخص اللي في id مش موجود في الشجرة."));

            if (line.MemberId is not null && !knownMembers.Contains(line.MemberId.Value))
                problems.Add(new($"{path}.memberId", "member_missing", "العضو اللي في memberId مش موجود على الموقع."));
        }

        if (problems.Count > 0) return TreeImportOutcome.Invalid(problems);

        // Parents before children, whatever order the file came in.
        var order = new List<int>();
        var pending = Enumerable.Range(0, lines.Count).ToList();
        var placed = new HashSet<string>(StringComparer.Ordinal);
        while (pending.Count > 0)
        {
            var moved = false;
            for (var i = pending.Count - 1; i >= 0; i--)
            {
                var index = pending[i];
                var parentKey = Trimmed(lines[index].ParentKey);
                if (parentKey is not null && !placed.Contains(parentKey)) continue;

                order.Add(index);
                pending.RemoveAt(i);
                var ownKey = Trimmed(lines[index].Key);
                if (ownKey is not null) placed.Add(ownKey);
                moved = true;
            }

            if (moved) continue;
            foreach (var index in pending)
                problems.Add(new($"people[{index}].parentKey", "cycle", "فيه دورة في القرابة: حد بيبقى تحت نفسه."));
            return TreeImportOutcome.Invalid(problems);
        }

        var resolved = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var claimed = new HashSet<Guid>();
        var rows = new List<TreeImportRow>();
        var created = 0;
        var updated = 0;
        var unchanged = 0;

        foreach (var index in order)
        {
            var line = lines[index];
            var path = $"people[{index}]";
            var key = Trimmed(line.Key);

            // A line that names no parent leaves the person where they are; only a stated
            // parent moves them. That is what makes a short file safe to run over a full tree.
            var statesParent = Trimmed(line.ParentKey) is not null || line.ParentId is not null;
            var statedParent = Trimmed(line.ParentKey) is { } parentKey
                ? resolved[parentKey]
                : line.ParentId;

            var target = line.Id is { } id
                ? byId[id]
                : MatchExisting(people, line.FullName, statedParent, claimed, statesParent);

            if (target is null)
            {
                var person = new Person(Guid.NewGuid(), line.FullName, line.MemberId, statedParent, line.BirthYear, line.Relation);
                person.Edit(line.FullName, statedParent, line.BirthYear, line.DeathYear,
                    Trimmed(line.Relation), Trimmed(line.SpouseName), ParseGender(line.Gender),
                    Trimmed(line.City), Trimmed(line.Note), line.PhotoImageId, line.MemberId);

                db.People.Add(person);
                people.Add(person);
                byId[person.Id] = person;
                claimed.Add(person.Id);
                if (key is not null) resolved[key] = person.Id;

                rows.Add(new TreeImportRow(key, person.Id, person.FullName, "created"));
                created++;
                continue;
            }

            var parentId = statesParent ? statedParent : target.ParentPersonId;
            if (CreatesLoop(target.Id, parentId, byId))
            {
                problems.Add(new($"{path}.parentKey", "cycle", "النقل ده بيخلي الشخص تحت نفسه."));
                return TreeImportOutcome.Invalid(problems);
            }

            // Whatever the line leaves out stays as the site has it: the file corrects, it never wipes.
            var before = Fingerprint(target);
            target.Edit(line.FullName, parentId,
                line.BirthYear ?? target.BirthYear, line.DeathYear ?? target.DeathYear,
                Trimmed(line.Relation) ?? target.Relation, Trimmed(line.SpouseName) ?? target.SpouseName,
                ParseGender(line.Gender) ?? target.Gender,
                Trimmed(line.City) ?? target.City, Trimmed(line.Note) ?? target.Note,
                line.PhotoImageId ?? target.PhotoImageId, line.MemberId ?? target.MemberId);
            var changed = !before.Equals(Fingerprint(target));

            claimed.Add(target.Id);
            if (key is not null) resolved[key] = target.Id;

            rows.Add(new TreeImportRow(key, target.Id, target.FullName, changed ? "updated" : "unchanged"));
            if (changed) updated++;
            else unchanged++;
        }

        if (!request.DryRun) await db.SaveChangesAsync(ct);

        return TreeImportOutcome.Ok(new TreeImportResult(request.DryRun, created, updated, unchanged, rows));
    }

    private static (string, Guid?, int?, int?, string?, string?, PersonGender?, string?, string?, Guid?, Guid?) Fingerprint(Person person) =>
        (person.FullName, person.ParentPersonId, person.BirthYear, person.DeathYear, person.Relation,
            person.SpouseName, person.Gender, person.City, person.Note, person.PhotoImageId, person.MemberId);

    /// <summary>«male»/«female» as the file writes them, or the Arabic word a dictation uses.</summary>
    private static PersonGender? ParseGender(string? value) => Trimmed(value)?.ToLowerInvariant() switch
    {
        "male" or "m" or "ذكر" => PersonGender.Male,
        "female" or "f" or "أنثى" or "انثى" => PersonGender.Female,
        _ => null,
    };

    /// <summary>Same name under the same parent is the same person: that is what makes a re-run safe.
    /// With no parent stated, the name alone is enough.</summary>
    private static Person? MatchExisting(List<Person> people, string fullName, Guid? parentId, HashSet<Guid> claimed, bool matchParent)
    {
        var name = NameKey(fullName);
        foreach (var person in people)
        {
            if (claimed.Contains(person.Id)) continue;
            if (matchParent && person.ParentPersonId != parentId) continue;
            if (NameKey(person.FullName) != name) continue;
            return person;
        }
        return null;
    }

    private static bool CreatesLoop(Guid id, Guid? parentId, Dictionary<Guid, Person> byId)
    {
        var cursor = parentId;
        for (var hop = 0; hop < MaxDepth; hop++)
        {
            if (cursor is null) return false;
            if (cursor == id) return true;
            cursor = byId.TryGetValue(cursor.Value, out var parent) ? parent.ParentPersonId : null;
        }
        return true;
    }

    private static string NameKey(string value)
    {
        var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', words).ToUpperInvariant();
    }

    private static string? Trimmed(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
