using Microsoft.AspNetCore.Identity;

namespace SADAssignment.Data.Seed
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(
            RoleManager<IdentityRole> roleManager)
        {
            string[] roles =
            {
                "Student",
                "Tutor",
                "Admin",
                "ModuleLeader",
                "CourseLeader",
                "AcademicAdviser"
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"Failed to create role: {role}");
                    }
                }
            }
        }
    }
}