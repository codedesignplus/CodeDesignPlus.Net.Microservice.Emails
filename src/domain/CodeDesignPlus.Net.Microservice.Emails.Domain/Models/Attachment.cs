using System;

namespace CodeDesignPlus.Net.Microservice.Emails.Domain.Models;

/// <summary>
/// A file that travels with an email, attached to it or shown inside its body.
/// </summary>
public class Attachment
{
    public string Name { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public byte[] Content { get; private set; } = [];

    public long Size { get; private set; }

    /// <summary>
    /// Whether the body shows the file instead of listing it as an attachment.
    /// </summary>
    public bool IsInline { get; private set; }

    /// <summary>
    /// The identifier the body refers to the file with (<c>cid:{ContentId}</c>). <see langword="null"/> when it is not inline.
    /// </summary>
    public string? ContentId { get; private set; }

    private Attachment(string name, string contentType, byte[] content)
    {
        Name = name;
        Content = content;
        Size = content.Length;
        ContentType = contentType;
    }

    public static Attachment Create(string name, string contentType, byte[] content)
    {
        return new Attachment(name, contentType, content);
    }

    /// <summary>
    /// Creates a file that the body of the email shows as <c>cid:{id}</c>.
    /// </summary>
    /// <param name="name">The name of the file.</param>
    /// <param name="contentType">The MIME type of the file.</param>
    /// <param name="content">The content of the file.</param>
    /// <param name="id">The identifier of the file in the file storage.</param>
    /// <returns>The inline file.</returns>
    public static Attachment CreateInline(string name, string contentType, byte[] content, Guid id)
    {
        return new Attachment(name, contentType, content)
        {
            IsInline = true,
            ContentId = id.ToString()
        };
    }
}
