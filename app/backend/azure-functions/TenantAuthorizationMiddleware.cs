using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Portal.Services;

namespace azure_functions;

public sealed class TenantAuthorizationMiddleware(IClerkTokenValidator validator) : IFunctionsWorkerMiddleware
{
    internal const string OrganizationIdKey = "TenantAuthorizationMiddleware.OrganizationId";

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var http = context.GetHttpContext()
            ?? throw new InvalidOperationException("The authorization middleware requires an HTTP invocation.");
        // Prevent shared caches from retaining sensitive clinic responses.
        http.Response.Headers.CacheControl = "private, no-store";

        var authorization = http.Request.Headers.Authorization;
        if (authorization.Count != 1
            || !AuthenticationHeaderValue.TryParse(authorization[0], out var header)
            || !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(header.Parameter))
        {
            RejectUnauthorized(context, http.Response);
            return;
        }

        var session = await validator.ValidateAsync(header.Parameter, context.CancellationToken);
        if (session is null)
        {
            RejectUnauthorized(context, http.Response);
            return;
        }

        if (session.OrganizationId is not { } organizationId)
        {
            context.GetInvocationResult().Value = new StatusCodeResult(StatusCodes.Status403Forbidden);
            return;
        }

        context.Items[OrganizationIdKey] = organizationId;
        await next(context);
    }

    private static void RejectUnauthorized(FunctionContext context, HttpResponse response)
    {
        response.Headers.WWWAuthenticate = "Bearer";
        context.GetInvocationResult().Value = new UnauthorizedResult();
    }
}
