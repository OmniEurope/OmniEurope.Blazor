using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraDataAnnotationsValidator: the package message of every rule, the messages a model chooses, the
/// rules of the model itself, and the edit context it follows, changes and leaves.
/// </summary>
public sealed class DataAnnotationsValidatorTests : LyraBunitContext
{
    public sealed class Rules
    {
        [StringLength(5)]
        public string Short { get; set; } = "trop long";

        [MaxLength(3)]
        public string Capped { get; set; } = "quatre";

        [MinLength(3)]
        public string Long { get; set; } = "ab";

        [Url]
        public string Site { get; set; } = "pas une adresse";

        [RegularExpression("^a")]
        public string Pattern { get; set; } = "b";

        [Phone]
        [DisplayName("Téléphone")]
        public string Phone { get; set; } = "abc";

        [Range(1.5, 2.5)]
        public double Ratio { get; set; } = 9;

        [Compare("Missing")]
        public string Twin { get; set; } = "x";

        [Required(ErrorMessageResourceType = typeof(Messages), ErrorMessageResourceName = nameof(Messages.NameRequired))]
        public string? FromResource { get; set; }

        [Required(ErrorMessage = "Clé absente")]
        public string? Custom { get; set; }

        [Required]
        public string Unvalidated => "lecture seule";

        public string this[int index] => index.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public string Free { get; set; } = string.Empty;

        [StringLength(10)]
        public string Fine { get; set; } = "correct";
    }

    public static class Messages
    {
        public static string NameRequired => "Message de ressource";
    }

    [ModelRule(ErrorMessageResourceType = typeof(Messages), ErrorMessageResourceName = nameof(Messages.NameRequired))]
    [ModelRule(ErrorMessage = "Règle du modèle")]
    [PassingRule]
    [NullMessageRule]
    public sealed class Whole : IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        [
            new ValidationResult("Sur deux champs", [nameof(Left), nameof(Right)]),
            new ValidationResult(null)
        ];

        public string Left { get; set; } = string.Empty;

        public string Right { get; set; } = string.Empty;
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    private sealed class ModelRuleAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value) => false;
    }

    [AttributeUsage(AttributeTargets.Class)]
    private sealed class PassingRuleAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value) => true;
    }

    [AttributeUsage(AttributeTargets.Class)]
    private sealed class NullMessageRuleAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) => new(null);
    }

    public sealed class Booking : IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
            [ValidationResult.Success!, new ValidationResult("Dates inversées"), ValidationResult.Success!];
    }

    public sealed class Own
    {
        [Even]
        public int Seats { get; set; } = 3;

        [Unwritten]
        public int Rooms { get; set; }

        [Formatted]
        public int Beds { get; set; }

        [Display(Name = "Nombre de lits"), ByMemberName]
        public int Bunks { get; set; }

        [Display(Name = "Nombre de places"), ByTemplate]
        public int Places { get; set; }

        [Display(Name = "Nombre de tables"), ByDisplayName]
        public int Tables { get; set; }

        [CustomValidation(typeof(Own), nameof(Refuse))]
        public string Code { get; set; } = "x";

        [CustomValidation(typeof(Own), nameof(RefuseWithoutMessage))]
        public string Other { get; set; } = "x";

        public static ValidationResult? Refuse(string value) => new("Code refusé : " + value);

        public static ValidationResult? RefuseWithoutMessage(string value) => new(null);
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class EvenAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
            new("Un nombre pair de places est attendu.", [validationContext.MemberName!]);
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class UnwrittenAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value) => false;
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class FormattedAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value) => false;

        public override string FormatErrorMessage(string name) => name + " : lits insuffisants";
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class ByMemberNameAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
            new(FormatErrorMessage(validationContext.MemberName!));
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class ByTemplateAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) => new(ErrorMessageString);
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class ByDisplayNameAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
            new(FormatErrorMessage(validationContext.DisplayName));
    }

    [Theory]
    [InlineData(nameof(Own.Bunks), "Le champ Nombre de lits n'est pas valide.")]
    [InlineData(nameof(Own.Places), "Le champ Nombre de places n'est pas valide.")]
    [InlineData(nameof(Own.Tables), "Le champ Nombre de tables n'est pas valide.")]
    public async Task AttributeFormattingTheFrameworkDefaultItself_GetsThePackageMessage(string property, string expected)
    {
        var model = new Own();
        var context = new EditContext(model);
        RenderValidator(context);

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(expected, Single(context, model, property));
    }

    [Fact]
    public async Task ValidatableObject_ReturningSuccess_DoesNotFailTheSubmit()
    {
        var model = new Booking();
        var context = new EditContext(model);
        RenderValidator(context);

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(["Dates inversées"], context.GetValidationMessages());
    }

    [Fact]
    public async Task AttributeOfTheApplication_KeepsItsOwnMessage_AndOneWithoutGetsThePackageMessage()
    {
        var model = new Own();
        var context = new EditContext(model);
        RenderValidator(context, new DictionaryStringLocalizer(new Dictionary<string, string> { ["Code refusé : x"] = "Ce code est refusé." }));

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Un nombre pair de places est attendu.", Single(context, model, nameof(Own.Seats)));
        Assert.Equal("Le champ Rooms n'est pas valide.", Single(context, model, nameof(Own.Rooms)));
        Assert.Equal("Beds : lits insuffisants", Single(context, model, nameof(Own.Beds)));
        Assert.Equal("Ce code est refusé.", Single(context, model, nameof(Own.Code)));
        Assert.Equal("Le champ Other n'est pas valide.", Single(context, model, nameof(Own.Other)));
    }

    public sealed class Built
    {
        [EvenRange(2, 8)]
        public int Even { get; set; } = 3;

        [EvenRange(2, 8)]
        public int Outside { get; set; } = 10;

        [Percent]
        public int Share { get; set; } = 101;

        [Display(Name = "Taux"), PercentByMemberName]
        public int Rate { get; set; } = 101;

        [Agreed]
        public string? Terms { get; set; }

        [Inherited]
        public int Level { get; set; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class EvenRangeAttribute(int minimum, int maximum) : RangeAttribute(minimum, maximum)
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
            value is int number && number % 2 != 0 ? new("Un nombre pair est attendu.") : base.IsValid(value, validationContext);
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class PercentAttribute() : RangeAttribute(0, 100);

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class PercentByMemberNameAttribute() : RangeAttribute(0, 100)
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
            new(FormatErrorMessage(validationContext.MemberName!));
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class AgreedAttribute : RequiredAttribute
    {
        public override string FormatErrorMessage(string name) => name + " : accord attendu";
    }

    private abstract class LevelRuleAttribute() : ValidationAttribute("{0} : niveau inconnu")
    {
        public override bool IsValid(object? value) => false;
    }

    [AttributeUsage(AttributeTargets.Property)]
    private sealed class InheritedAttribute : LevelRuleAttribute;

    [Theory]
    [InlineData(nameof(Built.Even), "Even number expected.")]
    [InlineData(nameof(Built.Outside), "Le champ Outside doit être compris entre 2 et 8.")]
    [InlineData(nameof(Built.Share), "Le champ Share doit être compris entre 0 et 100.")]
    [InlineData(nameof(Built.Rate), "Le champ Taux doit être compris entre 0 et 100.")]
    [InlineData(nameof(Built.Terms), "Terms : accord attendu")]
    [InlineData(nameof(Built.Level), "Level : niveau inconnu")]
    public async Task AttributeBuiltOnAnotherRule_KeepsItsOwnText_AndTheDefaultOfThatRuleGetsThePackageMessage(string property, string expected)
    {
        var model = new Built();
        var context = new EditContext(model);
        RenderValidator(context, new DictionaryStringLocalizer(new Dictionary<string, string> { ["Un nombre pair est attendu."] = "Even number expected." }));

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(expected, Single(context, model, property));
    }

    private IRenderedComponent<LyraDataAnnotationsValidator> RenderValidator(EditContext context, IStringLocalizer? localizer = null) =>
        Render<LyraDataAnnotationsValidator>(parameters => parameters
            .AddCascadingValue(context)
            .Add(validator => validator.Localizer, localizer));

    private static string Single(EditContext context, object model, string field) =>
        Assert.Single(context.GetValidationMessages(new FieldIdentifier(model, field)));

    [Fact]
    public async Task EveryRule_HasItsPackageMessage()
    {
        var model = new Rules();
        var context = new EditContext(model);
        RenderValidator(context);

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Le champ Short doit contenir au plus 5 caractères.", Single(context, model, nameof(Rules.Short)));
        Assert.Equal("Le champ Capped doit contenir au plus 3 caractères.", Single(context, model, nameof(Rules.Capped)));
        Assert.Equal("Le champ Long doit contenir au moins 3 caractères.", Single(context, model, nameof(Rules.Long)));
        Assert.Equal("Le champ Site n'est pas une adresse web valide.", Single(context, model, nameof(Rules.Site)));
        Assert.Equal("Le champ Pattern n'a pas le format attendu.", Single(context, model, nameof(Rules.Pattern)));
        Assert.Equal("Le champ Téléphone n'est pas valide.", Single(context, model, nameof(Rules.Phone)));
        Assert.Equal("Le champ Ratio doit être compris entre 1,5 et 2,5.", Single(context, model, nameof(Rules.Ratio)));
        Assert.Empty(context.GetValidationMessages(new FieldIdentifier(model, nameof(Rules.Fine))));
        // The compared property does not exist: its name is shown as written.
        Assert.Equal("Twin et Missing ne correspondent pas.", Single(context, model, nameof(Rules.Twin)));
    }

    [Fact]
    public async Task ModelMessages_FromAResourceOrAMissingKey_AreTheRulesOwnText()
    {
        var model = new Rules();
        var context = new EditContext(model);
        RenderValidator(context);

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Message de ressource", Single(context, model, nameof(Rules.FromResource)));
        Assert.Equal("Clé absente", Single(context, model, nameof(Rules.Custom)));
    }

    [Fact]
    public async Task CustomMessageKey_UnknownToTheHostLocalizer_KeepsTheRulesText()
    {
        var model = new Rules();
        var context = new EditContext(model);
        RenderValidator(context, new DictionaryStringLocalizer(new Dictionary<string, string>()));

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Clé absente", Single(context, model, nameof(Rules.Custom)));
    }

    [Fact]
    public async Task ModelRules_AndValidatableObject_ReportOnTheirMembers_OrOnTheModel()
    {
        var model = new Whole();
        var context = new EditContext(model);
        RenderValidator(context);

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Sur deux champs", Single(context, model, nameof(Whole.Left)));
        Assert.Equal("Sur deux champs", Single(context, model, nameof(Whole.Right)));
        // A rule that returns no message gets the framework's own; a validatable result without one stays empty.
        Assert.Equal(["Message de ressource", "Règle du modèle", "The field Whole is invalid.", string.Empty], context.GetValidationMessages(new FieldIdentifier(model, string.Empty)));
    }

    [Fact]
    public async Task ValidatableObjectMessage_WrittenAsAResourceKey_IsTranslatedByTheHostLocalizer()
    {
        // Like an attribute's ErrorMessage, a validatable result may carry a resource key of the host
        // (PLAN-001, G-D30-01): it is looked up, and a key the host does not know stays as written.
        var model = new Whole();
        var context = new EditContext(model);
        RenderValidator(context, new DictionaryStringLocalizer(new Dictionary<string, string> { ["Sur deux champs"] = "Gauche et droite diffèrent" }));

        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal("Gauche et droite diffèrent", Single(context, model, nameof(Whole.Left)));
        Assert.Equal("Gauche et droite diffèrent", Single(context, model, nameof(Whole.Right)));
        Assert.Contains(string.Empty, context.GetValidationMessages(new FieldIdentifier(model, string.Empty)));
    }

    [Fact]
    public async Task ChangedFieldThatIsNoProperty_ClearsItsMessagesOnly()
    {
        var model = new Rules();
        var context = new EditContext(model);
        RenderValidator(context);
        await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        context.NotifyFieldChanged(new FieldIdentifier(model, "NotAProperty"));

        Assert.NotEmpty(context.GetValidationMessages(new FieldIdentifier(model, nameof(Rules.Short))));
    }

    [Fact]
    public void OutsideAForm_TheValidatorRefusesToRender()
    {
        Assert.Throws<InvalidOperationException>(() => Render<LyraDataAnnotationsValidator>());
    }

    [Fact]
    public async Task NewEditContext_MovesTheValidatorOver_AndTheOldOneIsLeft()
    {
        var first = new Rules();
        var firstContext = new EditContext(first);
        var cascade = Render<CascadingValue<EditContext>>(parameters => parameters
            .Add(component => component.Value, firstContext)
            .AddChildContent<LyraDataAnnotationsValidator>());
        // CascadingValue takes its whole parameter set: the child content is passed again each time.
        cascade.Render(parameters => parameters.Add(component => component.Value, firstContext).AddChildContent<LyraDataAnnotationsValidator>());
        await firstContext.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.NotEmpty(firstContext.GetValidationMessages());

        var second = new Rules();
        var secondContext = new EditContext(second);
        cascade.Render(parameters => parameters.Add(component => component.Value, secondContext).AddChildContent<LyraDataAnnotationsValidator>());

        // The old context lost its messages and its validator; the new one validates.
        Assert.Empty(firstContext.GetValidationMessages());
        await firstContext.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(firstContext.GetValidationMessages());
        await secondContext.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.NotEmpty(secondContext.GetValidationMessages());
    }

    [Fact]
    public async Task ValidatorDisposedByAnEarlierHandler_IgnoresTheEventItWasStillIn()
    {
        // The edit context invokes the handlers it held when the event started: a handler that
        // disposes the validator first does not stop the validator's own handler from being called.
        var model = new Rules();
        var context = new EditContext(model);
        LyraDataAnnotationsValidator? validator = null;
        context.OnValidationRequested += (_, _) => validator!.Dispose();
        validator = RenderValidator(context).Instance;
        Assert.True(await context.ValidateAsync(Xunit.TestContext.Current.CancellationToken));

        var changed = new EditContext(new Rules());
        LyraDataAnnotationsValidator? other = null;
        changed.OnFieldChanged += (_, _) => other!.Dispose();
        other = RenderValidator(changed).Instance;
        changed.NotifyFieldChanged(new FieldIdentifier(changed.Model, nameof(Rules.Short)));

        Assert.Empty(context.GetValidationMessages());
        Assert.Empty(changed.GetValidationMessages());
        // Disposing twice, or a validator never subscribed, is harmless.
        validator.Dispose();
        new LyraDataAnnotationsValidator().Dispose();
    }
}
