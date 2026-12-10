using Microsoft.Extensions.DependencyInjection;
using HotelDesk.Application.Features.Auth;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.ContactMessages;
using HotelDesk.Application.Features.Customers;
using HotelDesk.Application.Features.Guests;
using HotelDesk.Application.Features.Reports;
using HotelDesk.Application.Features.Rooms;
using HotelDesk.Application.Features.RoomTypes;
using HotelDesk.Application.Features.ServiceItems;
using HotelDesk.Application.Features.Users;

namespace HotelDesk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // TimeProvider (đồng hồ theo múi giờ khách sạn) do Infrastructure đăng ký.
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRoomTypeService, RoomTypeService>();
        services.AddScoped<IRoomTypeImageService, RoomTypeImageService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IIdentityImageService, IdentityImageService>();
        services.AddScoped<IServiceItemService, ServiceItemService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IGuestAccountService, GuestAccountService>();
        services.AddScoped<IContactMessageService, ContactMessageService>();
        return services;
    }
}
