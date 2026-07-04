using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Entities;

namespace TmsApi.Configurations;

public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        // ===== PRIMARY KEY =====
        builder.HasKey(e => e.Id);

        // ===== PROPERTIES =====
        builder.Property(e => e.StudentId)
            .IsRequired();

        builder.Property(e => e.CourseId)
            .IsRequired();

        builder.Property(e => e.Grade)
            .HasPrecision(3, 2);  // DECIMAL(3,2) e.g., 4.00

        builder.Property(e => e.EnrolledAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        // ===== INDEXES =====
        // Index for faster joins by StudentId
        builder.HasIndex(e => e.StudentId);

        // Index for faster joins by CourseId
        builder.HasIndex(e => e.CourseId);

        // Unique constraint: Prevent duplicate enrollments
        // A student cannot enroll in the same course twice
        builder.HasIndex(e => new { e.StudentId, e.CourseId })
            .IsUnique();

        // ===== RELATIONSHIPS =====
        // Enrollment belongs to one Student
        builder.HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enrollment belongs to one Course
        builder.HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}