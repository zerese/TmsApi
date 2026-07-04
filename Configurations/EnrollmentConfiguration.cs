using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Entities;

namespace TmsApi.Configurations;

public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        // Primary key
        builder.HasKey(e => e.Id);

        // Properties
        builder.Property(e => e.StudentId)
            .IsRequired();

        builder.Property(e => e.CourseId)
            .IsRequired();

        builder.Property(e => e.Grade)
            .HasPrecision(3, 2);

        builder.Property(e => e.EnrolledAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        // NEW: Bulk archive property (Exercise 9)
        builder.Property(e => e.IsArchived)
            .IsRequired()
            .HasDefaultValue(false);

        // NEW: Year property (Exercise 6 & 9)
        builder.Property(e => e.Year);

        // Indexes
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.CourseId);
        builder.HasIndex(e => e.IsArchived);
        builder.HasIndex(e => e.Year);

        // Unique constraint: prevent duplicate enrollments
        builder.HasIndex(e => new { e.StudentId, e.CourseId })
            .IsUnique();

        // Relationships
        builder.HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}