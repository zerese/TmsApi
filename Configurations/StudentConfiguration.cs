using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Entities;

namespace TmsApi.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        // ===== PRIMARY KEY =====
        builder.HasKey(s => s.Id);

        // ===== PROPERTIES =====
        builder.Property(s => s.RegistrationNumber)
            .IsRequired()           // NOT NULL
            .HasMaxLength(50);      // VARCHAR(50)

        builder.Property(s => s.Name)
            .IsRequired()           // NOT NULL
            .HasMaxLength(100);     // VARCHAR(100)

        builder.Property(s => s.GPA)
            .HasPrecision(3, 2);    // DECIMAL(3,2) e.g., 3.80

        builder.Property(s => s.IsActive)
            .IsRequired()
            .HasDefaultValue(true); // DEFAULT TRUE

        // ===== INDEXES =====
        // Unique constraint on RegistrationNumber (natural key)
        builder.HasIndex(s => s.RegistrationNumber)
            .IsUnique();

        // Index for faster searches by name
        builder.HasIndex(s => s.Name);

        // ===== RELATIONSHIPS =====
        // Student has many Enrollments
        builder.HasMany(s => s.Enrollments)
            .WithOne(e => e.Student)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);  // Prevent cascade delete
        // Why Restrict? If a student is deleted, their enrollment history
        // should be preserved for audit purposes.
    }
}