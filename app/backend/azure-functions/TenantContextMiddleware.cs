using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Portal.Tenancy;

namespace azure_functions;

public sealed class TenantContextMiddleware(ClinicContext clinicContext) : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        if (!context.Items.TryGetValue(TenantAuthorizationMiddleware.OrganizationIdKey, out var value)
            || value is not string organizationId)
        {
            throw new InvalidOperationException("Tenant context middleware requires an authorized organization.");
        }

        clinicContext.Initialize("clerk", organizationId);
        await next(context);
    }
}
