using Application.Abstractions.Clients;
using Application.Abstractions.Progresso;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record ListarVideosQuery(
    int Limit,
    string? Cursor,
    string? Sort,
    string? Nome,
    IReadOnlyList<string> Statuses,
    string BearerToken,
    Guid UserId) : IRequest<VideoListDto>;

public sealed class ListarVideosQueryHandler(
    IUploadGateway upload,
    IProgressoReader progressoReader) : IRequestHandler<ListarVideosQuery, VideoListDto>
{
    public const string StatusExtraindoFrames = "ExtraindoFrames";

    public async Task<VideoListDto> Handle(ListarVideosQuery request, CancellationToken cancellationToken)
    {
        var page = await upload.ListarAsync(
            new ListarVideosFiltro(
                request.Limit,
                request.Cursor,
                request.Sort,
                request.Nome,
                request.Statuses),
            request.BearerToken,
            cancellationToken);
        var items = new List<VideoListItemDto>(page.Items.Count);

        foreach (var item in page.Items)
        {
            ProgressoDto? progresso = null;
            if (string.Equals(item.Status, StatusExtraindoFrames, StringComparison.Ordinal))
            {
                progresso = await progressoReader.GetAsync(request.UserId, item.VideoId, cancellationToken);
            }

            var thumbs = item.Thumbs
                .Select(RewriteThumbPath)
                .ToArray();

            items.Add(item with { Progresso = progresso, Thumbs = thumbs });
        }

        return new VideoListDto(
            items,
            page.NextCursor,
            page.PrevCursor,
            page.TotalCount,
            page.TotalPages,
            page.Limit);
    }

    public static string RewriteThumbPath(string thumb)
    {
        const string uploadPrefix = "/upload/videos/";
        if (thumb.StartsWith(uploadPrefix, StringComparison.Ordinal))
        {
            return "/bff/videos/" + thumb[uploadPrefix.Length..];
        }

        return thumb;
    }
}
