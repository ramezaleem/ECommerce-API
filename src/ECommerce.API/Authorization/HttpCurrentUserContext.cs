using System.Security.Claims;
using ECommerce.Application.Abstractions.Authorization;

namespace ECommerce.API.Authorization;

public sealed class HttpCurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    public HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;
    public Guid? UserId => Guid.TryParse(_httpContextAccessor.HttpContext?.User.FindFirstValue("sub"), out var id) ? id : null;
}
