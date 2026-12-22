namespace ECommerce.Application.Features.Profile;
public sealed record ProfileResponse(Guid UserId, string Email, string? DisplayName, string? PhoneNumber, DateTimeOffset CreatedAtUtc, DateTimeOffset? EmailVerifiedAtUtc);
public sealed class UpdateProfileRequest { public string DisplayName { get; set; } = string.Empty; public string? PhoneNumber { get; set; } }
