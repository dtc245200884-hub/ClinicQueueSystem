using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Patient.Client.Services;

public sealed class ClinicQueueApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthSession _session;

    public ClinicQueueApiClient(
        IHttpClientFactory factory,
        AuthSession session)
    {
        _httpClient = factory.CreateClient("ClinicQueueAPI");
        _session = session;
    }

    public Task<T?> GetAsync<T>(string uri)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, uri);
        return SendAsync<T>(request);
    }

    public Task<TResponse?> PostAsync<TRequest, TResponse>(
        string uri,
        TRequest body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(body)
        };

        return SendAsync<TResponse>(request);
    }

    public async Task DeleteAsync(string uri)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, uri);
        await SendAsync<object>(request);
    }

    private async Task<T?> SendAsync<T>(
        HttpRequestMessage request)
    {
        using (request)
        {
            if (!string.IsNullOrWhiteSpace(_session.AccessToken))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        _session.AccessToken);
            }

            using var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"API trả về {(int)response.StatusCode}: {error}",
                    null,
                    response.StatusCode);
            }

            if (response.StatusCode ==
                System.Net.HttpStatusCode.NoContent)
            {
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>();
        }
    }
}