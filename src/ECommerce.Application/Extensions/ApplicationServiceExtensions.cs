using ECommerce.Application.Behaviors;
using ECommerce.Application.Authorization;
using ECommerce.Application.Abstractions.Authorization;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Features.Products;
using ECommerce.Application.Features.Auth.Register;
using ECommerce.Application.Features.Auth.Login;
using ECommerce.Application.Features.Auth.Refresh;
using ECommerce.Application.Features.Auth.Logout;
using ECommerce.Application.Features.Auth.VerifyEmail;
using ECommerce.Application.Features.Auth.Google;
using ECommerce.Application.Features.Profile;
using ECommerce.Application.Features.Addresses;
using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Application.Features.Categories;
using ECommerce.Application.Features.Products.Admin;
using ECommerce.Application.Features.Products.List;
using ECommerce.Application.Features.Products.Details;
using ECommerce.Application.Features.Products.Highlights;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Features.Cart.Add;
using ECommerce.Application.Features.Cart.Update;
using ECommerce.Application.Features.Cart.Remove;
using ECommerce.Application.Features.Wishlist;
using ECommerce.Application.Pricing;
using ECommerce.Application.Coupons;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Application.Features.Orders.History;
using ECommerce.Application.Features.Orders.List;
using ECommerce.Application.Features.Orders.Details;
using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Application.Features.Orders.AdminStatus;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Application.Extensions;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IResourceOwnershipAuthorizer, ResourceOwnershipAuthorizer>();
        services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
        services.AddScoped<IValidator<RegisterRequest>, RegisterRequestValidator>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RefreshRequest>, RefreshRequestValidator>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IValidator<LogoutRequest>, LogoutRequestValidator>();
        services.AddScoped<ILogoutService, LogoutService>();
        services.AddScoped<IValidator<VerifyEmailRequest>, VerifyEmailRequestValidator>();
        services.AddScoped<IVerifyEmailService, VerifyEmailService>();
        services.AddScoped<IGoogleAuthService, GoogleAuthService>();
        services.AddScoped<IValidator<UpdateProfileRequest>, UpdateProfileRequestValidator>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IValidator<AddressRequest>, AddressRequestValidator>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<IValidator<SavePaymentMethodRequest>, SavePaymentMethodRequestValidator>();
        services.AddScoped<ISavedPaymentMethodService, SavedPaymentMethodService>();
        services.AddScoped<IValidator<CategoryRequest>, CategoryRequestValidator>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IValidator<CreateProductAdminRequest>, CreateProductAdminRequestValidator>();
        services.AddScoped<IValidator<UpdateProductAdminRequest>, UpdateProductAdminRequestValidator>();
        services.AddScoped<IAdminProductService, AdminProductService>();
        services.AddScoped<IValidator<ProductListQuery>, ProductListQueryValidator>();
        services.AddScoped<IProductListService, ProductListService>();
        services.AddScoped<IProductDetailsService, ProductDetailsService>();
        services.AddScoped<IValidator<ProductHighlightsQuery>, ProductHighlightsQueryValidator>();
        services.AddScoped<IProductHighlightsService, ProductHighlightsService>();
        services.AddScoped<IPricingCalculationService, PricingCalculationService>();
        services.AddScoped<ICouponValidationService, CouponValidationService>();
        services.AddScoped<IDiscountCalculationService, DiscountCalculationService>();
        services.AddScoped<IValidator<CheckoutRequest>, CheckoutRequestValidator>();
        services.AddScoped<ICheckoutValidationService, CheckoutValidationService>();
        services.AddScoped<ICreateOrderService, CreateOrderService>();
        services.AddScoped<IOrderStatusHistoryService, OrderStatusHistoryService>();
        services.AddScoped<IValidator<GetMyOrdersQuery>, GetMyOrdersQueryValidator>();
        services.AddScoped<IGetMyOrdersService, GetMyOrdersService>();
        services.AddScoped<IOrderDetailsService, OrderDetailsService>();
        services.AddScoped<ICancelOrderService, CancelOrderService>();
        services.AddScoped<IValidator<AdminOrderStatusRequest>, AdminOrderStatusRequestValidator>();
        services.AddScoped<IAdminOrderStatusService, AdminOrderStatusService>();
        services.AddScoped<IOrderPriceResolutionService, OrderPriceResolutionService>();
        services.AddScoped<IOrderChargesCalculationService, OrderChargesCalculationService>();
        services.AddSingleton(OrderChargesPolicy.NoCharges);
        services.AddScoped<IGetCurrentCartService, GetCurrentCartService>();
        services.AddScoped<IValidator<AddCartItemRequest>, AddCartItemRequestValidator>();
        services.AddScoped<IValidator<UpdateCartItemRequest>, UpdateCartItemRequestValidator>();
        services.AddScoped<IAddCartItemService, AddCartItemService>();
        services.AddScoped<IUpdateCartItemService, UpdateCartItemService>();
        services.AddScoped<IRemoveCartItemService, RemoveCartItemService>();
        services.AddScoped<WishlistService>();
        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped(typeof(ValidationBehavior<,>));
        return services;
    }
}




