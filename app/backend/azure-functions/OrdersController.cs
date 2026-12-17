using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Dto;
using Portal.Services;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace azure_functions;

public class OrdersController
{
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly IOrderService _orderService;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(IOrderService orderService, IOptions<JsonOptions> jsonOptions, ILogger<OrdersController> logger)
    {
        _orderService = orderService;
        _jsonSerializerOptions = jsonOptions.Value.JsonSerializerOptions;
        _logger = logger;
    }

    [Function("get-orders")]
    public async Task<IActionResult> GetOrders([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders")] HttpRequest req, CancellationToken ct)
    {
        try
        {
            List<OrderResponse> orders = await _orderService.GetOrdersAsync(ct);
            return new OkObjectResult(orders);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return new StatusCodeResult(StatusCodes.Status499ClientClosedRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching orders");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }

    [Function("create-order")]
    public async Task<IActionResult> CreateOrder([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "orders")] HttpRequest req, CancellationToken ct)
    {
        try
        {
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync(ct);
            
            if (string.IsNullOrEmpty(requestBody))
            {
                return new BadRequestObjectResult("Request body is required");
            }

            OrderCreateRequest? orderCreateRequest = JsonSerializer.Deserialize<OrderCreateRequest>(requestBody, _jsonSerializerOptions);
            
            if (orderCreateRequest is null)
            {
                return new BadRequestObjectResult("Invalid order data");
            }

            List<ValidationResult> validationResults = [];
            if (!Validator.TryValidateObject(orderCreateRequest, new ValidationContext(orderCreateRequest), validationResults, true))
            {
                var errors = validationResults
                    .Select(vr => vr.ErrorMessage)
                    .ToList();
                    
                return new BadRequestObjectResult(new { 
                    message = "Validation failed",
                    errors
                });
            }

            Order createdOrder = await _orderService.CreateOrderAsync(orderCreateRequest, ct);
            
            return new CreatedResult($"/api/orders/{createdOrder.Id}", createdOrder);
        }
        catch (ValidationException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return new StatusCodeResult(StatusCodes.Status499ClientClosedRequest);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}
