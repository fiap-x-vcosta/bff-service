namespace Application.Abstractions.Clients;

public interface IUploadGateway
{
    HttpClient Http { get; }
}
