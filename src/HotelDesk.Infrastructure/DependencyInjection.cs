using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HotelDesk.Application.Abstractions;
using HotelDesk.Infrastructure.Persistence;
using HotelDesk.Infrastructure.Security;
using HotelDesk.Infrastructure.Time;

namespace HotelDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default.");

        // Khai báo phiên bản server (vd "8.0.36-mysql" hoặc "10.4.32-mariadb") để không phải
        // kết nối database lúc khởi động chỉ để dò phiên bản; để trống thì tự dò.
        var configuredVersion = configuration["Database:ServerVersion"];
        var serverVersion = string.IsNullOrWhiteSpace(configuredVersion)
            ? ServerVersion.AutoDetect(connectionString)
            : ServerVersion.Parse(configuredVersion);

        services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, serverVersion));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.Section))
            .Validate(o => o.SigningKey.Length >= 32, "Jwt:SigningKey phải dài ít nhất 32 ký tự.")
            .ValidateOnStart();
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.Section));

        // Mọi "hôm nay", "bây giờ" trong nghiệp vụ tính theo giờ khách sạn, không theo giờ máy chủ.
        services.AddSingleton<TimeProvider>(HotelTimeProvider.Create(configuration["Hotel:TimeZone"]));

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<DataSeeder>();
        return services;
    }
}
