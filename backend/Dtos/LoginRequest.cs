using System.ComponentModel.DataAnnotations;

namespace backend.Dtos;

public class LoginRequest
{
    [Required]
    [StringLength(50)]
    public string Login { get; init; } = "";

    [Required]
    [StringLength(128)]
    [DataType(DataType.Password)]
    public string Password { get; init; } = "";
}
