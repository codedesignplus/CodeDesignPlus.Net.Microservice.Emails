using CodeDesignPlus.Net.AI.Abstractions;
using CodeDesignPlus.Net.AI.Abstractions.Models;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.GenerateHtmlWithAI;

/// <summary>
/// Asks the model for the HTML. Whatever goes wrong, the user gets back the HTML they had and a clear message; the detail
/// stays in the log.
/// </summary>
public partial class GenerateHtmlWithAICommandHandler(
    IAIService aiService,
    ILogger<GenerateHtmlWithAICommandHandler> logger
) : ICommandHandler<GenerateHtmlWithAICommand, GenerateHtmlWithAIResult>
{
    private const string AgentName = "EmailDesigner";

    public async ValueTask<GenerateHtmlWithAIResult> Handle(GenerateHtmlWithAICommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var context = BuildContext(request);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.User, context)
        };

        try
        {
            var response = await aiService.ChatAsync(AgentName, messages, cancellationToken);

            if (!response.Success)
            {
                logger.LogWarning("AI generation failed: {Error}", response.Error);
                return Failed(request);
            }

            var html = ExtractHtml(response.Content);

            if (!IsComplete(html))
            {
                logger.LogWarning("The AI answer has no complete HTML: {Length} characters, {CompletionTokens} completion tokens", html.Length, response.CompletionTokens);
                return Failed(request);
            }

            return new GenerateHtmlWithAIResult(html, "Template actualizado exitosamente.", true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error during AI HTML generation");
            return Failed(request);
        }
    }

    private static GenerateHtmlWithAIResult Failed(GenerateHtmlWithAICommand request)
    {
        var message = Errors.TemplateHtmlNotGenerated.GetMessage();

        return new GenerateHtmlWithAIResult(request.CurrentHtml, message, false, message);
    }

    /// <summary>
    /// A model that runs out of tokens answers nothing, or a document cut in the middle.
    /// </summary>
    private static bool IsComplete(string html)
    {
        if (!Tag().IsMatch(html))
        {
            return false;
        }

        return !html.Contains("<html", StringComparison.OrdinalIgnoreCase) || html.Contains("</html>", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex("<[a-z][^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Tag();

    private static string BuildContext(GenerateHtmlWithAICommand request)
    {
        var variablesList = request.Variables.Count > 0
            ? string.Join(", ", request.Variables.Select(v => $"{{{{{v}}}}}"))
            : "ninguna";

        return $"""
            HTML actual del template:
            ```html
            {request.CurrentHtml}
            ```

            Variables disponibles para usar en el template: {variablesList}

            Imágenes disponibles:
            {BuildImages(request.Images)}

            Instrucción del usuario: {request.Prompt}

            Responde SOLO con el HTML completo del template actualizado. No incluyas explicaciones ni markdown, solo el HTML puro.
            """;
    }

    private static string BuildImages(List<TemplateImageDto>? images)
    {
        if (images is null || images.Count == 0)
        {
            return "ninguna";
        }

        return string.Join("\n", images.Select(BuildImage));
    }

    private static string BuildImage(TemplateImageDto image)
    {
        var parts = new List<string> { $"- {SingleLine(image.Name)}", $"src: {image.Source}" };

        if (!string.IsNullOrEmpty(image.Link))
        {
            parts.Add($"enlace: {image.Link}");
        }

        if (image.Width is not null)
        {
            parts.Add($"ancho: {image.Width}px");
        }

        if (!string.IsNullOrWhiteSpace(image.Description))
        {
            parts.Add($"descripción: {SingleLine(image.Description)}");
        }

        return string.Join(" | ", parts);
    }

    private static string SingleLine(string text) => text.ReplaceLineEndings(" ").Trim();

    private static string ExtractHtml(string content)
    {
        var html = content.Trim();

        if (html.StartsWith("```html", StringComparison.OrdinalIgnoreCase))
            html = html[7..];
        else if (html.StartsWith("```"))
            html = html[3..];

        if (html.EndsWith("```"))
            html = html[..^3];

        return html.Trim();
    }
}
