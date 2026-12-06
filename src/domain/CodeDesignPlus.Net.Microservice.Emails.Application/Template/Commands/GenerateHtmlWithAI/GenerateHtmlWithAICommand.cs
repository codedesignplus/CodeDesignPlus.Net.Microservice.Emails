namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.GenerateHtmlWithAI;

/// <summary>
/// Asks an AI model to write or change the HTML of a template.
/// </summary>
/// <param name="Prompt">What to change or write, in natural language. <example>Agrega un botón verde que diga «Pagar en línea» debajo del valor de la cuota.</example></param>
/// <param name="CurrentHtml">The HTML the template has now. Empty to start from scratch. <example>&lt;p&gt;Hola {{display_name}}, tu cuota de {{month}} por {{amount}} vence el {{due_date}}.&lt;/p&gt;</example></param>
/// <param name="Variables">The variables the HTML may use, without the braces. <example>["display_name","month","amount","due_date"]</example></param>
[DtoGenerator]
public record GenerateHtmlWithAICommand(string Prompt, string CurrentHtml, List<string> Variables) : ICommand<GenerateHtmlWithAIResult>;

/// <summary>
/// The HTML the AI model wrote. The template is not saved: the client saves it when the user accepts it.
/// </summary>
/// <param name="Html">The new HTML, or the current one when the generation failed.</param>
/// <param name="Message">A message for the user about the result.</param>
/// <param name="Success">Whether the model returned a new HTML.</param>
/// <param name="Error">Why the generation failed, when it did.</param>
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
    /// Why the generation failed. <c>null</c> when it succeeded.
    /// </summary>
    public string? Error { get; init; } = Error;
}
