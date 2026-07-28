using Microsoft.EntityFrameworkCore;
using TmsApi.Domain.Entities;

namespace TmsApi.Infrastructure.Persistence;

public static class DataSeeder
{
    private static readonly (string Code, string Title, int Capacity)[] Courses =
    [
        ("CSE-101", "Web Development Fundamentals", 30),
        ("CSE-102", "TypeScript Essentials", 30),
        ("CSE-103", "Git and Collaborative Workflows", 25),
        ("CSE-201", "ASP.NET Core Fundamentals", 28),
        ("CSE-202", "Entity Framework Core and PostgreSQL", 28),
        ("CSE-203", "Building RESTful Web APIs", 28),
        ("CSE-301", "Advanced Web API Patterns", 24),
        ("CSE-302", "Angular Fundamentals", 26),
        ("CSE-303", "Angular Advanced", 24),
        ("CSE-304", "Full-Stack Integration", 22),
        ("CSE-305", "Testing and Quality Assurance", 22),
        ("CSE-306", "Security and Authentication", 20)
    ];

    public static async Task SeedAsync(TmsDbContext context, CancellationToken ct = default)
    {
        try
        {
            // Check if tables exist before trying to migrate
            var exists = await context.Database
                .ExecuteSqlRawAsync("SELECT 1 FROM pg_tables WHERE schemaname = 'public' AND tablename = 'Courses';", ct);

            // If Courses table exists, just seed data if empty
            if (await context.Courses.AnyAsync(ct))
            {
                return;
            }

            // Only migrate if database is empty
            await context.Database.MigrateAsync(ct);

            foreach (var (code, title, capacity) in Courses)
            {
                context.Courses.Add(new Course
                {
                    Code = code,
                    Title = title,
                    Capacity = capacity
                });
            }

            await context.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Seeder warning: {ex.Message}");
        }
    }
}