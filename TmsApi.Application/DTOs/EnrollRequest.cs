using System.ComponentModel.DataAnnotations;

namespace TmsApi.Application.DTOs
{
    public class EnrollRequest
    {
        [Required]
        public int StudentId { get; set; }
    }
}