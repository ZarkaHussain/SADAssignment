
using Microsoft.AspNetCore.Identity;
using SADAssignment.Models;

namespace SADAssignment.Data.Seed
{
    public static class DevelopmentDataSeeder
    {
        public static async Task SeedUsersAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string fullName,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    IsActive = true,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create test user: {email}. " +
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var result = await userManager.AddToRoleAsync(user, role);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to assign role {role} to {email}.");
                }
            }
        }

        public static async Task SeedAdditionalUsersAsync(
    UserManager<ApplicationUser> userManager,
    string password)
        {
            var students = new[]
            {
        ("student01@test.local", "Aisha Khan"),
        ("student02@test.local", "Oliver Smith"),
        ("student03@test.local", "Amelia Brown"),
        ("student04@test.local", "Noah Patel"),
        ("student05@test.local", "Sophie Wilson"),
        ("student06@test.local", "Adam Ahmed"),
        ("student07@test.local", "Emily Taylor"),
        ("student08@test.local", "Daniel Clarke"),
        ("student09@test.local", "Hannah Ali")
    };

            foreach (var (email, name) in students)
            {
                await SeedUsersAsync(userManager, email, name, password, "Student");
            }

            var tutors = new[]
            {
        ("tutor01@test.local", "Dr Sarah Mitchell"),
        ("tutor02@test.local", "Dr James Walker"),
        ("tutor03@test.local", "Dr Priya Shah")
    };

            foreach (var (email, name) in tutors)
            {
                await SeedUsersAsync(userManager, email, name, password, "Tutor");
            }


                // Additional fictional Module Leaders for development.
    var moduleLeaders = new[]
    {
        ("moduleleader01@test.local", "Dr Emma Richardson"),
        ("moduleleader02@test.local", "Dr Michael Foster"),
        ("moduleleader03@test.local", "Dr Olivia Bennett"),
        ("moduleleader04@test.local", "Dr Daniel Hughes"),
        ("moduleleader05@test.local", "Dr Rebecca Collins")
    };

    foreach (var (email, fullName) in moduleLeaders)
    {
        await SeedUsersAsync(
            userManager,
            email,
            fullName,
            password,
            "ModuleLeader");
    }
            }

        
    }
    

    
}
