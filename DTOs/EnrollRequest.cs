using System.ComponentModel.DataAnnotations;

namespace TmsApi.DTOs
{
    public class EnrollRequest
    {
        [Required]
        public int StudentId { get; set; }
    }
}