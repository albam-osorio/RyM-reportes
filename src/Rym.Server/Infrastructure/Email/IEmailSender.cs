namespace Rym.Server.Infrastructure.Email;

public interface IEmailSender
{
    Task SendPasswordResetAsync(
        string to,
        string resetUrl,
        CancellationToken cancellationToken);
}
