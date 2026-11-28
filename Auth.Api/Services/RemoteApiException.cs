namespace Auth.Api.Services;

public sealed class RemoteApiException(string service, string kind, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public string Service { get; } = service;
    public string Kind { get; } = kind;
}
