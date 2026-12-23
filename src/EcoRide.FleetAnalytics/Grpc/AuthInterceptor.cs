using Grpc.Core;
using Grpc.Core.Interceptors;

namespace EcoRide.FleetAnalytics.Grpc;

/// <summary>
/// Server-side gRPC interceptor validating API Token authentication via HTTP/2 Metadata headers.
/// </summary>
public sealed class AuthInterceptor : Interceptor
{
    public const string ApiKeyHeaderName = "x-api-key";
    private readonly string _expectedApiToken;
    private readonly ILogger<AuthInterceptor> _logger;

    public AuthInterceptor(IConfiguration configuration, ILogger<AuthInterceptor> logger)
    {
        _expectedApiToken = configuration["GrpcSecurity:ApiToken"] ?? "ecoride-internal-grpc-token-2026";
        _logger = logger;
    }

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        _logger.LogInformation("Received gRPC Call: {Method}", context.Method);

        Metadata.Entry? apiKeyEntry = context.RequestHeaders
            .FirstOrDefault(h => string.Equals(h.Key, ApiKeyHeaderName, StringComparison.OrdinalIgnoreCase));

        if (apiKeyEntry is null || !string.Equals(apiKeyEntry.Value, _expectedApiToken, StringComparison.Ordinal))
        {
            _logger.LogWarning("Metadata Authentication Failed for {Method}. Missing or invalid API token.", context.Method);
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Invalid or missing gRPC API token in call headers."));
        }

        _logger.LogInformation("Metadata Authentication Successful. Valid API Token detected in Call Headers.");
        return await continuation(request, context);
    }
}
