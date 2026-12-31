namespace Domain.Exceptions;

public sealed class DownstreamUnavailableException : DomainException
{
    public DownstreamUnavailableException(string message)
        : base(message)
    {
    }
}
