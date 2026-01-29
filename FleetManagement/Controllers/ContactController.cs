using FleetManagement.Data;
using FleetManagement.Models;
using FleetManagement.Models.Identity;
using FleetManagement.Models.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetManagement.Controllers
{
    public class ContactController : Controller
    {
        private readonly FleetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ContactController(FleetDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public IActionResult contact()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitContact(string fullName, string email, string subject, string message)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
                {
                    return Json(new { success = false, message = "Please fill in all required fields." });
                }

                // Save contact message with LOCAL time, not UTC
                var contactMessage = new ContactMessage
                {
                    FullName = fullName,
                    Email = email,
                    Subject = subject ?? "General Inquiry",
                    Message = message,
                    CreatedOn = DateTime.Now, // Changed from DateTime.UtcNow to DateTime.Now for local time
                    IsRead = false
                };

                _context.ContactMessages.Add(contactMessage);
                await _context.SaveChangesAsync();

                // Create notifications for all managers with MessageId embedded
                var managers = await _userManager.GetUsersInRoleAsync("Manager");
                
                foreach (var manager in managers)
                {
                    var notification = new Notification
                    {
                        UserId = manager.Id,
                        Message = $"MSGID:{contactMessage.MessageId}|New contact message from {fullName}: {subject ?? "General Inquiry"}",
                        IsRead = false,
                        CreatedOn = DateTime.Now // Changed from DateTime.UtcNow to DateTime.Now for local time
                    };
                    _context.Notifications.Add(notification);
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Thank you for contacting us! We'll get back to you soon." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred. Please try again later." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetContactMessageByNotification(int notificationId)
        {
            try
            {
                var notification = await _context.Notifications.FindAsync(notificationId);
                
                if (notification == null)
                {
                    return NotFound();
                }

                // Extract MessageId from notification message
                // Format: "MSGID:{MessageId}|New contact message from {name}: {subject}"
                var messageParts = notification.Message.Split('|');
                if (messageParts.Length < 2)
                {
                    return NotFound();
                }

                var msgIdPart = messageParts[0].Replace("MSGID:", "");
                if (!int.TryParse(msgIdPart, out int messageId))
                {
                    return NotFound();
                }

                var contactMessage = await _context.ContactMessages
                    .FirstOrDefaultAsync(cm => cm.MessageId == messageId);

                if (contactMessage == null)
                {
                    return NotFound();
                }

                return Json(new
                {
                    messageId = contactMessage.MessageId,
                    fullName = contactMessage.FullName,
                    email = contactMessage.Email,
                    subject = contactMessage.Subject,
                    message = contactMessage.Message,
                    createdOn = contactMessage.CreatedOn, // This will now be in local time
                    isRead = contactMessage.IsRead
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "An error occurred while fetching the contact message." });
            }
        }
    }
}
