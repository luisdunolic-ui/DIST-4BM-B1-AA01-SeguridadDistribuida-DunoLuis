using System.Net;
using System.Net.Http.Json;
using Auth.Api.DTOs;

namespace Auth.Api.Services;

public interface INotificacionesApiClient
{
    Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken);
}

public sealed class NotificacionesApiClient(HttpClient httpClient, IConfiguration configuration) : INotificacionesApiClient
{
    public async Task SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/notificaciones/email")
        {
            Content = JsonContent.Create(new SendEmailRequest(to, subject, htmlBody, textBody))
        };
        request.Headers.Add("X-Internal-Api-Key", configuration["Internal:ApiKey"]);
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return;
            var kind = response.StatusCode == HttpStatusCode.GatewayTimeout ? "gateway-timeout" : "http-error";
            throw new RemoteApiException("Notificaciones.Api", kind, $"Notificaciones.Api respondió HTTP {(int)response.StatusCode}.");
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new RemoteApiException("Notificaciones.Api", "client-timeout", "Se agotó el Timeout de Notificaciones.Api.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new RemoteApiException("Notificaciones.Api", "service-unavailable", "No fue posible conectar con Notificaciones.Api.", ex);
        }
    }
}
