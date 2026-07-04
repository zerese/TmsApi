using System;

namespace TmsApi.Entities;

public class Enrollment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public decimal? Grade { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    
    // NEW: For bulk archive (Exercise 9)
    public bool IsArchived { get; set; } = false;
    
    // NEW: For academic year filtering (Exercise 6 & 9)
    public int? Year { get; set; }

    public Student Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
}