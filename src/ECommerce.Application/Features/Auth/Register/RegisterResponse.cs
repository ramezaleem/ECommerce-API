namespace ECommerce.Application.Features.Auth.Register;

public sealed record RegisterResponse(Guid UserId, string Email, DateTimeOffset CreatedAtUtc);
