using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using projectNew.Models;
using projectNew.Service.NotificationService;

namespace projectNew.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserNotifications(int userId, [FromQuery] bool unreadOnly = false)
        {
            try
            {
                var notifications = await _notificationService.GetUserNotificationsAsync(userId, unreadOnly);
                return Ok(new { statusCode = "200", message = "Notifications retrieved successfully", data = notifications });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { statusCode = "500", message = $"Error: {ex.Message}" });
            }
        }

        [HttpGet("user/{userId}/unread-count")]
        public async Task<IActionResult> GetUnreadCount(int userId)
        {
            try
            {
                var count = await _notificationService.GetUnreadCountAsync(userId);
                return Ok(new { statusCode = "200", message = "Unread count retrieved successfully", data = new { count } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { statusCode = "500", message = $"Error: {ex.Message}" });
            }
        }

        [HttpPatch("{notificationId}/read")]
        public async Task<IActionResult> MarkAsRead(int notificationId)
        {
            try
            {
                await _notificationService.MarkAsReadAsync(notificationId);
                return Ok(new { statusCode = "200", message = "Notification marked as read" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { statusCode = "500", message = $"Error: {ex.Message}" });
            }
        }

        [HttpPatch("user/{userId}/read-all")]
        public async Task<IActionResult> MarkAllAsRead(int userId)
        {
            try
            {
                await _notificationService.MarkAllAsReadAsync(userId);
                return Ok(new { statusCode = "200", message = "All notifications marked as read" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { statusCode = "500", message = $"Error: {ex.Message}" });
            }
        }
    }
}
