using BuildingBlocks.ApplicationPorts.EmailSender;
using Microsoft.Extensions.Options;
using Resend;

namespace BuildingBlocks.Infrastructure.EmailSender;

public sealed class ResendEmailSender(
    IResend resend,
    IOptions<ResendOptions> options) : IEmailSender
{
    public async Task SendAsync(
        SentEmailMessage message,
        CancellationToken cancellationToken = default)
    {
        var from = options.Value.FromEmail;
        if (string.IsNullOrEmpty(from))
        {
            throw new InvalidOperationException(
                "Resend:FromEmail is not configured.");
        }

        var email = new Resend.EmailMessage
        {
            From = from,
            Subject = message.Subject,
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody
        };

        email.To.Add(message.To);

        await resend.EmailSendAsync(email);
    }


}