namespace HotelDesk.Api.Controllers;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Staff = "Admin,Receptionist";

    /// <summary>Khách tự đăng ký trên trang web; chỉ gọi được /api/guest.</summary>
    public const string Customer = "Customer";
}
