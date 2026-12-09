namespace Application.Models;

public sealed record ProxyResult(int StatusCode, string? ContentType, byte[] Body)
{
    public bool IsSuccessStatusCode => StatusCode is >= 200 and <= 299;
}
