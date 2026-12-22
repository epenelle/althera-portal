using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace azure_functions;

public class TestController
{
    internal const string FunctionName = "hello";

    [Function(FunctionName)]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "hello")] HttpRequest req, CancellationToken ct)
    {
        return new CreatedResult("/hello", new { message = "Hello, World!" });
    }
}
