namespace IskolarTunes.ViewModels;

public class SecurityInfo
{
    public string Email { get; set; } = string.Empty;
    public bool HasPassword { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public int RecoveryCodesLeft { get; set; }
    public List<string> Providers { get; set; } = new();
}

public class PasswordInput
{
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}

public class DeleteInput
{
    public string? Confirm { get; set; }
}