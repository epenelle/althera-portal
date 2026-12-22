using Portal.Domain;
using Portal.Dto;
using Portal.Models;
using Portal.Persistence.Models;
using Portal.Repositories;
using Portal.Tenancy;
using System.ComponentModel.DataAnnotations;

namespace Portal.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPatientService _patientService;
    private readonly OrganizationContext _organizationCtx;

    public OrderService(IOrderRepository orderRepository, IPatientService patientService, OrganizationContext organizationCtx)
    {
        _orderRepository = orderRepository;
        _patientService = patientService;
        _organizationCtx = organizationCtx;
    }

    public async Task<List<OrderResponse>> GetOrdersAsync(CancellationToken cancellationToken)
    {
        List<OrderModel> orderModels = await _orderRepository.GetAllAsync(cancellationToken);
        List<Patient> patients = await _patientService.GetPatientsAsync(cancellationToken);

        Dictionary<Guid, Patient> patientMap = patients.ToDictionary(p => p.Id);

        return [.. orderModels.Select(o =>
        {
            patientMap.TryGetValue(o.PatientId, out Patient? patient);
            return new OrderResponse
            {
                Id = o.OrderId,
                OrderNumber = o.OrderNumber,
                Patient = new PatientSummary
                {
                    PatientId = o.PatientId,
                    FirstName = patient?.FirstName ?? string.Empty,
                    LastName = patient?.LastName ?? string.Empty,
                },
                Orthosis = new OrthosisDetails
                {
                    Limb = o.Limb,
                    Side = o.Side,
                    ModelId = o.OrthoseModelId,
                    Measurements = o.Measurements,
                },
                ScanId = o.ScanId,
                Status = o.Status,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt,
            };
        })];
    }

    public async Task<Order> CreateOrderAsync(OrderCreateRequest orderCreateRequest, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(orderCreateRequest.PatientId, out var patientId))
        {
            throw new ValidationException("Invalid patient ID.");
        }

        if (!Enum.TryParse<LimbSide>(orderCreateRequest.Side, ignoreCase: true, out var limbSide))
        {
            throw new ValidationException("Invalid side.");
        }

        Patient? patient = await _patientService.GetPatientAsync(patientId, cancellationToken);
        if (patient == null)
        {
            throw new ValidationException("Patient not found.");
        }

        if (orderCreateRequest.ScanId is { } scanId && !ScanBlobName.BelongsTo(scanId, _organizationCtx.Key))
        {
            throw new ValidationException("Invalid scan ID.");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            Limb = orderCreateRequest.Limb,
            Side = limbSide,
            OrthoseModelId = orderCreateRequest.OrthoseModelId,
            Measurements = orderCreateRequest.Measurements,
            ScanId = orderCreateRequest.ScanId,
            Status = OrderStatus.InProgress,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        OrderModel created = await _orderRepository.CreateAsync(order, cancellationToken);

        return created.ToDomain();
    }
}
