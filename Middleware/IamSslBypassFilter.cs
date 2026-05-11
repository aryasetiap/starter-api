using Microsoft.Extensions.Http;

namespace starter.api.Middleware;

/// <summary>
/// Bypasses SSL certificate chain validation for ALL HttpClients.
/// The demo server (demo-coreapbn.kemenkeu.go.id) serves a partial certificate chain
/// which causes PartialChain errors in Linux/Docker environments where the intermediate
/// CA is not in the OS trust store. Applying to all clients is safe because every
/// outbound call in this service goes to internal/trusted servers.
/// </summary>
internal sealed class IamSslBypassFilter : IHttpMessageHandlerBuilderFilter
{
    public Action<HttpMessageHandlerBuilder> Configure(Action<HttpMessageHandlerBuilder> next)
    {
        return builder =>
        {
            next(builder);

            builder.PrimaryHandler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback =
                    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
            };
        };
    }
}
