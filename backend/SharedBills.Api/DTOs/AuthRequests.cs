using System.ComponentModel.DataAnnotations;

namespace SharedBills.Api.DTOs;

public class PasswordRequest
{
    [Required, MaxLength(200)]
    public string Password { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required, MaxLength(200)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string NewPassword { get; set; } = string.Empty;
}

public class ResetConfirmRequest
{
    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string NewPassword { get; set; } = string.Empty;
}
