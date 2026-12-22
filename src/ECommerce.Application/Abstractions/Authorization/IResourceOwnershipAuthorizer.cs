namespace ECommerce.Application.Abstractions.Authorization;

public interface ICurrentUserContext
{
    Guid? UserId { get; }
}

public interface IResourceOwnershipAuthorizer
{
    bool IsOwner(Guid resourceOwnerId);
    void EnsureOwner(Guid resourceOwnerId);
}
