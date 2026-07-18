using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TmsApi.Models
{
    public class Enrollment
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int StudentId { get; set; }
        
        [Required]
        public int CourseId { get; set; }
        
        public DateTime EnrollmentDate { get; set; }
        
        [MaxLength(20)]
        public string Status { get; set; } = "Active";
        
        [ForeignKey(nameof(StudentId))]
        public Student? Student { get; set; }
        
        [ForeignKey(nameof(CourseId))]
        public Course? Course { get; set; }
    }
}