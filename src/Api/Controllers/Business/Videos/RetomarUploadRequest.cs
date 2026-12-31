namespace Api.Controllers.Business.Videos;

public sealed class RetomarUploadRequest
{
    public string? ContentType { get; init; }

    public long? TamanhoBytes { get; init; }
}
