using CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.GenerateHtmlWithAI;

/// <summary>
/// Asks an AI model to write or change the HTML of a template.
/// </summary>
/// <param name="Prompt">What to change or write, in natural language. <example>Agrega un botón verde que diga «Pagar en línea» debajo del valor de la cuota.</example></param>
/// <param name="CurrentHtml">The HTML the template has now. Empty to start from scratch. <example>&lt;p&gt;Hola {{display_name}}, tu cuota de {{month}} por {{amount}} vence el {{due_date}}.&lt;/p&gt;</example></param>
/// <param name="Variables">The variables the HTML may use, without the braces. <example>["display_name","month","amount","due_date"]</example></param>
/// <param name="Images">The images the HTML may use besides the ones it already has. Optional.</param>
[DtoGenerator]
public record GenerateHtmlWithAICommand(string Prompt, string CurrentHtml, List<string> Variables, List<TemplateImageDto>? Images) : ICommand<GenerateHtmlWithAIResult>;

public class Validator : AbstractValidator<GenerateHtmlWithAICommand>
{
    /// <summary>
    /// What fits in one request to the model: far above a real template, and a limit to what a request can cost.
    /// </summary>
    private const int MaxHtmlLength = 100_000;
    private const int MaxPromptLength = 4_000;
    private const int MaxImages = 50;

    public Validator()
    {
        RuleFor(x => x.Prompt).NotEmpty().MaximumLength(MaxPromptLength);
        RuleFor(x => x.CurrentHtml).NotNull().MaximumLength(MaxHtmlLength);
        RuleFor(x => x.Variables).NotNull();
        RuleFor(x => x.Images!.Count).LessThanOrEqualTo(MaxImages).OverridePropertyName(nameof(GenerateHtmlWithAICommand.Images)).When(x => x.Images is not null);
        RuleForEach(x => x.Images).NotNull().SetValidator(new TemplateImageValidator());
    }
}

/// <summary>
/// What the model may receive as an image: only addresses an email can show and open.
/// </summary>
public class TemplateImageValidator : AbstractValidator<TemplateImageDto>
{
    /// <summary>
    /// The longest name a file can have: an uploaded image goes with the name of its file.
    /// </summary>
    private const int MaxFileNameLength = 255;
    private const int MaxAddressLength = 2_048;

    /// <summary>
    /// The width of an email: beyond it the clients cut the image or scroll sideways.
    /// </summary>
    private const int MaxWidth = 600;

    private const string ContentIdPrefix = "cid:";

    public TemplateImageValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(MaxFileNameLength);
        RuleFor(x => x.Source).NotEmpty().MaximumLength(MaxAddressLength).Must(source => IsHttps(source) || IsContentId(source)).WithErrorCode(Errors.TemplateImageSourceIsInvalid.Code);
        RuleFor(x => x.Link).MaximumLength(MaxAddressLength).Must(link => IsHttps(link) || IsMailTo(link) || IsVariable(link)).WithErrorCode(Errors.TemplateImageLinkIsInvalid.Code).When(x => !string.IsNullOrEmpty(x.Link));
        RuleFor(x => x.Width).InclusiveBetween(1, MaxWidth);
        RuleFor(x => x.Description).MaximumLength(FieldLength.Description);
    }

    private static bool IsHttps(string? address) => IsClean(address) && Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static bool IsMailTo(string? address) => IsClean(address) && Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeMailto;

    private static bool IsVariable(string? address) => address is not null && address.Length > 4 && address.StartsWith("{{", StringComparison.Ordinal) && address.EndsWith("}}", StringComparison.Ordinal) && !address[2..^2].AsSpan().ContainsAny('{', '}');

    /// <summary>
    /// The email is matched with its attachment by this exact text, so the identifier has a single way of being written.
    /// </summary>
    private static bool IsContentId(string? source) => source is not null && source.StartsWith(ContentIdPrefix, StringComparison.Ordinal) && Guid.TryParseExact(source[ContentIdPrefix.Length..], "D", out var id) && source[ContentIdPrefix.Length..] == id.ToString();

    /// <summary>
    /// Without blanks or characters that would close the attribute the address goes in.
    /// </summary>
    private static bool IsClean(string? address) => address is not null && !address.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) || character is '"' or '<' or '>');
}

/// <summary>
/// The HTML the AI model wrote. The template is not saved: the client saves it when the user accepts it.
/// </summary>
/// <param name="Html">The new HTML, or the current one when the generation failed.</param>
/// <param name="Message">A message for the user about the result.</param>
/// <param name="Success">Whether the model returned a new HTML.</param>
/// <param name="Error">What to tell the user when the generation failed.</param>
public record GenerateHtmlWithAIResult(string Html, string Message, bool Success, string? Error = null)
{
    /// <summary>
    /// The new HTML, or the current one when the generation failed.
    /// </summary>
    /// <example>&lt;p&gt;Hola {{display_name}}, tu cuota de {{month}} por {{amount}} vence el {{due_date}}.&lt;/p&gt;&lt;p&gt;&lt;a href="https://kappali.com/pagos" style="background:#16a34a;color:#ffffff;padding:12px 24px;border-radius:6px;text-decoration:none;"&gt;Pagar en línea&lt;/a&gt;&lt;/p&gt;</example>
    public string Html { get; init; } = Html;

    /// <summary>
    /// A message for the user about the result.
    /// </summary>
    /// <example>Template actualizado exitosamente.</example>
    public string Message { get; init; } = Message;

    /// <summary>
    /// Whether the model returned a new HTML.
    /// </summary>
    /// <example>true</example>
    public bool Success { get; init; } = Success;

    /// <summary>
    /// What to tell the user when the generation failed; the detail stays in the log. <c>null</c> when it succeeded.
    /// </summary>
    public string? Error { get; init; } = Error;
}
