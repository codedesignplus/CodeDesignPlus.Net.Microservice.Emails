using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using Xunit;

namespace CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Test;

/// <summary>
/// The history keeps the files of each email, and the emails stored before the inline images are still read.
/// </summary>
public class AttachmentPersistenceTest
{
    [Fact]
    public void Deserialize_InlineImage_KeepsItsContentId()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var read = BsonSerializer.Deserialize<Attachment>(Attachment.CreateInline("logo.png", "image/png", [1], id).ToBson());

        // Assert
        Assert.Equal((true, id.ToString(), "logo.png"), (read.IsInline, read.ContentId, read.Name));
    }

    [Fact]
    public void Deserialize_StoredWithoutContentId_IsRead()
    {
        // Arrange
        var document = Attachment.Create("terms.pdf", "application/pdf", [1]).ToBsonDocument();
        document.Remove(nameof(Attachment.ContentId));

        // Act
        var read = BsonSerializer.Deserialize<Attachment>(document);

        // Assert
        Assert.Equal(("terms.pdf", null), (read.Name, read.ContentId));
    }
}
