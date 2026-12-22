using ECommerce.Application.Abstractions.Authorization;

namespace ECommerce.Application.Authorization;

public sealed class ResourceOwnershipException : Exception
{
    public ResourceOwnershipException() : base("The current user cannot access this resource.") { }
}

public sealed class ResourceOwnershipAuthorizer : IResourceOwnershipAuthorizer
{
    private readonly ICurrentUserContext _currentUser;
    public ResourceOwnershipAuthorizer(ICurrentUserContext currentUser) => _currentUser = currentUser;

    public bool IsOwner(Guid resourceOwnerId) =>
        resourceOwnerId != Guid.Empty && _currentUser.UserId is Guid userId && userId == resourceOwnerId;

    public void EnsureOwner(Guid resourceOwnerId)
    {
        if (!IsOwner(resourceOwnerId))
            throw new ResourceOwnershipException();
    }
}

