using ECommerce.Application.Abstractions.Authorization;
using ECommerce.Application.Authorization;

namespace ECommerce.ApiTests;

public class OwnershipAuthorizationTests
{
    [Fact]
    public void Owner_can_access_owned_resource()
    {
        var userId = Guid.NewGuid();
        var authorizer = new ResourceOwnershipAuthorizer(new CurrentUser(userId));
        Assert.True(authorizer.IsOwner(userId));
        authorizer.EnsureOwner(userId);
    }

    [Fact]
    public void Different_or_missing_user_cannot_access_resource()
    {
        var ownerId = Guid.NewGuid();
        Assert.False(new ResourceOwnershipAuthorizer(new CurrentUser(Guid.NewGuid())).IsOwner(ownerId));
        Assert.False(new ResourceOwnershipAuthorizer(new CurrentUser(null)).IsOwner(ownerId));
        Assert.Throws<ResourceOwnershipException>(() => new ResourceOwnershipAuthorizer(new CurrentUser(Guid.NewGuid())).EnsureOwner(ownerId));
    }

    private sealed record CurrentUser(Guid? UserId) : ICurrentUserContext;
}
