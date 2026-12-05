namespace AqLife.Shared.Options;

public sealed class GitHubOAuthOptions
{
    public required string ClientId { get; init; }
    public required string ClientSecret { get; init; }
    public required string CallbackUrl { get; init; }
    public required string FrontendCallbackUrl { get; init; }
}
