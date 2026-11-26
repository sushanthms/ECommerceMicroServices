using CatalogService.Models;

namespace CatalogService.Data
{
    public static class DbSeeder
    {
        public static void SeedAdmin(CatalogDbContext db, IConfiguration configuration)
        {
            bool adminExists = db.Users.Any(u => u.Role == "Admin");

            if (adminExists)
                return;

            var admin = new User
            {
                FullName = configuration["AdminSeed:FullName"]!,
                Email = configuration["AdminSeed:Email"]!,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(configuration["AdminSeed:Password"]!),
                Role = "Admin"
            };

            db.Users.Add(admin);
            db.SaveChanges();
        }
    }
}