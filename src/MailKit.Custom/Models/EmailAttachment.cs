namespace MailKit.Custom.Models
{
    /// <summary>A file attached to a message.</summary>
    public sealed record EmailAttachment
    {
        /// <summary>File name shown to the recipient.</summary>
        public required string FileName { get; init; }

        /// <summary>File content.</summary>
        public required ReadOnlyMemory<byte> Content { get; init; }

        /// <summary>MIME type. <c>application/octet-stream</c> is used when missing or not valid.</summary>
        public string? ContentType { get; init; }
    }
}

