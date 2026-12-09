using Application.Models;

namespace Application.Abstractions.Progresso;

public interface IProgressoReader
{
    Task<ProgressoDto?> GetAsync(Guid userId, Guid videoId, CancellationToken cancellationToken);
}
