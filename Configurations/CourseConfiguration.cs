using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Entities;

namespace TmsApi.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        // ===== PRIMARY KEY =====
        builder.HasKey(c => c.Id);

        // ===== PROPERTIES =====
        builder.Property(c => c.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Capacity)
            .IsRequired()
            .HasDefaultValue(30);

        // ===== INDEXES =====
        // Unique constraint on Code (natural key)
        builder.HasIndex(c => c.Code)
            .IsUnique();

        builder.HasIndex(c => c.Title);

        // ===== RELATIONSHIPS =====
        // Course has many Enrollments
        builder.HasMany(c => c.Enrollments)
            .WithOne(e => e.Course)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        // Why Restrict? If a course is deleted, the enrollment history
        // should be preserved. The business should handle this gracefully.
    }
}