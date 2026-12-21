using System.Text.Json;
using EduHub.Api.Weather;
using Microsoft.AspNetCore.Mvc;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WeatherController(WeatherClient client) : ControllerBase
{
    /// <summary>Current weather (default: Cao Lãnh). Calls the external weather API through the resilient typed client.</summary>
    [HttpGet]
    [ProducesResponseType<CurrentWeather>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> Get(double lat = 10.46, double lon = 105.63, CancellationToken ct = default)
    {
        try
        {
            var weather = await client.GetCurrentAsync(lat, lon, ct);
            return weather?.Current is null
                ? BadGateway("The weather API returned an empty answer.")
                : Ok(weather.Current);
        }
        catch (TimeoutRejectedException)   // too slow, even after the retries
        {
            return Problem(title: "Gateway Timeout", detail: "The weather API took too long to answer.",
                statusCode: StatusCodes.Status504GatewayTimeout);
        }
        catch (BrokenCircuitException)     // the circuit is open: nothing was sent
        {
            return Problem(title: "Service Unavailable", detail: "The weather API is failing; try again in a few seconds.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (HttpRequestException)       // 4xx, 5xx or no connection
        {
            return BadGateway("The weather API returned an error or could not be reached.");
        }
        catch (JsonException)
        {
            return BadGateway("The weather API returned an unreadable answer.");
        }
    }

    private ObjectResult BadGateway(string detail)
        => Problem(title: "Bad Gateway", detail: detail, statusCode: StatusCodes.Status502BadGateway);
}
