using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Portal.Middlewares;

namespace azure_functions;

public sealed class TenantAuthorizationMiddleware(TenantAuthorizer tenantAuthorizer) : IFunctionsWorkerMiddleware
{
    internal const string SessionKey = "TenantAuthorizationMiddleware.Session";

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var http = context.GetHttpContext()
            ?? throw new InvalidOperationException("The authorization middleware requires an HTTP invocation.");
        // Prevent shared caches from retaining sensitive organization responses.
        http.Response.Headers.CacheControl = "private, no-store";

        var headers = http.Request.Headers.Authorization;
        if (headers.Count != 1 || !AuthenticationHeaderValue.TryParse(headers[0], out var authorization))
        {
            RejectUnauthorized(context, http.Response);
            return;
        }

        var result = await tenantAuthorizer.AuthorizeAsync(
            authorization,
            context.CancellationToken);
        if (result.Session is null)
        {
            RejectUnauthorized(context, http.Response);
            return;
        }

        context.Items[SessionKey] = result.Session;
        await next(context);
    }

    private static void RejectUnauthorized(FunctionContext context, HttpResponse response)
    {
        response.Headers.WWWAuthenticate = "Bearer";
        context.GetInvocationResult().Value = new UnauthorizedResult();
    }
}
