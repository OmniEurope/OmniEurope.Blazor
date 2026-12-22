using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Forms;

/// <summary>A new password and its criteria, with a button that waits until all of them are met.</summary>
public partial class PasswordStrengthExample
{
    /// <summary>The fewest characters; zero drops the criterion.</summary>
    [Parameter]
    public int MinimumLength { get; set; } = 8;

    /// <summary>Asks for an uppercase letter.</summary>
    [Parameter]
    public bool RequireUppercase { get; set; } = true;

    /// <summary>Asks for a lowercase letter.</summary>
    [Parameter]
    public bool RequireLowercase { get; set; } = true;

    /// <summary>Asks for a digit.</summary>
    [Parameter]
    public bool RequireDigit { get; set; } = true;

    /// <summary>Asks for a character that is neither a letter nor a digit.</summary>
    [Parameter]
    public bool RequireNonAlphanumeric { get; set; } = true;

    private string Password { get; set; } = string.Empty;

    private bool Satisfied { get; set; }
}
