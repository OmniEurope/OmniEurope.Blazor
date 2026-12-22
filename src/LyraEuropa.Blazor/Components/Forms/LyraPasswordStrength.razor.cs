namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The criteria a new password must meet, each shown as met or not while it is typed, with a bar and a
/// level (weak, fair, good, strong). It sits beside a <see cref="LyraPassword"/> bound to the same value.
/// </summary>
/// <remarks>
/// The length and the four kinds of characters are those of the <c>PasswordOptions</c> of ASP.NET Core Identity, read
/// the same way, so a host passes its server's policy: letters and digits are the ASCII ones, any other character (a
/// space, an accented letter) is non-alphanumeric, and white space alone meets no length. <c>RequiredUniqueChars</c> has
/// no criterion here: a server that asks for more than one different character can refuse a password shown as meeting
/// them all, as it does an empty or blank one when <see cref="MinimumLength"/> is 0. The server still decides: the level
/// comes from the length and the variety of the characters alone and does not detect a common or leaked password.
/// </remarks>
public partial class LyraPasswordStrength
{
    // Strong asks for more than the policy: this many characters above the minimum, itself taken as 8 at least,
    // and this many different ones, so that one repeated key is never called strong.
    private const int StrongExtraLength = 4;
    private const int StrongBaseLength = 8;
    private const int StrongDistinctCharacters = 6;

    private readonly List<(string Text, bool Met)> _criteria = [];
    private string _levelKey = "PasswordStrengthWeak";
    private LyraTone _tone;
    private double _percentage;

    /// <summary>The password as typed so far; null or empty meets no length and shows no level.</summary>
    [Parameter]
    public string? Value { get; set; }

    /// <summary>The fewest characters (UTF-16 units, as the server counts them), not all of them white space; 8 by default, 0 drops the criterion.</summary>
    [Parameter]
    public int MinimumLength { get; set; } = 8;

    /// <summary>Asks for an uppercase letter, A to Z; true by default, false drops the criterion.</summary>
    [Parameter]
    public bool RequireUppercase { get; set; } = true;

    /// <summary>Asks for a lowercase letter, a to z; true by default, false drops the criterion.</summary>
    [Parameter]
    public bool RequireLowercase { get; set; } = true;

    /// <summary>Asks for a digit, 0 to 9; true by default, false drops the criterion.</summary>
    [Parameter]
    public bool RequireDigit { get; set; } = true;

    /// <summary>Asks for a character that is neither a letter A to Z nor a digit; true by default, false drops the criterion.</summary>
    [Parameter]
    public bool RequireNonAlphanumeric { get; set; } = true;

    /// <summary>The name of the group and of the bar, written before it; the localized "Password strength" when null or blank.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Raised when <see cref="Satisfied"/> changes. A host starts from false: a value that meets every criterion from
    /// the first render raises it at once.
    /// </summary>
    [Parameter]
    public EventCallback<bool> SatisfiedChanged { get; set; }

    /// <summary>Whether <see cref="Value"/> meets every criterion asked for.</summary>
    public bool Satisfied { get; private set; }

    private bool IsEmpty => string.IsNullOrEmpty(Value);
    private string EffectiveLabel => LocalizeOr(Label, "PasswordStrengthLabel");
    private string LevelText => IsEmpty ? string.Empty : Localize(_levelKey);

    // Changes with the level or the count only, so a key that changes neither announces nothing.
    private string? Announcement => IsEmpty
        ? null
        : $"{EffectiveLabel}, {LevelText}. {Localize("PasswordStrengthStatus", _criteria.Count(criterion => criterion.Met), _criteria.Count)}";

    private string StateText(bool met) => $", {Localize(met ? "PasswordCriterionMet" : "PasswordCriterionUnmet")}";

    /// <summary>Refuses a negative <see cref="MinimumLength"/>, then reads <see cref="Value"/> against the criteria.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentOutOfRangeException.ThrowIfNegative(MinimumLength);

        var password = Value ?? string.Empty;
        // White space alone has no length, for the bar either: ASP.NET Core Identity refuses it as too short.
        var length = string.IsNullOrWhiteSpace(password) ? 0 : password.Length;
        _criteria.Clear();
        Add(MinimumLength > 0, "PasswordCriterionLength", length >= MinimumLength);
        Add(RequireUppercase, "PasswordCriterionUppercase", password.Any(char.IsAsciiLetterUpper));
        Add(RequireLowercase, "PasswordCriterionLowercase", password.Any(char.IsAsciiLetterLower));
        Add(RequireDigit, "PasswordCriterionDigit", password.Any(char.IsAsciiDigit));
        Add(RequireNonAlphanumeric, "PasswordCriterionNonAlphanumeric", password.Any(character => !char.IsAsciiLetterOrDigit(character)));
        Rate(password, length);
    }

    /// <summary>Raises <see cref="SatisfiedChanged"/> when the value starts or stops meeting every criterion.</summary>
    protected override Task OnParametersSetAsync()
    {
        var satisfied = _criteria.TrueForAll(criterion => criterion.Met);
        if (satisfied == Satisfied)
        {
            return Task.CompletedTask;
        }

        Satisfied = satisfied;
        return SatisfiedChanged.InvokeAsync(satisfied);
    }

    private void Add(bool asked, string key, bool met)
    {
        if (asked)
        {
            _criteria.Add((Localize(key, MinimumLength), met));
        }
    }

    // Good is the policy met, strong the policy met with a margin. The bar gives each criterion one share and the
    // margin a last one; the length fills its share little by little, so a policy of length alone still moves.
    private void Rate(string password, int length)
    {
        var met = _criteria.Count(criterion => criterion.Met);
        var shares = (double)met;
        if (length < MinimumLength)
        {
            shares += (double)length / MinimumLength;
        }

        if (met < _criteria.Count)
        {
            (_levelKey, _tone) = met * 2 < _criteria.Count
                ? ("PasswordStrengthWeak", LyraTone.Danger)
                : ("PasswordStrengthFair", LyraTone.Warning);
        }
        else
        {
            var strongLength = Math.Max(MinimumLength, StrongBaseLength) + StrongExtraLength;
            var margin = Math.Min(
                (double)(length - MinimumLength) / (strongLength - MinimumLength),
                (double)password.Distinct().Count() / StrongDistinctCharacters);
            shares += Math.Min(margin, 1);
            (_levelKey, _tone) = margin >= 1
                ? ("PasswordStrengthStrong", LyraTone.Success)
                : ("PasswordStrengthGood", LyraTone.Accent);
        }

        _percentage = Math.Round(shares / (_criteria.Count + 1) * 100);
    }
}
