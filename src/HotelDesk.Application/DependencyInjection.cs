using Microsoft.Extensions.DependencyInjection;
using HotelDesk.Application.Features.Auth;
using HotelDesk.Application.Features.Bookings;
using HotelDesk.Application.Features.Customers;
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
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRoomTypeService, RoomTypeService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IServiceItemService, ServiceItemService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IUserService, UserService>();
        return services;
    }
}
