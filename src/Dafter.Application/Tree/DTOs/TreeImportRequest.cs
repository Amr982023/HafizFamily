using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;

namespace Dafter.Application.Tree;

public sealed record TreeImportRequest(IReadOnlyList<TreeImportPerson>? People = null, bool DryRun = false);
