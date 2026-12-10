namespace EsraAtolye.Application.Identity;

public static class Roles
{
    public const string Customer = "Customer";
    public const string Workshop = "Workshop";
    public const string Admin = "Admin";

    public static readonly string[] All = [Customer, Workshop, Admin];
}
