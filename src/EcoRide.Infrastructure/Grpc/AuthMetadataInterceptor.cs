using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Configuration;

namespace EcoRide.Infrastructure.Grpc;

/// <summary>
/// Client-side gRPC interceptor that attaches the shared API security token
/// to every outgoing call's HTTP/2 Metadata headers.
/// </summary>
public sealed class AuthMetadataInterceptor : Interceptor
{
    public const string ApiKeyHeaderName = "x-api-key";
    private readonly string _apiToken;

    public AuthMetadataInterceptor(IConfiguration configuration)
    {
        _apiToken = configuration["GrpcSecurity:ApiToken"] ?? "ecoride-internal-grpc-token-2026";
    }

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        Metadata headers = context.Options.Headers ?? new Metadata();
        if (!headers.Any(h => string.Equals(h.Key, ApiKeyHeaderName, StringComparison.OrdinalIgnoreCase)))
        {
            headers.Add(ApiKeyHeaderName, _apiToken);
        }

        CallOptions newOptions = context.Options.WithHeaders(headers);
        ClientInterceptorContext<TRequest, TResponse> newContext = new(
            context.Method,
            context.Host,
            newOptions);

        return continuation(request, newContext);
    }
}
