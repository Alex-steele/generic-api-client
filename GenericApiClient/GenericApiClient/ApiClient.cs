using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace GenericApiClient;
public abstract class ApiClient<TSelf> where TSelf : ApiClient<TSelf>
{
    protected virtual string ClientName => typeof(TSelf).Name;
    
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TSelf> _logger;

    protected ApiClient(IHttpClientFactory httpClientFactory, ILogger<TSelf> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }
    
    protected Task<HttpResponseMessage> GetAsync(string uri, CancellationToken cancellationToken = default) 
        => SendAsync(HttpMethod.Get, uri, cancellationToken);
    
    protected Task<HttpResponseMessage> PostAsync<T>(
        string uri, 
        T payload, 
        JsonSerializerOptions? options = null, 
        CancellationToken cancellationToken = default)
        => SendAsync(HttpMethod.Post, uri, payload, options, cancellationToken);
    
    protected Task<HttpResponseMessage> PutAsync<T>(
        string uri, 
        T payload, 
        JsonSerializerOptions? options = null, 
        CancellationToken cancellationToken = default)
        => SendAsync(HttpMethod.Put, uri, payload, options, cancellationToken);
    
    protected Task<HttpResponseMessage> DeleteAsync(string uri, CancellationToken cancellationToken = default)
        => SendAsync(HttpMethod.Delete, uri, cancellationToken);
    
    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, CancellationToken cancellationToken = default)
        => SendAndLog(BuildMessage(method, uri), cancellationToken);

    protected Task<HttpResponseMessage> SendAsync<T>(
        HttpMethod method, 
        string uri, 
        T payload, 
        JsonSerializerOptions? options = null, 
        CancellationToken cancellationToken = default)
        => SendAndLog(BuildMessage(method, uri, payload, options), cancellationToken);
    
    protected Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken = default) 
        => SendAndLog(message, cancellationToken);
    
    private async Task<HttpResponseMessage> SendAndLog(HttpRequestMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message.RequestUri);
        var client = _httpClientFactory.CreateClient(ClientName);
        
        _logger.LogInformation("Sending {ApiRequestMethod} request to {ApiRequestUri}", message.Method, message.RequestUri);
        var start = Stopwatch.GetTimestamp();
        var response = await client.SendAsync(message, cancellationToken);
        var elapsed = Stopwatch.GetElapsedTime(start);
        _logger.LogInformation("Received {StatusCode} from {Method} {Uri} in {ElapsedMs}ms", response.StatusCode, message.Method, message.RequestUri, elapsed.TotalMilliseconds);
        
        return response;
    }

    private static HttpRequestMessage BuildMessage(HttpMethod method, string uri) => new (method, uri);
    
    private static HttpRequestMessage BuildMessage<T>(HttpMethod method, string uri, T payload, JsonSerializerOptions? jsonSerializerOptions = null)
    {
        var jsonContent = JsonContent.Create(payload, options: jsonSerializerOptions ?? JsonSerializerOptions.Web);
        return new HttpRequestMessage(method, uri)
        {
            Content = jsonContent
        };
    }
}

