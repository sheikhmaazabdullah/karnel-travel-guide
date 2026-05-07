using System;
using System.Net.Mail;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using KarnelTravelGuide.Models;

namespace KarnelTravelGuide.Services
{
  public class EmailService
  {
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
      _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
      if (string.IsNullOrEmpty(toEmail))
      {
        _logger.LogError("Recipient email address is null or empty.");
        throw new ArgumentNullException(nameof(toEmail), "Recipient email address cannot be null or empty.");
      }

      var smtpHost = _configuration["EmailSettings:SmtpServer"];
      var smtpPortString = _configuration["EmailSettings:SmtpPort"];
      var smtpUsername = _configuration["EmailSettings:Username"];
      var smtpPassword = _configuration["EmailSettings:Password"];
      var fromEmail = _configuration["EmailSettings:SenderEmail"];
      var fromName = _configuration["EmailSettings:SenderName"] ?? "KarnelTravelGuide";

      if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(smtpUsername) ||
          string.IsNullOrEmpty(smtpPassword) || string.IsNullOrEmpty(fromEmail) ||
          string.IsNullOrEmpty(smtpPortString))
      {
        _logger.LogError("SMTP configuration is missing in appsettings.json.");
        throw new InvalidOperationException("SMTP configuration is missing in appsettings.json.");
      }

      if (!int.TryParse(smtpPortString, out int smtpPort))
      {
        _logger.LogError("Invalid SMTP port configuration: {SmtpPortString}", smtpPortString);
        throw new InvalidOperationException("Invalid SMTP port configuration in appsettings.json.");
      }

      using var client = new SmtpClient(smtpHost, smtpPort)
      {
        Credentials = new NetworkCredential(smtpUsername, smtpPassword),
        EnableSsl = true
      };

      var mailMessage = new MailMessage
      {
        From = new MailAddress(fromEmail, fromName),
        Subject = subject,
        Body = body,
        IsBodyHtml = true
      };
      mailMessage.To.Add(toEmail);

      try
      {
        await client.SendMailAsync(mailMessage);
        _logger.LogInformation("Email sent successfully to {ToEmail}", toEmail);
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to send email to {ToEmail}", toEmail);
        throw;
      }
    }

    public async Task SendPendingApprovalEmailAsync(string toEmail, string firstName)
    {
      var subject = "KarnelTravelGuide - Registration Pending Approval";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Welcome to KarnelTravelGuide, {firstName}!</h2>
                    <p>Thank you for registering with KarnelTravelGuide. Your account is currently pending approval by our admin team. We will review your details and notify you once your account is activated.</p>
                    <p>Typically, this process takes 1-2 business days. You will receive a confirmation email once your account is approved.</p>
                    <p>If you have any questions, please contact our support team at <a href='mailto:karneltravelguides@gmail.com'>karneltravelguides@gmail.com</a>.</p>
                    <p>Best regards,<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }

    public async Task SendApprovalConfirmationEmailAsync(string toEmail, string firstName)
    {
      var subject = "KarnelTravelGuide - Account Approved";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Congratulations, {firstName}!</h2>
                    <p>Your KarnelTravelGuide account has been approved! You can now log in and start exploring our platform.</p>
                    <p>Visit <a href='https://karneltravelguide.com/Identity/Account/Login'>karneltravelguide.com/Identity/Account/Login</a> to access your account.</p>
                    <p>If you need assistance, please reach out to our support team at <a href='mailto:karneltravelguides@gmail.com'>karneltravelguides@gmail.com</a>.</p>
                    <p>Welcome aboard!<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }

    public async Task SendTransportationBookingConfirmationAsync(string toEmail, TransportationBooking booking)
    {
      var serviceName = booking.TransportationService?.Name ?? "Unknown Service";
      var totalCost = booking.TotalCost.HasValue ? booking.TotalCost.Value.ToString("C") : "Not specified";
      var subject = "KarnelTravelGuide - Transportation Booking Confirmed";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Transportation Booking Confirmed</h2>
                    <p>Dear Customer,</p>
                    <p>Your transportation booking with {serviceName} has been confirmed.</p>
                    <p><strong>Details:</strong></p>
                    <ul>
                        <li><strong>Service:</strong> {serviceName}</li>
                        <li><strong>Start Point:</strong> {booking.StartPoint}</li>
                        <li><strong>End Point:</strong> {booking.EndPoint}</li>
                        <li><strong>Total Cost:</strong> {totalCost}</li>
                    </ul>
                    <p>Thank you for choosing KarnelTravelGuide!</p>
                    <p>Best regards,<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }

    public async Task SendHotelBookingConfirmationAsync(string toEmail, HotelBooking booking)
    {
      var hotelName = booking.Hotel?.Name ?? "Unknown Hotel";
      var totalCost = booking.TotalCost.ToString("C");
      var subject = "KarnelTravelGuide - Hotel Booking Confirmed";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Hotel Booking Confirmed</h2>
                    <p>Dear Customer,</p>
                    <p>Your booking at {hotelName} has been confirmed.</p>
                    <p><strong>Details:</strong></p>
                    <ul>
                        <li><strong>Check-In:</strong> {booking.CheckInDate.ToString("d")}</li>
                        <li><strong>Check-Out:</strong> {booking.CheckOutDate.ToString("d")}</li>
                        <li><strong>Total Cost:</strong> {totalCost}</li>
                    </ul>
                    <p>Thank you for choosing KarnelTravelGuide!</p>
                    <p>Best regards,<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }

    public async Task SendRestaurantBookingConfirmationAsync(string toEmail, RestaurantBooking booking)
    {
      var restaurantName = booking.Restaurant?.Name ?? "Unknown Restaurant";
      var totalCost = booking.TotalCost.ToString("C");
      var subject = "KarnelTravelGuide - Restaurant Booking Confirmed";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Restaurant Booking Confirmed</h2>
                    <p>Dear Customer,</p>
                    <p>Your booking at {restaurantName} has been confirmed.</p>
                    <p><strong>Details:</strong></p>
                    <ul>
                        <li><strong>Reservation Date:</strong> {booking.ReservationDate.ToString("d")}</li>
                        <li><strong>Number of Guests:</strong> {booking.NumberOfGuests}</li>
                        <li><strong>Total Cost:</strong> {totalCost}</li>
                    </ul>
                    <p>Thank you for choosing KarnelTravelGuide!</p>
                    <p>Best regards,<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }

    public async Task SendResortBookingConfirmationAsync(string toEmail, ResortBooking booking)
    {
      var resortName = booking.Resort?.Name ?? "Unknown Resort";
      var totalCost = booking.TotalCost.ToString("C");
      var subject = "KarnelTravelGuide - Resort Booking Confirmed";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Resort Booking Confirmed</h2>
                    <p>Dear Customer,</p>
                    <p>Your booking at {resortName} has been confirmed.</p>
                    <p><strong>Details:</strong></p>
                    <ul>
                        <li><strong>Check-In:</strong> {booking.CheckInDate.ToString("d")}</li>
                        <li><strong>Check-Out:</strong> {booking.CheckOutDate.ToString("d")}</li>
                        <li><strong>Total Cost:</strong> {totalCost}</li>
                    </ul>
                    <p>Thank you for choosing KarnelTravelGuide!</p>
                    <p>Best regards,<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }

    public async Task SendPackageBookingConfirmationAsync(string toEmail, Booking booking)
    {
      var packageName = booking.Package?.Name ?? "Unknown Package";
      var totalCost = booking.TotalCost.ToString("C");
      var subject = "KarnelTravelGuide - Package Booking Confirmed";
      var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color: #333;'>
                    <h2>Package Booking Confirmed</h2>
                    <p>Dear Customer,</p>
                    <p>Your booking for the package {packageName} has been confirmed.</p>
                    <p><strong>Details:</strong></p>
                    <ul>
                        <li><strong>Check-In:</strong> {(booking.CheckInDate.HasValue ? booking.CheckInDate.Value.ToString("d") : "N/A")}</li>
                        <li><strong>Check-Out:</strong> {(booking.CheckOutDate.HasValue ? booking.CheckOutDate.Value.ToString("d") : "N/A")}</li>
                        <li><strong>Total Cost:</strong> {totalCost}</li>
                    </ul>
                    <p>Thank you for choosing KarnelTravelGuide!</p>
                    <p>Best regards,<br/>The KarnelTravelGuide Team</p>
                </body>
                </html>";
      await SendEmailAsync(toEmail, subject, body);
    }
  }
}
