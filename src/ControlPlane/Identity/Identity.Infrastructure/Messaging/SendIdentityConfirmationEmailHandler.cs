using BuildingBlocks.ApplicationPorts.EmailSender;
using Identity.Application.QueueMessages;

namespace Identity.Infrastructure.Messaging;

public sealed class SendIdentityConfirmationEmailHandler(IEmailSender emailSender)
{
    public Task Handle(
        SendIdentityConfirmationEmail message,
        CancellationToken ct)
    {
        var email = new SentEmailMessage(
            message.Email,
            "Confirm your email",
            $"<p>Please confirm your email by clicking <a href=\"{message.ConfirmationLink}\">here</a>.</p>");

        return emailSender.SendAsync(email, ct);
    }
}
