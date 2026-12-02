namespace BuildingBlocks.Infrastructure.EmailSender;

public sealed class ResendOptions
{
    public string ApiKey { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;
}
