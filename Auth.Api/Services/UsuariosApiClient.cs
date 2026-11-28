using System.Net;
using System.Net.Http.Json;
using Auth.Api.DTOs;

namespace Auth.Api.Services;

public interface IUsuariosApiClient
{
    Task CreateProfileAsync(Guid userId, string fullName, CancellationToken cancellationToken);
}

public sealed class UsuariosApiClient(HttpClient httpClient, IConfiguration configuration) : IUsuariosApiClient
{
    public async Task CreateProfileAsync(Guid userId, string fullName, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/perfiles/internal")
        {
            Content = JsonContent.Create(new CreateProfileRequest(userId, fullName))
        };
        request.Headers.Add("X-Internal-Api-Key", configuration["Internal:ApiKey"]);
        await SendAsync(request, "Usuarios.Api", cancellationToken);
    }

    private async Task SendAsync(HttpRequestMessage request, string service, CancellationToken ct)
    {
        try
        {
            using var response = await httpClient.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return;
            var kind = response.StatusCode == HttpStatusCode.GatewayTimeout ? "gateway-timeout" : "http-error";
            throw new RemoteApiException(service, kind, $"El servicio {service} respondió HTTP {(int)response.StatusCode}.");
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new RemoteApiException(service, "client-timeout", $"Se agotó el Timeout configurado para {service}.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new RemoteApiException(service, "service-unavailable", $"No fue posible conectar con {service}.", ex);
        }
    }
}
