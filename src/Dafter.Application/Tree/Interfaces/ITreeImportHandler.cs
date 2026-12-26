using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree.Interfaces;

public interface ITreeImportHandler
{
    Task<TreeImportOutcome> HandleAsync(TreeImportRequest request, CancellationToken ct);
}
