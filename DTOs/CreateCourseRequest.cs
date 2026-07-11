using System.ComponentModel.DataAnnotations;

namespace TmsApi.DTOs
{
    public class CreateCourseRequest
    {
        [Required(ErrorMessage = "Title is required")]
        [MaxLength(100)]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        [Required(ErrorMessage = "Course code is required")]
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;
        
        [Range(1, 100)]
        public int MaxCapacity { get; set; }
    }
}