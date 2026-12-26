using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

public sealed record TreeImportResult(bool DryRun, int Created, int Updated, int Unchanged, IReadOnlyList<TreeImportRow> People);
