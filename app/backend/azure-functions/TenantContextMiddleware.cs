using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Portal.Middlewares;
using Portal.Services;

namespace azure_functions;

public sealed class TenantContextMiddleware(TenantContextInitializer initializer) : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        if (!context.Items.TryGetValue(TenantAuthorizationMiddleware.SessionKey, out var value)
            || value is not ClerkSession session)
        {
            throw new InvalidOperationException("Tenant context middleware requires an authorized session.");
        }

        if (!initializer.Initialize(session))
        {
            context.GetInvocationResult().Value = new StatusCodeResult(StatusCodes.Status403Forbidden);
            return;
        }

        await next(context);
    }
}
