using System.Text;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.GraphClient;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Services;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Options;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.SendMail;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.EmailSender;

public class EmailSender(IGraphClient graphClient, IOptions<EmailOptions> options, ILogger<EmailSender> logger) : IEmailSender
{
    public async Task<EmailResponse> SendEmail(EmailMessage emailMessage, CancellationToken cancellationToken)
    {
        var body = Encoding.UTF8.GetString(Convert.FromBase64String(emailMessage.Body));

        var message = new Message()
        {
            Subject = emailMessage.Subject,
            Body = new ItemBody
            {
                ContentType = emailMessage.IsHtml ? BodyType.Html : BodyType.Text,
                Content =  Encoding.UTF8.GetString(Convert.FromBase64String(emailMessage.Body))
            },
            ToRecipients = BuildRecipients(emailMessage.To),
            CcRecipients = BuildRecipients(emailMessage.Cc),
            BccRecipients = BuildRecipients(emailMessage.Bcc),
            Attachments = BuildAttachments(emailMessage.Attachments)
        };

        if (!string.IsNullOrEmpty(emailMessage.From))
        {
            message.From = new Recipient
            {
                EmailAddress = new EmailAddress
                {
                    Address = emailMessage.From,
                    Name = emailMessage.Alias
                }
            };
        }

        var request = new SendMailPostRequestBody
        {
            Message = message,
            SaveToSentItems = true
        };

        try
        {
            await graphClient.Client.Users[options.Value.UserIdWithLicense].SendMail.PostAsync(request, cancellationToken: cancellationToken);

        }
        catch (Microsoft.Graph.Models.ODataErrors.ODataError ex)
        {
            logger.LogError(
                ex, 
                "Failed to send email via Graph API using account {UserId}. Error code: {GraphErrorCode} - Message: {GraphErrorMessage}", 
                options.Value.UserIdWithLicense, 
                ex.Error?.Code,
                ex.Error?.Message
            );

            return EmailResponse.Failure(ex.Error?.Message, ex.Error?.Code);
        }

        return EmailResponse.Success("202");
    }

    private static List<Recipient>? BuildRecipients(List<string>? emails)
    {
        if (emails == null || emails.Count == 0)
            return [];

        return [.. emails.Select(email => new Recipient
        {
            EmailAddress = new EmailAddress { Address = email }
        })];
    }

    private static List<Microsoft.Graph.Models.Attachment>? BuildAttachments(List<Domain.Models.Attachment>? attachments)
    {
        if (attachments == null || attachments.Count == 0)
            return [];

        return [.. attachments.Select(attachment => new FileAttachment
        {
            Name = attachment.Name,
            // Una imagen incrustada necesita su tipo real para que el cliente la pinte en el cuerpo.
            ContentType = attachment.IsInline ? attachment.ContentType : "application/octet-stream",
            IsInline = attachment.IsInline,
            ContentId = attachment.ContentId,
            ContentBytes = attachment.Content,
            Size = attachment.Content.Length
        }).Cast<Microsoft.Graph.Models.Attachment>()];
    }

    public string BuildBody(string template, Dictionary<string, string> values)
    {
        if (string.IsNullOrEmpty(template))
            throw new ArgumentNullException(nameof(template));

        if (values == null || values.Count == 0)
            return template;

        var templateDecode = Encoding.UTF8.GetString(Convert.FromBase64String(template));

        foreach (var kvp in values)
        {
            templateDecode = templateDecode.Replace($"{{{{{kvp.Key}}}}}", kvp.Value);
        }

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(templateDecode));
    }

    public string BuildSubject(string subject, Dictionary<string, string> values)
    {
        if (string.IsNullOrEmpty(subject))
            throw new ArgumentNullException(nameof(subject));

        if (values == null || values.Count == 0)
            return subject;

        foreach (var kvp in values)
        {
            subject = subject.Replace($"{{{{{kvp.Key}}}}}", kvp.Value);
        }

        return subject;
    }
}