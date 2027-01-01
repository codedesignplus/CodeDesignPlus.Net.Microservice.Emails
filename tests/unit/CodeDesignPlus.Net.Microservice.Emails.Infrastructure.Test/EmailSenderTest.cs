using System.Net;
using System.Text;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Options;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.EmailSender;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.GraphClient;
using Microsoft.Graph;
using Microsoft.Kiota.Abstractions.Authentication;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Test;

/// <summary>
/// What Microsoft Graph receives for each file of an email.
/// </summary>
public class EmailSenderTest
{
    private static readonly Guid ImageId = Guid.Parse("0b6f5c2e-3d1a-4e8b-9f7c-2a1d4e6b8c90");

    [Fact]
    public async Task SendEmail_InlineImage_GoesWithItsContentIdAndType()
    {
        // Act
        var file = await SendAsync(Attachment.CreateInline("logo.png", "image/png", [1, 2, 3], ImageId));

        // Assert
        Assert.Equal((true, "0b6f5c2e-3d1a-4e8b-9f7c-2a1d4e6b8c90", "image/png"), (file.Value<bool>("isInline"), file.Value<string>("contentId"), file.Value<string>("contentType")));
    }

    [Fact]
    public async Task SendEmail_RegularAttachment_GoesAsBefore()
    {
        // Act
        var file = await SendAsync(Attachment.Create("terms.pdf", "application/pdf", [1, 2, 3]));

        // Assert
        Assert.Equal((false, null, "application/octet-stream"), (file.Value<bool>("isInline"), file.Value<string>("contentId"), file.Value<string>("contentType")));
    }

    private static async Task<JToken> SendAsync(Attachment attachment)
    {
        var handler = new CapturingHandler();
        var graph = new Mock<IGraphClient>();
        graph.SetupGet(x => x.Client).Returns(new GraphServiceClient(new HttpClient(handler), new AnonymousAuthenticationProvider(), "https://graph.test/v1.0"));

        var sender = new EmailSender(graph.Object, Microsoft.Extensions.Options.Options.Create(new EmailOptions { UserIdWithLicense = "sender" }), Mock.Of<ILogger<EmailSender>>());
        var body = Convert.ToBase64String(Encoding.UTF8.GetBytes($"<img src=\"cid:{ImageId}\">"));

        await sender.SendEmail(EmailMessage.Create("Aviso", body, ["ana@example.com"], [], [], "no-reply@example.com", "Example", [attachment], true), CancellationToken.None);

        return JObject.Parse(handler.Body!).SelectToken("$..attachments[0]")!;
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }
    }
}
