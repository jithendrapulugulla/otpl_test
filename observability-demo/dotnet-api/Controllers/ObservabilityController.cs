using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Serilog;

namespace ObservabilityDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ObservabilityController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ObservabilityController> _logger;
    private static readonly ActivitySource ActivitySource = new("observability-demo-api");

    public ObservabilityController(IHttpClientFactory httpClientFactory, ILogger<ObservabilityController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [HttpGet("success")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Success()
    {
        using var activity = ActivitySource.StartActivity("ProcessSuccessRequest");
        activity?.SetTag("request.type", "success");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.route", "/api/observability/success");

        _logger.LogInformation("Processing successful request");

        var result = new
        {
            message = "Success! This trace was sampled.",
            timestamp = DateTime.UtcNow,
            traceId = Activity.Current?.Id,
            spanId = Activity.Current?.SpanId.ToString()
        };

        _logger.LogInformation("Request completed successfully: {@Result}", result);
        return Ok(result);
    }

    [HttpGet("error")]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult Error()
    {
        using var activity = ActivitySource.StartActivity("ProcessErrorRequest");
        activity?.SetTag("request.type", "error");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.route", "/api/observability/error");
        activity?.SetTag("error.triggered", true);

        _logger.LogWarning("About to simulate an error");

        try
        {
            throw new InvalidOperationException("This is a simulated error for observability demo");
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

            _logger.LogError(ex, "Exception occurred in error endpoint. TraceId: {TraceId}, SpanId: {SpanId}",
                Activity.Current?.Id,
                Activity.Current?.SpanId.ToString());

            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "An error occurred",
                message = ex.Message,
                traceId = Activity.Current?.Id,
                timestamp = DateTime.UtcNow
            });
        }
    }

    [HttpGet("http-call")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> HttpCall()
    {
        using var activity = ActivitySource.StartActivity("MakeHttpCall");
        activity?.SetTag("request.type", "http_call");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.route", "/api/observability/http-call");

        _logger.LogInformation("Making HTTP call to httpbin");

        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync("https://httpbin.org/uuid");

            activity?.SetTag("http.status_code", (int)response.StatusCode);
            activity?.SetTag("external.api", "httpbin.org");

            _logger.LogInformation("HTTP call completed with status {StatusCode}", response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();

            return Ok(new
            {
                message = "HTTP call completed",
                statusCode = response.StatusCode,
                externalResponse = content,
                traceId = Activity.Current?.Id
            });
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

            _logger.LogError(ex, "HTTP call failed");

            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "HTTP call failed",
                message = ex.Message
            });
        }
    }

    [HttpGet("slow")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Slow()
    {
        using var activity = ActivitySource.StartActivity("SlowRequest");
        activity?.SetTag("request.type", "slow");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.route", "/api/observability/slow");

        _logger.LogInformation("Starting slow operation");

        // Simulate slow work
        await Task.Delay(2000);

        activity?.SetTag("duration.ms", 2000);

        _logger.LogInformation("Slow operation completed");

        return Ok(new
        {
            message = "Slow operation completed",
            durationMs = 2000,
            traceId = Activity.Current?.Id
        });
    }

    [HttpGet("chain")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Chain()
    {
        using var activity = ActivitySource.StartActivity("ChainedRequest");
        activity?.SetTag("request.type", "chain");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.route", "/api/observability/chain");

        _logger.LogInformation("Starting chained operations");

        var results = new List<object>();

        // Call success
        using (var span1 = ActivitySource.StartActivity("CallSuccess"))
        {
            span1?.SetTag("step", 1);
            _logger.LogInformation("Step 1: Calling success endpoint");
            await Task.Delay(100);
            results.Add(new { step = 1, result = "success", duration = 100 });
        }

        // Call slow
        using (var span2 = ActivitySource.StartActivity("CallSlow"))
        {
            span2?.SetTag("step", 2);
            _logger.LogInformation("Step 2: Calling slow endpoint");
            await Task.Delay(500);
            results.Add(new { step = 2, result = "slow", duration = 500 });
        }

        // Call http
        using (var span3 = ActivitySource.StartActivity("CallHttpCall"))
        {
            span3?.SetTag("step", 3);
            _logger.LogInformation("Step 3: Calling http-call endpoint");
            await Task.Delay(200);
            results.Add(new { step = 3, result = "http_call", duration = 200 });
        }

        activity?.SetTag("total_steps", 3);

        _logger.LogInformation("Chained operations completed with {StepCount} steps", results.Count);

        return Ok(new
        {
            message = "Chained operations completed",
            steps = results,
            traceId = Activity.Current?.Id
        });
    }
}
