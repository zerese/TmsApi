using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Entities;

namespace TmsApi.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        // Primary key
        builder.HasKey(s => s.Id);

        // Properties
        builder.Property(s => s.RegistrationNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.GPA)
            .HasPrecision(3, 2);

        builder.Property(s => s.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // NEW: Soft delete property (Exercise 9)
        builder.Property(s => s.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        // NEW: Concurrency token (Exercise 8)
        // PostgreSQL uses xmin system column for row versioning
        builder.Property(s => s.Version)
            .IsRowVersion();

        // NEW: Shadow property for audit (Exercise 8)
        builder.Property<DateTime>("LastUpdated")
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        // Indexes
        builder.HasIndex(s => s.RegistrationNumber)
            .IsUnique();

        builder.HasIndex(s => s.Name);

        // NEW: Query filter for soft delete (Exercise 9)
        builder.HasQueryFilter(s => !s.IsDeleted);

        // Relationships
        builder.HasMany(s => s.Enrollments)
            .WithOne(e => e.Student)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}