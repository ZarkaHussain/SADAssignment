using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SADAssignment.Data;
using SADAssignment.Models;
using SADAssignment.Data.Seed;
using SADAssignment.Repositories;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services;
using SADAssignment.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);


//attendance repository and service dependency injection
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();

// Add MVC controllers and views.
builder.Services.AddControllersWithViews();

// Configure SQLite database.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure ASP.NET Core Identity.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// Authentication must come before authorisation.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
    .GetRequiredService<RoleManager<IdentityRole>>();
    await IdentitySeeder.SeedRolesAsync(roleManager);

    if (app.Environment.IsDevelopment())
    {
        var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();
        var password = app.Configuration["SeedUsers:Password"];

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Set SeedUsers:Password using dotnet user-secrets.");

        }
        await DevelopmentDataSeeder.SeedUsersAsync(
            userManager,
            "student@test.local",
            "Test Student",
            password,
            "Student"
        );

        await DevelopmentDataSeeder.SeedUsersAsync(
            userManager,
            "tutor@test.local",
            "Test Tutor",
            password,
            "Tutor");


        await DevelopmentDataSeeder.SeedUsersAsync(
            userManager,
            "admin@test.local",
            "Test Admin",
            password,
            "Admin");
        var dbContext = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

        await AcademicDataSeeder.SeedAsync(dbContext, userManager);
    }
    
}
app.Run();