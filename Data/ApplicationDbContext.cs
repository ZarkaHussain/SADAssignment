using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SADAssignment.Models;

namespace SADAssignment.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
    }
}

//ApplicationDbContext manages how your application interacts with the database.
// IdentityDbContext<ApplicationUser> provides the database configuration for ASP.NET Core Identity, including users and roles.
// DbContextOptions allows us to configure SQLite as the database provider.