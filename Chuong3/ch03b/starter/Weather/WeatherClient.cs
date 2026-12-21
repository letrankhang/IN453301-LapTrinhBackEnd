namespace EduHub.Api.Weather;

/// <summary>Typed client for the weather API. The HttpClient comes from IHttpClientFactory (see Program.cs).</summary>
public class WeatherClient(HttpClient http)
{
    private const string Fields = "current=temperature_2m,wind_speed_10m";

    /// <summary>Exceptions are not caught here: the controller maps them to 502, 503 or 504.</summary>
    public Task<WeatherResponse?> GetCurrentAsync(double lat, double lon, CancellationToken ct = default)
    {
        // Invariant: on a Vietnamese machine 10.46 would otherwise become "10,46".
        var url = FormattableString.Invariant($"v1/forecast?latitude={lat}&longitude={lon}&{Fields}");
        return http.GetFromJsonAsync<WeatherResponse>(url, ct);
    }
}
