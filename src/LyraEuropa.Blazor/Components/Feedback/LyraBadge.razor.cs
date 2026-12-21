namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A short label in a coloured chip: a status, a count, a tag. The text is its content; an
/// <see cref="Icon"/> may go before it, or stand alone.
/// </summary>
public partial class LyraBadge
{
    /// <summary>The text of the badge.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Icon drawn before the text, in general an <see cref="LyraIcon"/>, like the <c>Icon</c> of the other
    /// components. The badge sizes it to its own text; a size set on the icon wins. Without text, the
    /// badge is a square as tall as a text badge.
    /// </summary>
    [Parameter]
    public RenderFragment? Icon { get; set; }

    /// <summary>The colour intention of the badge; <see cref="LyraTone.Neutral"/> by default.</summary>
    [Parameter]
    public LyraTone Tone { get; set; }

    /// <summary>
    /// Painted or drawn. <see cref="LyraFill.Solid"/>, the default, writes white on a fill of its tone
    /// deep enough for white to read at 4.5:1 in every theme; <see cref="LyraFill.Tonal"/> is the lighter tinted chip;
    /// <see cref="LyraFill.Outline"/> is for a badge that has to read as a different kind of thing from
    /// the painted ones beside it, not merely as another colour.
    /// </summary>
    [Parameter]
    public LyraFill Fill { get; set; } = LyraFill.Solid;

    /// <summary>
    /// A common minimum width, so that badges of different text lengths in one column or list line up
    /// (recette R1-23): <see cref="LyraBadgeWidth.Small"/>, <see cref="LyraBadgeWidth.Medium"/> or
    /// <see cref="LyraBadgeWidth.Large"/>, the same step on every badge of the column. A longer text widens
    /// its badge, nothing is cut. <see cref="LyraBadgeWidth.Auto"/>, the default, keeps the width of the
    /// content; an icon-only badge stays a square whatever the step. Whatever the step, a badge is never
    /// narrower than it is tall: a one-character badge ("1", "F") is a square, a longer text widens it.
    /// </summary>
    [Parameter]
    public LyraBadgeWidth Width { get; set; } = LyraBadgeWidth.Auto;

    /// <summary>
    /// The size of the badge: <see cref="LyraControlSize.Small"/> is a shorter badge with smaller text,
    /// <see cref="LyraControlSize.Large"/> a taller one with larger text (a grade letter, a score),
    /// <see cref="LyraControlSize.Medium"/>, the default, the standard badge. It sets the height of the badge
    /// (the <c>--lyra-badge-height</c> property, which is also the minimum width of the badge and the side of an icon-only
    /// badge) and its font size, through the modifier class <c>lyra-badge--small</c> or
    /// <c>lyra-badge--large</c> (none for Medium). Colours, shape and width steps are unchanged.
    /// </summary>
    [Parameter]
    public LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    /// <summary>
    /// The corners of the badge, whatever its <see cref="Fill"/>: <see cref="LyraBadgeShape.Pill"/>, the
    /// default, fully rounded ends; <see cref="LyraBadgeShape.Rounded"/>, the small radius of the theme (the
    /// look before the pill); <see cref="LyraBadgeShape.Square"/>, no radius. Colours, border and height are
    /// the same in the three (recette R-3).
    /// </summary>
    [Parameter]
    public LyraBadgeShape Shape { get; set; } = LyraBadgeShape.Pill;

    /// <summary>
    /// The lettering of a <see cref="LyraFill.Solid"/> badge: <see cref="LyraBadgeInk.White"/>, the
    /// default; <see cref="LyraBadgeInk.WhiteOutlined"/>, white with a 1 px black outline, for a badge laid
    /// over a picture or a busy colour; <see cref="LyraBadgeInk.Black"/>, black letters on a fill of the
    /// tone lightened for them. No effect on the tonal and outline fills.
    /// </summary>
    [Parameter]
    public LyraBadgeInk Ink { get; set; } = LyraBadgeInk.White;

    /// <summary>
    /// Makes the badge one real <c>&lt;button type="button"&gt;</c>, called when it is activated: a count
    /// that opens the list it counts, a tag that filters. It is focusable, Enter and Space activate it, and
    /// it shows a focus ring and a light hover mark (an underline and a tint, no lift or shadow) so that it
    /// does not read as an <see cref="LyraButton"/>. Cannot be combined with <see cref="Href"/>. Without
    /// either, the badge stays a plain <c>span</c>. The content should be a short text and an icon.
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// Makes the badge one real link (<c>a</c>) to this path or address (relative, http, https, mailto or tel;
    /// any other scheme is refused), like <see cref="LyraNavTile.Href"/>. It looks and focuses like the
    /// clickable badge of <see cref="OnClick"/>. Cannot be combined with <see cref="OnClick"/>. Null or blank,
    /// the default, leaves the badge a plain <c>span</c>.
    /// </summary>
    [Parameter]
    public string? Href { get; set; }

    /// <summary>
    /// The accessible name of a clickable badge (<see cref="OnClick"/> or <see cref="Href"/>), for a badge
    /// whose text alone does not say what it does ("2" opens the list of the 2 users). Written as the
    /// <c>aria-label</c> attribute, over one passed by the host. A plain badge ignores it: its text stays its
    /// only name. Null, the default, leaves the badge named by its content.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Adds a small remove button (a close icon) at the end of the badge, to build a list of removable chips
    /// (selected destinations, filters, tags) with this component alone. Activating it, by click, Enter or
    /// Space, or pressing Delete or Backspace on it, calls <see cref="OnRemove"/>; the badge removes nothing
    /// itself. It is a real <c>&lt;button type="button"&gt;</c> with a focus ring. Only a plain badge can be
    /// removable: it cannot be combined with <see cref="OnClick"/> or <see cref="Href"/>, whose root is
    /// already a button or a link. False by default.
    /// </summary>
    [Parameter]
    public bool Removable { get; set; }

    /// <summary>Called when the remove button of a <see cref="Removable"/> badge is activated.</summary>
    [Parameter]
    public EventCallback OnRemove { get; set; }

    /// <summary>
    /// The accessible name of the remove button of a <see cref="Removable"/> badge, whole ("Remove Paris"), for
    /// a host that wants its own wording. Null, the default: <see cref="Label"/> when it is given, written in
    /// the localized "Remove {0}" form; otherwise the localized word "Remove" followed by the text of the
    /// badge (the button is named by itself and the text, through <c>aria-labelledby</c>). No effect on a badge
    /// that is not removable.
    /// </summary>
    [Parameter]
    public string? RemoveLabel { get; set; }

    private static int s_nextRemoveId;

    private readonly int _removeSerial = Interlocked.Increment(ref s_nextRemoveId);

    private string RemoveId => $"lyra-badge-remove-{_removeSerial}";

    private string TextId => $"lyra-badge-text-{_removeSerial}";

    private bool NamedWhole => !string.IsNullOrWhiteSpace(RemoveLabel) || !string.IsNullOrWhiteSpace(Label);

    private string RemoveName => !string.IsNullOrWhiteSpace(RemoveLabel) ? RemoveLabel : !string.IsNullOrWhiteSpace(Label) ? Localize("UploadRemove", Label) : Localize("BadgeRemove");

    private string? RemoveLabelledBy => NamedWhole || ChildContent is null ? null : $"{RemoveId} {TextId}";

    private async Task OnRemoveKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.Key is "Delete" or "Backspace")
        {
            await OnRemove.InvokeAsync();
        }
    }

    private string? _safeHref;

    /// <summary>Whether the badge is a button or a link instead of a plain span.</summary>
    private bool Clickable => OnClick.HasDelegate || _safeHref is not null;

    private string? AccessibleName => LyraAriaLabel.Of(Label, AdditionalAttributes);

    private string BadgeClass => Css("lyra-badge", $"lyra-badge--{Tone.ToString().ToLowerInvariant()}", $"lyra-badge--{Fill.ToString().ToLowerInvariant()}", IconOnly ? "lyra-badge--icon" : null, LeadingIcon ? "lyra-badge--leading-icon" : null, Clickable ? "lyra-badge--action" : null, Removable ? "lyra-badge--removable" : null, ShapeClass, InkClass, WidthClass, SizeClass);

    /// <summary>Checks that <see cref="Href"/> and <see cref="OnClick"/> are not both given and that the address is safe.</summary>
    /// <exception cref="ArgumentException"><see cref="Href"/> and <see cref="OnClick"/> are both given, or the badge is <see cref="Removable"/> with either.</exception>
    /// <exception cref="InvalidOperationException"><see cref="Href"/> uses a scheme that is not allowed, or is a relative address that names another host (<c>//host</c>).</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        var hasHref = !string.IsNullOrWhiteSpace(Href);
        if (Removable && (hasHref || OnClick.HasDelegate))
        {
            throw new ArgumentException("A removable LyraBadge is a plain badge: it cannot also take Href or OnClick.", nameof(Removable));
        }

        if (hasHref && OnClick.HasDelegate)
        {
            throw new ArgumentException("LyraBadge takes either Href (a link) or OnClick (a button), not both.", nameof(Href));
        }

        _safeHref = hasHref ? LyraUriPolicy.EnsureSafe(Href, nameof(Href)) : null;
    }

    /// <summary>An icon and nothing else: the badge is then a square as tall as a text badge.</summary>
    private bool IconOnly => Icon is not null && ChildContent is null;

    /// <summary>An icon before a text: the start padding then gives back the margin drawn inside the glyph's box.</summary>
    private bool LeadingIcon => Icon is not null && ChildContent is not null;

    /// <summary>
    /// The text in its own box: the box whose line gets trimmed to the height of the capitals, so that the
    /// middle of the badge is the middle of the letters (the badge itself is a flex container, which the
    /// trim does not apply to).
    /// </summary>
    private RenderFragment? TextPart => ChildContent is null ? null : builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "lyra-badge__text");
        if (Removable)
        {
            builder.AddAttribute(3, "id", TextId);
        }

        builder.AddContent(4, ChildContent);
        builder.CloseElement();
    };

    /// <summary>The pill, the default, is the base rule of the badge: only the other two shapes carry a modifier.</summary>
    private string? ShapeClass => Shape switch
    {
        LyraBadgeShape.Rounded => "lyra-badge--rounded",
        LyraBadgeShape.Square => "lyra-badge--square",
        _ => null,
    };

    private string? InkClass => Fill != LyraFill.Solid ? null : Ink switch
    {
        LyraBadgeInk.WhiteOutlined => "lyra-badge--ink-white-outlined",
        LyraBadgeInk.Black => "lyra-badge--ink-black",
        _ => null,
    };

    private string? SizeClass => Size switch
    {
        LyraControlSize.Small => "lyra-badge--small",
        LyraControlSize.Large => "lyra-badge--large",
        _ => null,
    };

    private string? WidthClass => Width == LyraBadgeWidth.Auto || IconOnly ? null : $"lyra-badge--width-{Width.ToString().ToLowerInvariant()}";
}
