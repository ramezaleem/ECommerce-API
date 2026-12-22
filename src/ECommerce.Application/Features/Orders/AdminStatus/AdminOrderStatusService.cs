using ECommerce.Domain.Orders;
using FluentValidation;

namespace ECommerce.Application.Features.Orders.AdminStatus;

public sealed record AdminOrderStatusRequest(OrderStatus Status);

public sealed record AdminOrderStatusResponse(
    Guid OrderId,
    OrderStatus Status,
    DateTimeOffset UpdatedAtUtc);

public sealed class AdminOrderStatusRequestValidator : AbstractValidator<AdminOrderStatusRequest>
{
    public AdminOrderStatusRequestValidator()
    {
        RuleFor(request => request.Status)
            .Must(status => status is OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered)
            .WithMessage("Admin can only advance an order to Processing, Shipped, or Delivered.");
    }
}

public enum AdminOrderStatusFailure
{
    InvalidActor,
    OrderNotFound,
    TransitionNotAllowed,
    ConcurrencyConflict
}

public sealed class AdminOrderStatusException : Exception
{
    public AdminOrderStatusException(AdminOrderStatusFailure failure)
        : base($"Admin order status update failed: {failure}.") => Failure = failure;

    public AdminOrderStatusFailure Failure { get; }
}

public interface IAdminOrderStatusRepository
{
    Task<Order> AdvanceAsync(
        Guid orderId,
        Guid actorUserId,
        OrderStatus targetStatus,
        DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken = default);
}

public interface IAdminOrderStatusService
{
    Task<AdminOrderStatusResponse> AdvanceAsync(
        Guid orderId,
        Guid actorUserId,
        AdminOrderStatusRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class AdminOrderStatusService : IAdminOrderStatusService
{
    private readonly IAdminOrderStatusRepository _repository;
    private readonly IValidator<AdminOrderStatusRequest> _validator;
    private readonly TimeProvider _clock;

    public AdminOrderStatusService(
        IAdminOrderStatusRepository repository,
        IValidator<AdminOrderStatusRequest> validator,
        TimeProvider clock)
    {
        _repository = repository;
        _validator = validator;
        _clock = clock;
    }

    public async Task<AdminOrderStatusResponse> AdvanceAsync(
        Guid orderId,
        Guid actorUserId,
        AdminOrderStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (orderId == Guid.Empty || actorUserId == Guid.Empty)
        {
            throw new AdminOrderStatusException(AdminOrderStatusFailure.InvalidActor);
        }

        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new AdminOrderStatusRequestException(validation.Errors.Select(error => error.ErrorMessage).ToArray());
        }

        var order = await _repository.AdvanceAsync(
            orderId,
            actorUserId,
            request.Status,
            _clock.GetUtcNow(),
            cancellationToken);

        return new AdminOrderStatusResponse(order.Id, order.Status, order.UpdatedAtUtc);
    }
}

public sealed class AdminOrderStatusRequestException : Exception
{
    public AdminOrderStatusRequestException(IReadOnlyList<string> errors)
        : base("The requested order status is not supported.") => Errors = errors;

    public IReadOnlyList<string> Errors { get; }
}
