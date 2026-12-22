using ECommerce.Domain.Orders;
using FluentValidation;

namespace ECommerce.Application.Features.Returns.Admin;

public sealed record AdminReturnDecisionRequest(Guid Version, ReturnRequestStatus Decision, string? Note);
public sealed record AdminReturnDecisionResponse(
    Guid Id,
    Guid OrderId,
    ReturnRequestStatus Status,
    Guid? DecidedByUserId,
    DateTimeOffset? DecidedAtUtc,
    string? DecisionNote,
    Guid Version);

public sealed class AdminReturnDecisionRequestValidator : AbstractValidator<AdminReturnDecisionRequest>
{
    public AdminReturnDecisionRequestValidator()
    {
        RuleFor(request => request.Version).NotEmpty();
        RuleFor(request => request.Decision)
            .Must(decision => decision is ReturnRequestStatus.Approved or ReturnRequestStatus.Rejected)
            .WithMessage("Decision must be Approved or Rejected.");
        RuleFor(request => request.Note).MaximumLength(1000);
        RuleFor(request => request.Note)
            .NotEmpty()
            .When(request => request.Decision == ReturnRequestStatus.Rejected)
            .WithMessage("A reason is required when rejecting a return request.");
    }
}

public enum AdminReturnDecisionFailure
{
    InvalidDecision,
    ReturnRequestNotFound,
    StateConflict,
    ConcurrencyConflict,
    InventoryRestoreFailed
}

public sealed class AdminReturnDecisionException : Exception
{
    public AdminReturnDecisionException(AdminReturnDecisionFailure failure) : base($"Return decision failed: {failure}.") => Failure = failure;
    public AdminReturnDecisionFailure Failure { get; }
}

public interface IAdminReturnDecisionRepository
{
    Task<ReturnRequest?> FindAsync(Guid returnRequestId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAdminReturnDecisionService
{
    Task<AdminReturnDecisionResponse> DecideAsync(Guid returnRequestId, Guid adminUserId, AdminReturnDecisionRequest request, CancellationToken cancellationToken = default);
}

public sealed class AdminReturnDecisionService : IAdminReturnDecisionService
{
    private readonly IAdminReturnDecisionRepository _repository;
    private readonly TimeProvider _clock;

    public AdminReturnDecisionService(IAdminReturnDecisionRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<AdminReturnDecisionResponse> DecideAsync(Guid returnRequestId, Guid adminUserId, AdminReturnDecisionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (returnRequestId == Guid.Empty || adminUserId == Guid.Empty || request.Version == Guid.Empty ||
            request.Decision is not (ReturnRequestStatus.Approved or ReturnRequestStatus.Rejected) ||
            request.Note?.Trim().Length > 1000 || request.Decision == ReturnRequestStatus.Rejected && string.IsNullOrWhiteSpace(request.Note))
            throw new AdminReturnDecisionException(AdminReturnDecisionFailure.InvalidDecision);

        var entity = await _repository.FindAsync(returnRequestId, cancellationToken)
            ?? throw new AdminReturnDecisionException(AdminReturnDecisionFailure.ReturnRequestNotFound);
        try
        {
            entity.Decide(request.Version, request.Decision, adminUserId, request.Note, _clock.GetUtcNow());
        }
        catch (ReturnRequestConcurrencyException)
        {
            throw new AdminReturnDecisionException(AdminReturnDecisionFailure.ConcurrencyConflict);
        }
        catch (InvalidReturnRequestTransitionException)
        {
            throw new AdminReturnDecisionException(AdminReturnDecisionFailure.StateConflict);
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return new AdminReturnDecisionResponse(entity.Id, entity.OrderId, entity.Status, entity.DecidedByUserId, entity.DecidedAtUtc, entity.DecisionNote, entity.Version);
    }
}
