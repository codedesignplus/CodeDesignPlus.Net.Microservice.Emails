using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CodeDesignPlus.Net.AI.Abstractions;
using CodeDesignPlus.Net.AI.Abstractions.Models;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.GenerateHtmlWithAI;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;
using Microsoft.Extensions.Logging;
using Xunit;
using AppErrors = CodeDesignPlus.Net.Microservice.Emails.Application.Errors;

namespace CodeDesignPlus.Net.Microservice.Emails.Application.Test.Template;

/// <summary>
/// The model knows the images it may use, and a failed generation gives back the HTML the user had with a clear message.
/// </summary>
public class GenerateHtmlWithAITest
{
    private const string CurrentHtml = "<p>Hola {{display_name}}</p>";

    private readonly Mock<IAIService> ai = new();
    private string context = string.Empty;

    [Fact]
    public async Task Handle_Images_AreListedWithTheirExactSource()
    {
        // Arrange
        Answers("<p>Listo</p>");

        // Act
        await HandleAsync(new TemplateImageDto { Name = "Logo", Source = "https://cdn.example.com/logo.png", Link = "https://example.com", Width = 180, Description = "Para fondo\nclaro" });

        // Assert
        Assert.Contains("- Logo | src: https://cdn.example.com/logo.png | enlace: https://example.com | ancho: 180px | descripción: Para fondo claro", context, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_WithoutImages_SaysThereAreNone()
    {
        // Arrange
        Answers("<p>Listo</p>");

        // Act
        await Handler().Handle(new GenerateHtmlWithAICommand("Cambia el color", CurrentHtml, [], null), CancellationToken.None);

        // Assert
        Assert.Matches(@"Imágenes disponibles:\s+ninguna", context);
    }

    [Theory]
    [InlineData("<p>Listo</p>", "<p>Listo</p>")]
    [InlineData("```html\n<p>Listo</p>\n```", "<p>Listo</p>")]
    [InlineData("<!DOCTYPE html><html><body></body></html>", "<!DOCTYPE html><html><body></body></html>")]
    public async Task Handle_Html_IsReturnedClean(string answer, string expected)
    {
        // Arrange
        Answers(answer);

        // Act
        var result = await HandleAsync();

        // Assert
        Assert.Equal((true, expected, null), (result.Success, result.Html, result.Error));
    }

    [Theory]
    [InlineData("")]
    [InlineData("```html\n```")]
    [InlineData("No puedo ayudarte con eso.")]
    [InlineData("<!DOCTYPE html><html><body><table><tr>")]
    public async Task Handle_AnswerWithoutCompleteHtml_KeepsTheHtmlOfTheUser(string answer)
    {
        // Arrange
        Answers(answer);

        // Act
        var result = await HandleAsync();

        // Assert
        Assert.Equal(Failure, result);
    }

    [Fact]
    public async Task Handle_ProviderFails_DoesNotShowItsError()
    {
        // Arrange
        ai.Setup(x => x.ChatAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<ChatMessage>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatResponse { Content = string.Empty, Success = false, Error = "HTTP 404 (DeploymentNotFound)" });

        // Act
        var result = await HandleAsync();

        // Assert
        Assert.Equal(Failure, result);
    }

    [Fact]
    public async Task Handle_UnexpectedError_DoesNotShowTheException()
    {
        // Arrange
        ai.Setup(x => x.ChatAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<ChatMessage>>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Agent 'EmailDesigner' is not configured."));

        // Act
        var result = await HandleAsync();

        // Assert
        Assert.Equal(Failure, result);
    }

    [Theory]
    [InlineData("https://cdn.example.com/logo.png", true)]
    [InlineData("cid:0b6f5c2e-3d1a-4e8b-9f7c-2a1d4e6b8c90", true)]
    [InlineData("cid:0B6F5C2E-3D1A-4E8B-9F7C-2A1D4E6B8C90", false)]
    [InlineData("cid:0b6f5c2e3d1a4e8b9f7c2a1d4e6b8c90", false)]
    [InlineData("cid:logo", false)]
    [InlineData("http://cdn.example.com/logo.png", false)]
    [InlineData("data:image/png;base64,AAAA", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/images/logo.png", false)]
    [InlineData("https://cdn.example.com/logo.png\" onerror=\"alert(1)", false)]
    [InlineData("", false)]
    public void Validate_Source_OnlyAcceptsHttpsOrContentId(string source, bool expected)
    {
        // Act
        var result = Validate(new TemplateImageDto { Name = "Logo", Source = source });

        // Assert
        Assert.Equal(expected, result.IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("https://example.com", true)]
    [InlineData("mailto:info@example.com", true)]
    [InlineData("{{login_app}}", true)]
    [InlineData("http://example.com", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("{{}}", false)]
    public void Validate_Link_OnlyAcceptsWhatAnEmailCanOpen(string? link, bool expected)
    {
        // Act
        var result = Validate(new TemplateImageDto { Name = "Logo", Source = "https://cdn.example.com/logo.png", Link = link });

        // Assert
        Assert.Equal(expected, result.IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(600, true)]
    [InlineData(0, false)]
    [InlineData(601, false)]
    public void Validate_Width_FitsInTheEmail(int? width, bool expected)
    {
        // Act
        var result = Validate(new TemplateImageDto { Name = "Logo", Source = "https://cdn.example.com/logo.png", Width = width });

        // Assert
        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void Validate_TooManyImages_IsRejected()
    {
        // Act
        var result = Validate([.. Enumerable.Range(0, 51).Select(_ => new TemplateImageDto { Name = "Logo", Source = "https://cdn.example.com/logo.png" })]);

        // Assert
        Assert.Equal(nameof(GenerateHtmlWithAICommand.Images), Assert.Single(result.Errors).PropertyName);
    }

    [Fact]
    public void Validate_WithoutImages_IsValid()
    {
        // Act
        var result = new Validator().Validate(new GenerateHtmlWithAICommand("Crea un aviso", string.Empty, [], null));

        // Assert
        Assert.True(result.IsValid);
    }

    private static GenerateHtmlWithAIResult Failure => new(CurrentHtml, AppErrors.TemplateHtmlNotGenerated.GetMessage(), false, AppErrors.TemplateHtmlNotGenerated.GetMessage());

    private static FluentValidation.Results.ValidationResult Validate(params TemplateImageDto[] images) => new Validator().Validate(new GenerateHtmlWithAICommand("Pon el logo", CurrentHtml, [], [.. images]));

    private GenerateHtmlWithAICommandHandler Handler() => new(ai.Object, Mock.Of<ILogger<GenerateHtmlWithAICommandHandler>>());

    private Task<GenerateHtmlWithAIResult> HandleAsync(params TemplateImageDto[] images) => Handler().Handle(new GenerateHtmlWithAICommand("Pon el logo", CurrentHtml, ["display_name"], [.. images]), CancellationToken.None).AsTask();

    private void Answers(string content) => ai.Setup(x => x.ChatAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<ChatMessage>>(), It.IsAny<CancellationToken>()))
        .Callback((string _, IReadOnlyList<ChatMessage> messages, CancellationToken _) => context = messages[0].Content)
        .ReturnsAsync(new ChatResponse { Content = content, Success = true });
}
