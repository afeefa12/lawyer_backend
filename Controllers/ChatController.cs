using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR; // Add this using directive
using Microsoft.EntityFrameworkCore;
using projectNew.Dto;
using projectNew.Dto.Chat;
using projectNew.Infrastructure.Data;
using projectNew.Infrastructure.Hubs;
using projectNew.Models;
using projectNew.Service.NotificationService;
using System.Security.Claims;

namespace projectNew.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly IHubContext<ChatHub> _hubContext;

        public ChatController(ApplicationDbContext context, INotificationService notificationService, IHubContext<ChatHub> hubContext)
        {
            _context = context;
            _notificationService = notificationService;
            _hubContext = hubContext;
        }

        // POST: api/Chat/send
        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageDto dto)
        {
            try
            {
                var senderIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(senderIdClaim) || !int.TryParse(senderIdClaim, out int senderId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                var chat = new Chat
                {
                    SenderId = senderId,
                    ReceiverId = dto.ReceiverId,
                    Message = dto.Message,
                    SentAt = DateTime.UtcNow,
                    IsRead = false
                };

                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();

                // Get sender details for notification
                string senderName = "User";
                string senderRole = "Client";
                
                var user = await _context.Users.FindAsync(senderId);
                var lawyer = await _context.Lawyers.FindAsync(senderId);
                
                if (user != null)
                {
                    senderName = user.Username;
                    senderRole = user.Role.ToString();
                }
                else if (lawyer != null)
                {
                    senderName = lawyer.Username;
                    senderRole = "Lawyer";
                }

                // Create notification for the receiver
                string notificationMessage = $"New message from {senderName}: {dto.Message}";
                await _notificationService.CreateNotificationAsync(
                    dto.ReceiverId, 
                    "MessageReceived", 
                    notificationMessage, 
                    chat.Id, 
                    "Chat"
                );

                // Also send real-time notification via SignalR
                await _hubContext.Clients.Group(dto.ReceiverId.ToString()).SendAsync("ReceiveNotification", new
                {
                    type = "MessageReceived",
                    message = notificationMessage,
                    relatedId = chat.Id,
                    relatedType = "Chat",
                    createdAt = DateTime.UtcNow
                });

                return Ok(new ApiResponse<object>(new { id = chat.Id }, "Message sent successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error sending message: {ex.Message}", "500"));
            }
        }

        // GET: api/Chat/history/{receiverId}
        [HttpGet("history/{receiverId}")]
        public async Task<IActionResult> GetChatHistory(int receiverId)
        {
            try
            {
                var senderIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(senderIdClaim) || !int.TryParse(senderIdClaim, out int senderId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                var messages = await _context.Chats
                    .Where(c => (c.SenderId == senderId && c.ReceiverId == receiverId) ||
                               (c.SenderId == receiverId && c.ReceiverId == senderId))
                    .OrderBy(c => c.SentAt)
                    .Select(c => new
                    {
                        id = c.Id,
                        senderId = c.SenderId,
                        receiverId = c.ReceiverId,
                        message = c.Message,
                        sentAt = c.SentAt,
                        isRead = c.IsRead
                    })
                    .ToListAsync();

                // Get sender names for each message
                var senderIds = messages.Select(m => m.senderId).Distinct().ToList();
                
                // Get users and lawyers
                var users = await _context.Users
                    .Where(u => senderIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Username, Role = "Client" })
                    .ToListAsync();

                var lawyers = await _context.Lawyers
                    .Where(l => senderIds.Contains(l.Id))
                    .Select(l => new { l.Id, l.Username, Role = "Lawyer" })
                    .ToListAsync();

                var allSenders = users.Concat(lawyers).ToDictionary(x => x.Id, x => new { x.Username, x.Role });

                var messagesWithSender = messages.Select(m => new
                {
                    id = m.id,
                    senderId = m.senderId,
                    senderName = allSenders.ContainsKey(m.senderId) ? allSenders[m.senderId].Username : "Unknown",
                    senderRole = allSenders.ContainsKey(m.senderId) ? allSenders[m.senderId].Role : "Unknown",
                    receiverId = m.receiverId,
                    message = m.message,
                    sentAt = m.sentAt,
                    isRead = m.isRead
                }).ToList();

                return Ok(new ApiResponse<object>(messagesWithSender, "Chat history retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error retrieving chat history: {ex.Message}", "500"));
            }
        }

        // POST: api/Chat/room/create
        [HttpPost("room/create")]
        public async Task<IActionResult> CreateChatRoom([FromBody] CreateChatRoomDto dto)
        {
            try
            {
                var lawyerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(lawyerIdClaim) || !int.TryParse(lawyerIdClaim, out int lawyerId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                // Create chat room
                var chatRoom = new ChatRoom
                {
                    Name = dto.Name,
                    LawyerId = lawyerId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ChatRooms.Add(chatRoom);
                await _context.SaveChangesAsync();

                // Add lawyer as participant
                var lawyerParticipant = new ChatRoomParticipant
                {
                    ChatRoomId = chatRoom.Id,
                    UserId = lawyerId,
                    UserRole = "Lawyer",
                    JoinedAt = DateTime.UtcNow
                };

                _context.ChatRoomParticipants.Add(lawyerParticipant);

                // Add clients as participants
                foreach (var clientId in dto.ClientIds)
                {
                    var clientParticipant = new ChatRoomParticipant
                    {
                        ChatRoomId = chatRoom.Id,
                        UserId = clientId,
                        UserRole = "Client",
                        JoinedAt = DateTime.UtcNow
                    };

                    _context.ChatRoomParticipants.Add(clientParticipant);
                }

                await _context.SaveChangesAsync();

                return Ok(new ApiResponse<object>(new { id = chatRoom.Id }, "Chat room created successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error creating chat room: {ex.Message}", "500"));
            }
        }

        // POST: api/Chat/room/send
        [HttpPost("room/send")]
        public async Task<IActionResult> SendRoomMessage([FromBody] SendMessageDto dto)
        {
            try
            {
                var senderIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(senderIdClaim) || !int.TryParse(senderIdClaim, out int senderId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                // Check if sender is part of the chat room
                var isParticipant = await _context.ChatRoomParticipants
                    .AnyAsync(p => p.ChatRoomId == dto.ReceiverId && p.UserId == senderId);

                if (!isParticipant)
                {
                    return Unauthorized(new ApiResponse<object>(null, "You are not a participant of this chat room", "401"));
                }

                var chat = new Chat
                {
                    SenderId = senderId,
                    ReceiverId = dto.ReceiverId,
                    ChatRoomId = dto.ReceiverId, // Using ReceiverId as ChatRoomId for room messages
                    Message = dto.Message,
                    SentAt = DateTime.UtcNow,
                    IsRead = false
                };

                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();

                // Get sender details for notification
                string senderName = "User";
                string senderRole = "Client";
                
                var user = await _context.Users.FindAsync(senderId);
                var lawyer = await _context.Lawyers.FindAsync(senderId);
                
                if (user != null)
                {
                    senderName = user.Username;
                    senderRole = user.Role.ToString();
                }
                else if (lawyer != null)
                {
                    senderName = lawyer.Username;
                    senderRole = "Lawyer";
                }

                // Send real-time message via SignalR to all participants
                var participants = await _context.ChatRoomParticipants
                    .Where(p => p.ChatRoomId == dto.ReceiverId && p.UserId != senderId)
                    .ToListAsync();

                foreach (var participant in participants)
                {
                    await _hubContext.Clients.Group(participant.UserId.ToString()).SendAsync("ReceiveMessage", new
                    {
                        senderName = senderName,
                        senderRole = senderRole,
                        message = dto.Message,
                        sentAt = DateTime.UtcNow,
                        chatRoomId = dto.ReceiverId
                    });
                }

                return Ok(new ApiResponse<object>(new { id = chat.Id }, "Message sent successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error sending message: {ex.Message}", "500"));
            }
        }

        // GET: api/Chat/room/history/{roomId}
        [HttpGet("room/history/{roomId}")]
        public async Task<IActionResult> GetRoomChatHistory(int roomId)
        {
            try
            {
                var senderIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(senderIdClaim) || !int.TryParse(senderIdClaim, out int senderId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                // Check if sender is part of the chat room
                var isParticipant = await _context.ChatRoomParticipants
                    .AnyAsync(p => p.ChatRoomId == roomId && p.UserId == senderId);

                if (!isParticipant)
                {
                    return Unauthorized(new ApiResponse<object>(null, "You are not a participant of this chat room", "401"));
                }

                var messages = await _context.Chats
                    .Where(c => c.ChatRoomId == roomId)
                    .OrderBy(c => c.SentAt)
                    .Select(c => new
                    {
                        id = c.Id,
                        senderId = c.SenderId,
                        message = c.Message,
                        sentAt = c.SentAt,
                        isRead = c.IsRead
                    })
                    .ToListAsync();

                // Get sender names for each message
                var senderIds = messages.Select(m => m.senderId).Distinct().ToList();
                
                // Get users and lawyers
                var users = await _context.Users
                    .Where(u => senderIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Username, Role = "Client" })
                    .ToListAsync();

                var lawyers = await _context.Lawyers
                    .Where(l => senderIds.Contains(l.Id))
                    .Select(l => new { l.Id, l.Username, Role = "Lawyer" })
                    .ToListAsync();

                var allSenders = users.Concat(lawyers).ToDictionary(x => x.Id, x => new { x.Username, x.Role });

                var messagesWithSender = messages.Select(m => new
                {
                    id = m.id,
                    senderId = m.senderId,
                    senderName = allSenders.ContainsKey(m.senderId) ? allSenders[m.senderId].Username : "Unknown",
                    senderRole = allSenders.ContainsKey(m.senderId) ? allSenders[m.senderId].Role : "Unknown",
                    message = m.message,
                    sentAt = m.sentAt,
                    isRead = m.isRead
                }).ToList();

                return Ok(new ApiResponse<object>(messagesWithSender, "Chat room history retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error retrieving chat room history: {ex.Message}", "500"));
            }
        }

        // GET: api/Chat/rooms
        [HttpGet("rooms")]
        public async Task<IActionResult> GetChatRooms()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                // Get chat rooms where user is a participant
                var chatRooms = await _context.ChatRooms
                    .Join(_context.ChatRoomParticipants, 
                          room => room.Id, 
                          participant => participant.ChatRoomId, 
                          (room, participant) => new { room, participant })
                    .Where(x => x.participant.UserId == userId)
                    .Select(x => new
                    {
                        id = x.room.Id,
                        name = x.room.Name,
                        lawyerId = x.room.LawyerId,
                        createdAt = x.room.CreatedAt
                    })
                    .ToListAsync();

                // Get lawyer names
                var lawyerIds = chatRooms.Select(r => r.lawyerId).Distinct().ToList();
                var lawyers = await _context.Lawyers
                    .Where(l => lawyerIds.Contains(l.Id))
                    .ToDictionaryAsync(l => l.Id, l => l.Username);

                var chatRoomsWithLawyerNames = chatRooms.Select(room => new
                {
                    id = room.id,
                    name = room.name,
                    lawyerId = room.lawyerId,
                    lawyerName = lawyers.ContainsKey(room.lawyerId) ? lawyers[room.lawyerId] : "Unknown Lawyer",
                    createdAt = room.createdAt
                }).ToList();

                return Ok(new ApiResponse<object>(chatRoomsWithLawyerNames, "Chat rooms retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error retrieving chat rooms: {ex.Message}", "500"));
            }
        }
    }
}