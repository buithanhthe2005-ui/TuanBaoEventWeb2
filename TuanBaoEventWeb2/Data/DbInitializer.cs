
using Microsoft.AspNetCore.Identity;
using TuanBaoEventWeb2.Models;

namespace TuanBaoEventWeb2.Data
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAsync(
            IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles =
            {
                "Admin",
                "Staff",
                "Customer"
            };

            // Tạo các vai trò nếu chưa tồn tại
            foreach (var role in roles)
            {
                bool exists = await roleManager.RoleExistsAsync(role);

                if (!exists)
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new Exception(
                            $"Không thể tạo vai trò {role}: " +
                            string.Join(", ",
                                result.Errors.Select(e => e.Description)));
                    }
                }
            }

            // Tìm tài khoản quản trị
            const string adminEmail = "buithanhthe2005@gmail.com";

            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                throw new Exception(
                    $"Không tìm thấy tài khoản Admin: {adminEmail}");
            }

            // Chỉ thêm quyền Admin nếu tài khoản chưa có
            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                var result = await userManager.AddToRoleAsync(
                    adminUser, "Admin");

                if (!result.Succeeded)
                {
                    throw new Exception(
                        "Không thể cấp quyền Admin: " +
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
