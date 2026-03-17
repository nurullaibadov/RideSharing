using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RideSharing.Application.Interfaces;

namespace RideSharing.Infrastructure.Services.Email;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendEmailVerificationAsync(string email, string name, string token, Guid userId)
    {
        var baseUrl = _config["App:FrontendUrl"] ?? "http://localhost:3000";
        var link = $"{baseUrl}/verify-email?token={token}&userId={userId}";
        var body = GetEmailTemplate("Verify Your Email", name,
            $"Thank you for registering! Please verify your email address by clicking the button below.",
            link, "Verify Email",
            "This link will expire in 24 hours. If you didn't create an account, please ignore this email.");
        await SendAsync(email, "Verify Your Email - RideShare", body);
    }

    public async Task SendPasswordResetAsync(string email, string name, string token)
    {
        var baseUrl = _config["App:FrontendUrl"] ?? "http://localhost:3000";
        var link = $"{baseUrl}/reset-password?token={token}&email={email}";
        var body = GetEmailTemplate("Reset Your Password", name,
            "We received a request to reset your password. Click the button below to create a new password.",
            link, "Reset Password",
            "This link will expire in 2 hours. If you didn't request a password reset, please ignore this email and your password will remain unchanged.");
        await SendAsync(email, "Password Reset - RideShare", body);
    }

    public async Task SendWelcomeEmailAsync(string email, string name)
    {
        var body = GetEmailTemplate("Welcome to RideShare!", name,
            "We're thrilled to have you on board! You can now book rides, track your driver in real-time, and enjoy seamless transportation.",
            null, null,
            "If you have any questions, feel free to contact our support team.");
        await SendAsync(email, "Welcome to RideShare!", body);
    }

    public async Task SendRideConfirmationAsync(string email, string name, string trackingCode, string pickup, string dropoff)
    {
        var body = GetEmailTemplate("Ride Confirmed!", name,
            $"Your ride has been successfully booked!<br><br><strong>Tracking Code:</strong> {trackingCode}<br><strong>Pickup:</strong> {pickup}<br><strong>Dropoff:</strong> {dropoff}",
            null, null, "Your driver will be notified. You can track your ride in the app.");
        await SendAsync(email, $"Ride Confirmed - #{trackingCode}", body);
    }

    public async Task SendRideCompletedAsync(string email, string name, decimal fare, string trackingCode)
    {
        var body = GetEmailTemplate("Ride Completed!", name,
            $"Your ride has been completed successfully!<br><br><strong>Tracking Code:</strong> {trackingCode}<br><strong>Total Fare:</strong> ${fare:F2}",
            null, null, "Thank you for using RideShare. Please rate your experience in the app.");
        await SendAsync(email, $"Ride Completed - ${fare:F2}", body);
    }

    public async Task SendDriverApprovedAsync(string email, string name)
    {
        var body = GetEmailTemplate("Your Driver Account is Approved!", name,
            "Congratulations! Your driver account has been approved. You can now start accepting ride requests.",
            null, null, "Go online in the app to start receiving ride requests.");
        await SendAsync(email, "Driver Account Approved - RideShare", body);
    }

    public async Task SendDriverRejectedAsync(string email, string name, string reason)
    {
        var body = GetEmailTemplate("Driver Application Update", name,
            $"We regret to inform you that your driver application has not been approved at this time.<br><br><strong>Reason:</strong> {reason}",
            null, null, "If you believe this is a mistake or want to provide additional documentation, please contact our support team.");
        await SendAsync(email, "Driver Application Status - RideShare", body);
    }

    public async Task SendGenericEmailAsync(string to, string subject, string body) =>
        await SendAsync(to, subject, body);

    private async Task SendAsync(string to, string subject, string htmlBody)
    {
        try
        {
            var smtpHost = _config["Smtp:Host"]!;
            var smtpPort = int.Parse(_config["Smtp:Port"] ?? "587");
            var smtpUser = _config["Smtp:Username"]!;
            var smtpPass = _config["Smtp:Password"]!;
            var fromEmail = _config["Smtp:FromEmail"] ?? smtpUser;
            var fromName = _config["Smtp:FromName"] ?? "RideShare";

            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                Credentials = new NetworkCredential(smtpUser, smtpPass),
                EnableSsl = bool.Parse(_config["Smtp:EnableSsl"] ?? "true")
            };

            var message = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(to);

            await client.SendMailAsync(message);
            _logger.LogInformation("Email sent to {Email} | Subject: {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Email}", to);
        }
    }

    private static string GetEmailTemplate(string title, string name, string content, string? actionUrl, string? actionText, string footer)
    {
        var button = actionUrl != null && actionText != null
            ? $@"<div style='text-align:center;margin:32px 0'>
                    <a href='{actionUrl}' style='background:#2563EB;color:#fff;text-decoration:none;padding:14px 32px;border-radius:8px;font-size:16px;font-weight:600;display:inline-block'>{actionText}</a>
                 </div>"
            : "";

        return $@"<!DOCTYPE html>
<html>
<head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'></head>
<body style='margin:0;padding:0;background:#f3f4f6;font-family:Arial,sans-serif'>
  <div style='max-width:600px;margin:40px auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 4px 6px rgba(0,0,0,0.1)'>
    <div style='background:linear-gradient(135deg,#1e3a8a,#2563EB);padding:40px;text-align:center'>
      <h1 style='color:#fff;margin:0;font-size:28px;font-weight:700'>🚗 RideShare</h1>
      <p style='color:#bfdbfe;margin:8px 0 0'>Your trusted ride partner</p>
    </div>
    <div style='padding:40px'>
      <h2 style='color:#1e293b;margin:0 0 16px;font-size:24px'>{title}</h2>
      <p style='color:#374151;font-size:16px'>Hi {name},</p>
      <p style='color:#374151;font-size:16px;line-height:1.6'>{content}</p>
      {button}
      <p style='color:#6b7280;font-size:14px;margin-top:32px;padding-top:24px;border-top:1px solid #e5e7eb'>{footer}</p>
    </div>
    <div style='background:#f9fafb;padding:24px;text-align:center;border-top:1px solid #e5e7eb'>
      <p style='color:#9ca3af;font-size:12px;margin:0'>© {DateTime.UtcNow.Year} RideShare. All rights reserved.</p>
      <p style='color:#9ca3af;font-size:12px;margin:4px 0 0'>This is an automated email, please do not reply directly.</p>
    </div>
  </div>
</body>
</html>";
    }
}
