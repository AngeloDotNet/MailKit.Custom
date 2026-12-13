namespace MailKit.Custom.Models
{
    /// <summary>An email address with an optional display name.</summary>
    public sealed record EmailAddress
    {
        /// <summary>The address, for example <c>user@example.com</c>.</summary>
        public required string Address { get; init; }

        /// <summary>Display name.</summary>
        public string? Name { get; init; }
    }
}

