using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.JSInterop;
using RHome.Models;

namespace RHome.Services;

public sealed class SmartHomeService(HttpClient http, IJSRuntime js)
{
    private const string TokenKey = "rhome.flespi.token";
    private const string DeviceKey = "rhome.flespi.device";
    private const string UsageKey = "rhome.light.usage";

    public async Task<string?> GetTokenAsync()
        => await js.InvokeAsync<string?>("smartHome.getStorage", TokenKey);

    public async Task SaveTokenAsync(string token)
        => await js.InvokeVoidAsync("smartHome.setStorage", TokenKey, token);

    public async Task<string?> GetDeviceIdAsync()
        => await js.InvokeAsync<string?>("smartHome.getStorage", DeviceKey);

    public async Task SaveDeviceIdAsync(string deviceId)
        => await js.InvokeVoidAsync("smartHome.setStorage", DeviceKey, deviceId);

    public async Task RemoveTokenFromAddressAsync()
        => await js.InvokeVoidAsync("smartHome.removeTokenFromAddress");

    public async Task<IReadOnlyDictionary<string, int>> GetUsageAsync()
    {
        var value = await js.InvokeAsync<string?>("smartHome.getStorage", UsageKey);
        return string.IsNullOrWhiteSpace(value)
            ? new Dictionary<string, int>()
            : JsonSerializer.Deserialize<Dictionary<string, int>>(value) ?? new Dictionary<string, int>();
    }

    public async Task RecordUsageAsync(string lightId)
    {
        var usage = new Dictionary<string, int>(await GetUsageAsync());
        usage[lightId] = usage.GetValueOrDefault(lightId) + 1;
        await js.InvokeVoidAsync("smartHome.setStorage", UsageKey, JsonSerializer.Serialize(usage));
    }

    public async Task SendSequenceAsync(
        IEnumerable<string> requestIds,
        SmartHomeConfig config,
        string deviceId,
        string channel,
        string token,
        CancellationToken cancellationToken = default)
    {
        foreach (var requestId in requestIds)
        {
            var request = config.Requests.FirstOrDefault(item => item.Id == requestId)
                ?? throw new InvalidOperationException($"Nie znaleziono requestu: {requestId}");

            await SendAsync(request, deviceId, channel, token, cancellationToken);

            if (request.DelayAfterMs > 0)
                await Task.Delay(request.DelayAfterMs, cancellationToken);
        }
    }

    public async Task<Dictionary<string, bool>> ReadStatesAsync(
        SmartHomeConfig config,
        string deviceId,
        string token,
        CancellationToken cancellationToken = default)
    {
        var request = config.Requests.FirstOrDefault(item => item.Id == config.StatusRequest)
            ?? throw new InvalidOperationException("Nie skonfigurowano requestu odczytu stanu.");

        using var response = await SendAsync(request, deviceId, string.Empty, token, cancellationToken);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = document.RootElement;

        if (!string.IsNullOrWhiteSpace(config.StatusResponsePath))
        {
            foreach (var part in config.StatusResponsePath.Split('.', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!root.TryGetProperty(part, out root))
                    throw new InvalidOperationException($"Brak œcie¿ki statusu: {config.StatusResponsePath}");
            }
        }

        return root.EnumerateObject()
            .Where(item => item.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            .ToDictionary(item => item.Name, item => item.Value.GetBoolean());
    }

    private async Task<HttpResponseMessage> SendAsync(
        RequestTemplate template,
        string deviceId,
        string channel,
        string token,
        CancellationToken cancellationToken)
    {
        var replacements = new Dictionary<string, string>
        {
            ["deviceId"] = Uri.EscapeDataString(deviceId),
            ["channel"] = Uri.EscapeDataString(channel)
        };

        string Replace(string value) => replacements.Aggregate(value, (current, item) =>
            current.Replace("{" + item.Key + "}", item.Value, StringComparison.Ordinal));

        using var request = new HttpRequestMessage(new HttpMethod(template.Method), Replace(template.Url));
        request.Headers.Authorization = new AuthenticationHeaderValue("FlespiToken", token);

        foreach (var header in template.Headers)
            request.Headers.TryAddWithoutValidation(header.Key, Replace(header.Value));

        if (!string.IsNullOrWhiteSpace(template.Body))
            request.Content = new StringContent(Replace(template.Body), Encoding.UTF8, "application/json");

        var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            response.Dispose();
            throw new HttpRequestException($"Flespi zwróci³o {(int)response.StatusCode}: {detail}");
        }

        return response;
    }
}
