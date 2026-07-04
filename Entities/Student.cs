namespace TmsApi.Entities;

public class Student
{
    public int Id { get; set; }
    public required string RegistrationNumber { get; set; }
    public required string Name { get; set; }
    public decimal GPA { get; set; }
    public bool IsActive { get; set; } = true;
    
    // NEW: For soft delete (Exercise 9)
    public bool IsDeleted { get; set; } = false;
    
    // NEW: For concurrency (Exercise 8)
    public uint Version { get; set; }

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}