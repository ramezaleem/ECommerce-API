using ECommerce.Domain.Orders;
using FluentValidation;

namespace ECommerce.Application.Features.Returns.Create;

public sealed record CreateReturnRequestItem(Guid OrderItemId, int Quantity);
public sealed record CreateReturnRequestRequest(string Reason, IReadOnlyList<CreateReturnRequestItem> Items);
public sealed record ReturnRequestItemResponse(Guid OrderItemId, Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);
public sealed record ReturnRequestResponse(Guid Id, Guid OrderId, ReturnRequestStatus Status, string Reason, IReadOnlyList<ReturnRequestItemResponse> Items, DateTimeOffset CreatedAtUtc, Guid Version);

public static class ReturnQuantityRules
{
    public static bool CanRequest(int purchasedQuantity, int previouslyRequestedQuantity, int requestedQuantity) =>
        purchasedQuantity > 0 && previouslyRequestedQuantity >= 0 && requestedQuantity > 0 &&
        previouslyRequestedQuantity <= purchasedQuantity && requestedQuantity <= purchasedQuantity - previouslyRequestedQuantity;
}

public sealed class CreateReturnRequestValidator : AbstractValidator<CreateReturnRequestRequest>
{
    public CreateReturnRequestValidator()
    {
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(request => request.Items).NotNull().NotEmpty().Must(items => items is not null && items.Select(item => item.OrderItemId).Distinct().Count() == items.Count)
            .WithMessage("Each order item can appear only once in a return request.");
        RuleForEach(request => request.Items).ChildRules(item =>
        {
            item.RuleFor(line => line.OrderItemId).NotEmpty();
            item.RuleFor(line => line.Quantity).InclusiveBetween(1, 99);
        });
    }
}

public enum ReturnRequestFailure
{
    InvalidRequest,
    OrderNotFound,
    OrderNotEligible,
    OrderItemNotFound,
    ReturnQuantityUnavailable
}

public sealed class ReturnRequestException : Exception
{
    public ReturnRequestException(ReturnRequestFailure failure) : base($"Return request failed: {failure}.") => Failure = failure;
    public ReturnRequestFailure Failure { get; }
}

public interface IReturnRequestRepository
{
    Task<ReturnRequest> CreateAsync(Guid userId, Guid orderId, CreateReturnRequestRequest request, DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default);
}

public interface ICreateReturnRequestService
{
    Task<ReturnRequestResponse> CreateAsync(Guid userId, Guid orderId, CreateReturnRequestRequest request, CancellationToken cancellationToken = default);
}

public sealed class CreateReturnRequestService : ICreateReturnRequestService
{
    private readonly IReturnRequestRepository _repository;
    private readonly TimeProvider _clock;

    public CreateReturnRequestService(IReturnRequestRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<ReturnRequestResponse> CreateAsync(Guid userId, Guid orderId, CreateReturnRequestRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (userId == Guid.Empty || orderId == Guid.Empty || string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length > 1000 || request.Items is null || request.Items.Count == 0 ||
            request.Items.Any(item => item.OrderItemId == Guid.Empty || item.Quantity is < 1 or > 99) ||
            request.Items.Select(item => item.OrderItemId).Distinct().Count() != request.Items.Count)
            throw new ReturnRequestException(ReturnRequestFailure.InvalidRequest);

        var result = await _repository.CreateAsync(userId, orderId, request, _clock.GetUtcNow(), cancellationToken);
        return new ReturnRequestResponse(result.Id, result.OrderId, result.Status, result.Reason,
            result.Items.Select(item => new ReturnRequestItemResponse(item.OrderItemId, item.ProductId, item.ProductName, item.Quantity, item.UnitPrice)).ToArray(),
            result.CreatedAtUtc, result.Version);
    }
}
