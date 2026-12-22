using ECommerce.Application.Abstractions.Identity;
using ECommerce.Infrastructure.Identity;
using ECommerce.Application.Features.Auth.Google;
using ECommerce.Application.Features.Profile;
using ECommerce.Application.Features.Addresses;
using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Application.Features.Categories;
using ECommerce.Infrastructure.Catalog;
using ECommerce.Application.Features.Products.Admin;
using ECommerce.Application.Features.Products.List;
using ECommerce.Application.Features.Products.Details;
using ECommerce.Application.Features.Products.Highlights;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Infrastructure.Shopping;
using ECommerce.Application.Features.Cart;
using ECommerce.Application.Features.Wishlist;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Application.Features.Orders.History;
using ECommerce.Application.Features.Orders.List;
using ECommerce.Application.Features.Orders.Details;
using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Application.Features.Orders.AdminStatus;
using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Application.Features.Coupons.Admin;
using ECommerce.Application.Coupons;
using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Application.Features.Reviews.Summary;
using ECommerce.Application.Features.Returns.Create;
using ECommerce.Application.Features.Returns.Admin;
using ECommerce.Application.Features.Reviews.Update;
using ECommerce.Application.Features.Reviews.Admin;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IAddressRepository, AddressRepository>();
        services.AddScoped<ISavedPaymentMethodRepository, SavedPaymentMethodRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IAdminProductRepository, AdminProductRepository>();
        services.AddScoped<IProductListRepository, ProductListRepository>();
        services.AddScoped<IProductDetailsRepository, ProductDetailsRepository>();
        services.AddScoped<IProductHighlightsRepository, ProductHighlightsRepository>();
        services.AddScoped<ICurrentCartRepository, CurrentCartRepository>();
        services.AddScoped<ICartCommandRepository, CartCommandRepository>();
        services.AddScoped<IWishlistRepository, WishlistRepository>();
        services.AddScoped<IOrderCreationRepository, OrderCreationRepository>();
        services.AddScoped<IOrderStatusHistoryRepository, OrderStatusHistoryRepository>();
        services.AddScoped<IOrderListRepository, OrderListRepository>();
        services.AddScoped<IOrderDetailsRepository, OrderDetailsRepository>();
        services.AddScoped<IOrderCancellationRepository, OrderCancellationRepository>();
        services.AddScoped<IAdminOrderStatusRepository, AdminOrderStatusRepository>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<ICouponAdminRepository, CouponAdminRepository>();
        services.AddScoped<ICouponLookupRepository, CouponAdminRepository>();
        services.AddScoped<IReviewCreationRepository, ReviewCreationRepository>();
        services.AddScoped<IVerifiedPurchaseRepository, VerifiedPurchaseRepository>();
        services.AddScoped<IReviewRatingSummaryRepository, ReviewRatingSummaryRepository>();
        services.AddScoped<IReturnRequestRepository, ReturnRequestRepository>();
        services.AddScoped<IAdminReturnDecisionRepository, AdminReturnDecisionRepository>();
        services.AddScoped<IReviewUpdateRepository, ReviewUpdateRepository>();
        services.AddScoped<IReviewModerationRepository, ReviewModerationRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IGoogleIdTokenValidator, GoogleIdTokenValidator>();
        services.AddScoped<IEmailVerificationRepository, EmailVerificationRepository>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.Configure<EmailSenderOptions>(configuration.GetSection(EmailSenderOptions.SectionName));
        services.AddScoped<ITokenService, JwtTokenService>();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        return services;
    }
}



