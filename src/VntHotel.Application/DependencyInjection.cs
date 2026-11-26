using Microsoft.Extensions.DependencyInjection;
using VntHotel.Application.Features.Auth;
using VntHotel.Application.Features.Bookings;
using VntHotel.Application.Features.Customers;
using VntHotel.Application.Features.Reports;
using VntHotel.Application.Features.Rooms;
using VntHotel.Application.Features.RoomTypes;
using VntHotel.Application.Features.ServiceItems;
using VntHotel.Application.Features.Users;

namespace VntHotel.Application;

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
