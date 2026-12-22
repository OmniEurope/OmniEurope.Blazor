using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Forms;

/// <summary>The Password strength page: the criteria of the policy one by one, then a policy of length alone.</summary>
public partial class PasswordStrengthPage
{
    [Inject]
    private IStringLocalizer<FormsStrings> Text { get; set; } = default!;

    private int MinimumLength { get; set; } = 8;

    private bool RequireUppercase { get; set; } = true;

    private bool RequireLowercase { get; set; } = true;

    private bool RequireDigit { get; set; } = true;

    private bool RequireNonAlphanumeric { get; set; } = true;

    private IReadOnlyList<LyraOption<int>> LengthOptions =>
    [
        new(0, Text["PasswordStrengthLengthNone"]),
        new(8, "8"),
        new(10, "10"),
        new(12, "12")
    ];
}
