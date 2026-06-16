using System.ComponentModel.DataAnnotations;

namespace TmsApi;

public class DatabaseOptions
{
    public const string SectionName = "Database";
    
    [Required(ErrorMessage = "Database connection string is required")]
    public required string ConnectionString { get; init; }
    
    [Range(1, 300, ErrorMessage = "Timeout must be between 1 and 300 seconds")]
    public int Timeout { get; init; } = 30;
}