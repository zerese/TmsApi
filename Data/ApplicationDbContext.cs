using Microsoft.EntityFrameworkCore;
using TmsApi.Models;

namespace TmsApi.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Course> Courses { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unique constraint for Course Code
            modelBuilder.Entity<Course>()
                .HasIndex(c => c.Code)
                .IsUnique();

            // Seed data
            modelBuilder.Entity<Student>().HasData(
                new Student { Id = 1, FirstName = "John", LastName = "Doe", Email = "john.doe@example.com", IsActive = true },
                new Student { Id = 2, FirstName = "Jane", LastName = "Smith", Email = "jane.smith@example.com", IsActive = true }
            );

            modelBuilder.Entity<Course>().HasData(
                new Course { Id = 1, Title = "Intro to Programming", Description = "Learn programming basics", Code = "CS-101", MaxCapacity = 30, CurrentEnrollment = 0, CreatedAt = DateTime.UtcNow },
                new Course { Id = 2, Title = "Web Development", Description = "Learn web development", Code = "CS-201", MaxCapacity = 25, CurrentEnrollment = 0, CreatedAt = DateTime.UtcNow }
            );
        }
    }
}