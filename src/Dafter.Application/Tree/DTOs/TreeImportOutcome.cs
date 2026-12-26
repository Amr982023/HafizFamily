using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

/// <summary>Either a finished import or the list of lines that stop it. Nothing is written while any line is wrong.</summary>
public sealed record TreeImportOutcome(TreeImportResult? Result, IReadOnlyList<TreeImportProblem> Problems)
{
    public static TreeImportOutcome Ok(TreeImportResult result) => new(result, []);
    public static TreeImportOutcome Invalid(List<TreeImportProblem> problems) => new(null, problems);
}
