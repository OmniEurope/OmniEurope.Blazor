using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using LyraEuropa.Blazor.Localization;
using LyraEuropa.Blazor.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Validates the model of the enclosing form with its DataAnnotations, like Blazor's
/// <see cref="DataAnnotationsValidator"/>, but writes the messages of the standard attributes in the
/// library's cultures instead of the framework's English. A model shared with an API keeps its
/// attributes untouched: the message is chosen from the attribute type, never parsed from text.
/// </summary>
/// <remarks>
/// An attribute with its own <c>ErrorMessage</c> keeps it, looked up first in <see cref="Localizer"/>
/// when one is given (so a bare resource key is translated). An attribute with an
/// <c>ErrorMessageResourceType</c> is already localized by DataAnnotations and passes through. An
/// attribute written outside DataAnnotations keeps the message its own code answers with, looked up the
/// same way; one that answers none gets the package's "invalid" message, or, when it derives from one of
/// the standard attributes, the package's message of that attribute.
/// Field names come from <see cref="DisplayAttribute"/> or <see cref="DisplayNameAttribute"/>, then the
/// property name, each looked up in <see cref="Localizer"/>. A <see cref="ValidationAttribute"/> on
/// the model type itself (a <see cref="CustomValidationAttribute"/> comparing two dates, say) and the
/// <see cref="IValidatableObject"/> results are added on the members they name, or on the model when
/// they name none, with their own message, looked up first in <see cref="Localizer"/> like a custom
/// <c>ErrorMessage</c>.
/// </remarks>
public sealed class LyraDataAnnotationsValidator : ComponentBase, IDisposable
{
    private ValidationMessageStore? _messages;
    private EditContext? _subscribed;

    [Inject]
    private IStringLocalizer<AppStrings> Strings { get; set; } = default!;

    [CascadingParameter]
    private EditContext? CurrentEditContext { get; set; }

    /// <summary>Host resources used for field names and for custom messages written as resource keys.</summary>
    [Parameter]
    public IStringLocalizer? Localizer { get; set; }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> outside an <see cref="EditForm"/>; otherwise follows
    /// the form's edit context, validating the whole model on submit and each field as it changes.
    /// </summary>
    protected override void OnParametersSet()
    {
        if (CurrentEditContext is null)
        {
            throw new InvalidOperationException($"{nameof(LyraDataAnnotationsValidator)} must be placed inside an EditForm.");
        }

        if (ReferenceEquals(_subscribed, CurrentEditContext))
        {
            return;
        }

        Unsubscribe();
        _subscribed = CurrentEditContext;
        _messages = new ValidationMessageStore(CurrentEditContext);
        CurrentEditContext.OnValidationRequested += OnValidationRequested;
        CurrentEditContext.OnFieldChanged += OnFieldChanged;
    }

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs args)
    {
        if (_subscribed is null || _messages is null)
        {
            return;
        }

        var model = _subscribed.Model;
        _messages.Clear();
        foreach (var property in ValidatedProperties(model.GetType()))
        {
            AddPropertyErrors(model, property);
        }

        AddModelErrors(model);
        if (model is IValidatableObject validatable)
        {
            // ValidationResult.Success is null: a model may return it among its results, as Validator allows.
            foreach (var result in validatable.Validate(new ValidationContext(model)).Where(result => result is not null))
            {
                // A message written as a resource key of the host is translated, as an attribute's is.
                var message = result.ErrorMessage ?? string.Empty;
                AddResult(model, result, (message.Length == 0 ? null : Lookup(message)) ?? message);
            }
        }

        _subscribed.NotifyValidationStateChanged();
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        if (_subscribed is null || _messages is null)
        {
            return;
        }

        var field = args.FieldIdentifier;
        var property = field.Model.GetType().GetProperty(field.FieldName, BindingFlags.Public | BindingFlags.Instance);
        _messages.Clear(field);
        if (property is not null)
        {
            AddPropertyErrors(field.Model, property);
        }

        _subscribed.NotifyValidationStateChanged();
    }

    private void AddPropertyErrors(object model, PropertyInfo property)
    {
        var attributes = property.GetCustomAttributes<ValidationAttribute>(inherit: true).ToArray();
        if (attributes.Length == 0 || _messages is null)
        {
            return;
        }

        var value = property.GetValue(model);
        var displayName = FieldName(property);
        var context = new ValidationContext(model) { MemberName = property.Name, DisplayName = displayName };
        var field = new FieldIdentifier(model, property.Name);

        // Same order as System.ComponentModel.DataAnnotations.Validator: a failed Required is the only
        // message of its field, the other rules are not evaluated on a missing value.
        var required = attributes.OfType<RequiredAttribute>().FirstOrDefault();
        if (required is not null)
        {
            // A rule that passes answers ValidationResult.Success, which is null.
            var requiredResult = required.GetValidationResult(value, context);
            if (requiredResult is not null)
            {
                _messages.Add(field, Message(required, requiredResult, displayName, property.Name, model));
                return;
            }
        }

        foreach (var attribute in attributes.Where(attribute => attribute is not RequiredAttribute))
        {
            var result = attribute.GetValidationResult(value, context);
            if (result is null)
            {
                continue;
            }

            _messages.Add(field, Message(attribute, result, displayName, property.Name, model));
        }
    }

    /// <summary>The rules carried by the model type rather than by one of its properties.</summary>
    private void AddModelErrors(object model)
    {
        var context = new ValidationContext(model);
        foreach (var attribute in model.GetType().GetCustomAttributes<ValidationAttribute>(inherit: true))
        {
            var result = attribute.GetValidationResult(model, context);
            if (result is null)
            {
                continue;
            }

            // A custom message may be a resource key of the host; otherwise the rule's own text.
            var message = attribute.ErrorMessageResourceType is null && HasCustomMessage(attribute)
                ? Lookup(attribute.ErrorMessage!) ?? result.ErrorMessage
                : result.ErrorMessage;
            // GetValidationResult fills an empty message with the rule's own: the text is never null.
            AddResult(model, result, message!);
        }
    }

    private void AddResult(object model, ValidationResult result, string message)
    {
        var members = result.MemberNames.Any() ? result.MemberNames : [string.Empty];
        foreach (var member in members)
        {
            _messages!.Add(new FieldIdentifier(model, member), message);
        }
    }

    private string Message(ValidationAttribute attribute, ValidationResult result, string displayName, string property, object model)
    {
        if (attribute.ErrorMessageResourceType is not null)
        {
            return result.ErrorMessage!;
        }

        if (HasCustomMessage(attribute))
        {
            return Lookup(attribute.ErrorMessage!) ?? result.ErrorMessage!;
        }

        if (AnswersItsOwnText(attribute, result.ErrorMessage!, displayName, property))
        {
            return Lookup(result.ErrorMessage!) ?? result.ErrorMessage!;
        }

        return PackageMessage(attribute, displayName, model);
    }

    /// <summary>The message the package writes for a standard rule, "invalid" for a rule it has none for.</summary>
    private string PackageMessage(ValidationAttribute attribute, string displayName, object model) =>
        attribute switch
        {
            RequiredAttribute => Strings["DataAnnotationsRequired", displayName],
            StringLengthAttribute length when length.MinimumLength > 0 =>
                Counted("DataAnnotationsStringLength", displayName, length.MinimumLength, length.MaximumLength),
            StringLengthAttribute length => Counted("DataAnnotationsMaxLength", displayName, length.MaximumLength),
            MaxLengthAttribute length => Counted("DataAnnotationsMaxLength", displayName, length.Length),
            MinLengthAttribute length => Counted("DataAnnotationsMinLength", displayName, length.Length),
            RangeAttribute range => Strings["DataAnnotationsRange", displayName, Format(range.Minimum), Format(range.Maximum)],
            EmailAddressAttribute => Strings["DataAnnotationsEmail", displayName],
            UrlAttribute => Strings["DataAnnotationsUrl", displayName],
            CompareAttribute compare => Strings["DataAnnotationsCompare", displayName, OtherFieldName(model, compare)],
            RegularExpressionAttribute => Strings["DataAnnotationsPattern", displayName],
            _ => Strings["DataAnnotationsInvalid", displayName],
        };

    // An attribute of the application (or of another library) keeps the message it answers with, one built on a
    // framework rule (EvenRange : RangeAttribute) included. A default nobody chose is not its own: the framework's
    // for any rule, the one DataAnnotations fills in for a rule that answers without any, or, unless the attribute
    // formats its messages itself, that of the framework rule it derives from. The package's message replaces those.
    private static bool AnswersItsOwnText(ValidationAttribute attribute, string message, string displayName, string property)
    {
        if (attribute is CustomValidationAttribute custom)
        {
            // A copy that validated nothing yet: the attribute itself formats the message its method last returned.
            return message != new CustomValidationAttribute(custom.ValidatorType, custom.Method).FormatErrorMessage(displayName);
        }

        var framework = typeof(ValidationAttribute).Assembly;
        if (attribute.GetType().Assembly == framework || IsDefaultMessage(new UnwrittenRuleAttribute(), message, displayName, property))
        {
            return false;
        }

        var rule = attribute.GetType();
        while (rule.Assembly != framework)
        {
            rule = rule.BaseType!;
        }

        // Which class the messages are formatted by: the attribute's own code, or the framework's.
        Func<string, string> format = attribute.FormatErrorMessage;
        return rule == typeof(ValidationAttribute)
            || format.Method.DeclaringType!.Assembly != framework
            || !IsDefaultMessage(attribute, message, displayName, property);
    }

    // The default of a rule for this field: with its displayed name, with the name of the property (a rule answering
    // FormatErrorMessage(context.MemberName)), or not filled in at all (a rule answering ErrorMessageString).
    private static bool IsDefaultMessage(ValidationAttribute rule, string message, string displayName, string property) =>
        message == rule.FormatErrorMessage(displayName)
        || message == rule.FormatErrorMessage(property)
        || message == rule.FormatErrorMessage("{0}");

    // A rule with nothing of its own: its message is the framework's default, in the culture of the moment.
    [AttributeUsage(AttributeTargets.Property)]
    private sealed class UnwrittenRuleAttribute : ValidationAttribute;

    // The DataType-based attributes (e-mail, URL, phone, credit card) fill ErrorMessage with their own
    // English default in their constructor, so a non-empty ErrorMessage alone does not mean the model
    // chose a message: it is custom only when it differs from that default.
    private static readonly Dictionary<Type, string?> DefaultMessages = new()
    {
        [typeof(EmailAddressAttribute)] = new EmailAddressAttribute().ErrorMessage,
        [typeof(UrlAttribute)] = new UrlAttribute().ErrorMessage,
        [typeof(PhoneAttribute)] = new PhoneAttribute().ErrorMessage,
        [typeof(CreditCardAttribute)] = new CreditCardAttribute().ErrorMessage,
    };

    private static bool HasCustomMessage(ValidationAttribute attribute) =>
        !string.IsNullOrEmpty(attribute.ErrorMessage)
        && !(DefaultMessages.TryGetValue(attribute.GetType(), out var defaultMessage)
             && string.Equals(defaultMessage, attribute.ErrorMessage, StringComparison.Ordinal));

    private string FieldName(PropertyInfo property)
    {
        var name = property.GetCustomAttribute<DisplayAttribute>()?.GetName()
                   ?? property.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName
                   ?? property.Name;
        return Lookup(name) ?? name;
    }

    private string OtherFieldName(object model, CompareAttribute compare)
    {
        var other = model.GetType().GetProperty(compare.OtherProperty, BindingFlags.Public | BindingFlags.Instance);
        return other is null ? compare.OtherProperty : FieldName(other);
    }

    private string? Lookup(string key)
    {
        if (Localizer is null)
        {
            return null;
        }

        var localized = Localizer[key];
        return localized.ResourceNotFound ? null : localized.Value;
    }

    private static string Format(object? value) =>
        // The bounds of a RangeAttribute are numbers or the texts of its constructor, never null.
        Convert.ToString(value, CultureInfo.CurrentCulture)!;

    /// <summary>A package message whose wording follows a length: "1 character", "2 characters".</summary>
    private string Counted(string name, params object[] arguments) => PluralMessage.Localize(Strings, name, arguments);

    private static IEnumerable<PropertyInfo> ValidatedProperties(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0 && property.GetMethod is not null);

    private void Unsubscribe()
    {
        if (_subscribed is null)
        {
            return;
        }

        _subscribed.OnValidationRequested -= OnValidationRequested;
        _subscribed.OnFieldChanged -= OnFieldChanged;
        _messages!.Clear();
        _subscribed = null;
    }

    /// <summary>Stops following the edit context and clears the messages this validator added to it.</summary>
    public void Dispose() => Unsubscribe();
}
