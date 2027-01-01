using LyraEuropa.Blazor.Localization;
using LyraEuropa.Blazor.Resources;
using Microsoft.Extensions.Logging.Abstractions;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The base of the package's form controls: Blazor's <see cref="InputBase{TValue}"/> (binding, edit
/// context, validation classes) with the <see cref="Id"/>, <see cref="Class"/>, preset, attribute guard
/// and localized texts of <see cref="LyraComponentBase"/>, under the same rules.
/// </summary>
/// <typeparam name="TValue">The type of the bound value.</typeparam>
public abstract class LyraInputBase<TValue> : InputBase<TValue>, ILyraPresetTarget
{
    [Inject]
    private IStringLocalizer<AppStrings> StringLocalizer { get; set; } = default!;

    [Inject]
    private IServiceProvider PresetServices { get; set; } = default!;

    /// <inheritdoc cref="LyraComponentBase.Clock"/>
    private protected TimeProvider Clock => PackageServices.Clock(PresetServices);

    /// <inheritdoc cref="LyraComponentBase.Log"/>
    private protected ILogger Log => PresetServices.GetService(typeof(ILoggerFactory)) is ILoggerFactory factory
        ? factory.CreateLogger(GetType())
        : NullLogger.Instance;

    /// <summary>
    /// Sets <see cref="InputBase{TValue}.CurrentValue"/> and returns the task of the host's <c>ValueChanged</c> handler,
    /// which <see cref="InputBase{TValue}"/> neither waits for nor reads: an exception of that handler is otherwise lost.
    /// </summary>
    private protected Task SetCurrentValueAsync(TValue value)
    {
        var handled = Task.CompletedTask;
        var host = ValueChanged;
        ValueChanged = new EventCallback<TValue>(null, (Func<TValue, Task>)(next => handled = host.InvokeAsync(next)));
        try
        {
            CurrentValue = value;
        }
        finally
        {
            ValueChanged = host;
        }

        return handled;
    }

    /// <inheritdoc cref="LyraComponentBase.PresetName"/>
    [Parameter]
    public string? PresetName { get; set; }

    /// <summary>The id of the focusable control, which a label's <c>for</c> points at.</summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>CSS classes added to the control's outermost element, after its own.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// The height of a one-line field, matched to the button of the same size so that a toolbar mixing
    /// them lines up: <see cref="LyraControlSize.Small"/> is the control height
    /// less 0.5rem with the small text, <see cref="LyraControlSize.Large"/> the control height plus
    /// 0.5rem with the large text. Null or <see cref="LyraControlSize.Medium"/> keeps the control height.
    /// Honoured by the one-line fields: <see cref="LyraTextBox"/>, <see cref="LyraPassword"/>,
    /// <see cref="LyraNumeric{TValue}"/>, <see cref="LyraDropDown{TValue}"/>, the date and time pickers and
    /// <see cref="LyraAutocomplete{TItem}"/>; the other controls ignore it.
    /// </summary>
    [Parameter]
    public LyraControlSize? Size { get; set; }

    /// <summary>The class of <see cref="Size"/> on the field element, or null at the control height.</summary>
    private protected string? SizeClass => Size switch
    {
        LyraControlSize.Small => "lyra-input--small",
        LyraControlSize.Large => "lyra-input--large",
        _ => null
    };

    /// <summary>What an enclosing <see cref="LyraFormField"/> cascades: the id its label names and the label's id.</summary>
    [CascadingParameter]
    private LyraFormFieldLabel? EnclosingFormFieldLabel { get; set; }

    /// <summary>
    /// The id of the label of the enclosing <see cref="LyraFormField"/> when that label names this control
    /// (its <c>For</c> is <see cref="Id"/>), else null. A control that a <c>label for</c> cannot name
    /// writes it as <c>aria-labelledby</c> when it has no label of its own.
    /// </summary>
    private protected string? FormFieldLabelId => LyraFormFieldLabel.For(EnclosingFormFieldLabel, Id);

    /// <summary>The enclosing <see cref="LyraFormField"/>, told whether the bound property is required.</summary>
    [CascadingParameter]
    private FormFieldRequirement? EnclosingRequirement { get; set; }

    private Expression? _namedExpression;
    private string? _expressionName;

    /// <summary>
    /// The <c>name</c> of the input, under which the browser keeps the history of the values typed in it:
    /// the name Blazor gives the field in a statically rendered form, which its model binding
    /// reads back; in an interactive one, where Blazor writes none, <see cref="Id"/> when it is set, else the
    /// type of the bound model followed by the member path (<c>ProjectFormModel.Name</c> for
    /// <c>@bind-Value="_model.Name"</c> on a <c>ProjectFormModel _model</c>), so that two forms whose models
    /// both have a <c>Name</c> keep two histories. It is written before the additional
    /// attributes, so a <c>name</c> given by the caller wins.
    /// </summary>
    private protected string? FieldName
    {
        get
        {
            if (!string.IsNullOrEmpty(NameAttributeValue))
            {
                return NameAttributeValue;
            }

            if (!string.IsNullOrEmpty(Id))
            {
                return Id;
            }

            if (!ReferenceEquals(_namedExpression, ValueExpression))
            {
                _namedExpression = ValueExpression;
                // Never null once rendered: InputBase refuses parameters without a ValueExpression.
                _expressionName = MemberPath(ValueExpression!.Body);
            }

            return _expressionName;
        }
    }

    /// <summary>
    /// The history name of a chain of members read from a captured value: the type of the first member read
    /// (the model), then the members read from it, dotted (<c>ProjectFormModel.Name</c> for <c>_model.Name</c>).
    /// A single member is named after the type that declares it (<c>ProjectPage.Title</c> for <c>Title</c>).
    /// Null when the chain holds anything else than members.
    /// </summary>
    /// <param name="expression">The body of the value expression.</param>
    internal static string? MemberPath(Expression? expression)
    {
        while (expression is UnaryExpression { NodeType: ExpressionType.Convert } convert)
        {
            expression = convert.Operand;
        }

        var members = new List<MemberExpression>();
        while (expression is MemberExpression member)
        {
            members.Add(member);
            expression = member.Expression;
        }

        if (members.Count == 0 || expression is not (null or ConstantExpression))
        {
            return null;
        }

        members.Reverse();
        var root = members[0].Member;
        var names = new List<string>(members.Count + 1);
        if (members.Count == 1)
        {
            names.Add(TypeName(root.DeclaringType));
            names.Add(root.Name);
        }
        else
        {
            names.Add(TypeName(members[0].Type));
            names.AddRange(members.Skip(1).Select(member => member.Member.Name));
        }

        return string.Join('.', names);
    }

    /// <summary>The name of a type without the arity of a generic one (<c>List</c> for <c>List`1</c>).</summary>
    private static string TypeName(Type? type)
    {
        var name = type?.Name ?? "Field";
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? name : name[..tick];
    }

    /// <summary><c>"true"</c> while the edit context holds a message for the bound field, else null.</summary>
    protected string? AriaInvalid => EditContext is not null && EditContext.GetValidationMessages(FieldIdentifier).Any()
        ? "true"
        : null;

    /// <inheritdoc cref="LyraComponentBase.SetParametersAsync(ParameterView)"/>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        LyraPresetRegistry.ApplyFrom(PresetServices, this, parameters);
        return base.SetParametersAsync(parameters);
    }

    /// <summary>Refuses the additional attributes the CSP contract forbids.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        CspAttributeGuard.EnsureSafe(AdditionalAttributes, GetType());
        // The field shows the required mark of a property marked [Required]. InputBase
        // demands a value expression, so the bound field is always known here.
        EnclosingRequirement?.Report(this, Id, FieldIdentifier);
    }

    /// <summary>Withdraws this control's answer from the enclosing <see cref="LyraFormField"/>.</summary>
    /// <param name="disposing">Whether the call comes from <c>Dispose</c>.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            EnclosingRequirement?.Withdraw(this);
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// The control's classes, then the validation classes of the edit context, then <see cref="Class"/>:
    /// for a control whose outermost element is the input itself.
    /// </summary>
    /// <param name="values">The control's own classes.</param>
    protected string InputCss(params string?[] values) =>
        CssClassBuilder.Combine(values.Append(SizeClass).Append(CssClass).Append(Class));

    /// <summary>
    /// The control's classes, then the validation classes of the edit context, without
    /// <see cref="Class"/>: for the input of a control drawn inside a wrapper, which takes
    /// <see cref="Class"/> through <see cref="WrapperCss"/>.
    /// </summary>
    /// <param name="values">The input's own classes.</param>
    protected string InnerInputCss(params string?[] values) =>
        CssClassBuilder.Combine(values.Append(SizeClass).Append(CssClass));

    /// <summary>The wrapper's classes followed by <see cref="Class"/>: the outermost element of a wrapped control.</summary>
    /// <param name="values">The wrapper's own classes.</param>
    protected string WrapperCss(params string?[] values) =>
        CssClassBuilder.Combine(values.Append(Class));

    /// <inheritdoc cref="LyraComponentBase.Localize(string, object[])"/>
    protected string Localize(string name, params object[] arguments) =>
        PluralMessage.Localize(StringLocalizer, name, arguments);

    /// <inheritdoc cref="LyraComponentBase.LocalizeOr(string?, string)"/>
    protected string LocalizeOr(string? value, string key) => PluralMessage.LocalizeOr(StringLocalizer, value, key);
}
