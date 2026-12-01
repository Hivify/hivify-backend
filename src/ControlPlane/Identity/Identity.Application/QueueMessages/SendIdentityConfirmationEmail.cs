namespace Identity.Application.QueueMessages;

public sealed record SendIdentityConfirmationEmail(
    string Email,
    string ConfirmationLink);
