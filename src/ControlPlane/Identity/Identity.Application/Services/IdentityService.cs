using BuildingBlocks.ApplicationPorts.Messaging;
using BuildingBlocks.Infrastructure.Configuration;
using Identity.Application.Contracts;
using Identity.Application.DTOs;
using Identity.Application.QueueMessages;
using Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System.Text;

namespace Identity.Application.Services;

public sealed class IdentityService(
    UserManager<DotNETApplicationUser> userManager,
    SignInManager<DotNETApplicationUser> signInManager,
    IOptions<FrontendOptions> frontendOptions,
    IOutbox outbox) : IUserIdentityService
{
    private readonly UserManager<DotNETApplicationUser> _userManager = userManager;
    private readonly SignInManager<DotNETApplicationUser> _signInManager = signInManager;
    private readonly IOptions<FrontendOptions> _frontendOptions = frontendOptions;
    private readonly IOutbox _outbox = outbox;

    public async Task<RegisterUserResult> RegisterAsync(
        string email,
        string password,
        string fullName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = new DotNETApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = false
        };

        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            return new RegisterUserResult(
                user.Id,
                false,
                [.. result.Errors.Select(x => x.Description)]);
        }

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        var confirmationBaseUrl = _frontendOptions.Value.EmailConfirmationUrl;
        if (string.IsNullOrEmpty(confirmationBaseUrl))
        {
            throw new InvalidOperationException(
                "Frontend:EmailConfirmationUrl is not configured.");
        }

        var confirmationLink =
            $"{confirmationBaseUrl}?userId={user.Id}" +
            $"&token={Uri.EscapeDataString(encodedToken)}";

        await _outbox.PublishAsync(
            new SendIdentityConfirmationEmail(
                user.Email!,
                confirmationLink));

        await _outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);

        return new RegisterUserResult(
            user.Id,
            true,
            []);
    }


    public async Task<ConfirmEmailResult> ConfirmEmailAsync(
        string userId,
        string token,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!Guid.TryParse(userId, out var parsedUserId))
        {
            return new ConfirmEmailResult(
                false,
                ["Invalid user ID."]);
        }

        var user = await _userManager.FindByIdAsync(parsedUserId.ToString());

        if (user is null)
        {
            return new ConfirmEmailResult(
                false,
                ["Invalid confirmation request."]);
        }

        if (user.EmailConfirmed)
        {
            return new ConfirmEmailResult(true, []);
        }

        string decodedToken;

        try
        {
            decodedToken = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return new ConfirmEmailResult(
                false,
                ["Invalid or expired confirmation token."]);
        }

        var result = await _userManager.ConfirmEmailAsync(
            user,
            decodedToken);

        if (!result.Succeeded)
        {
            return new ConfirmEmailResult(
                false,
                result.Errors.Select(error => error.Description).ToArray());
        }

        return new ConfirmEmailResult(true, []);
    }


    public async Task<LoginUserResult> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken)
    {
        var result =
            await _signInManager.PasswordSignInAsync(
                email,
                password,
                rememberMe,
                lockoutOnFailure: true);

        return new LoginUserResult(
            result.Succeeded,
            result.IsLockedOut,
            result.RequiresTwoFactor);
    }

    public async Task LogoutAsync(
        CancellationToken cancellationToken)
    {
        await _signInManager.SignOutAsync();
    }
}