using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using projectNew.Dto;
using projectNew.Dto.Admin;
using projectNew.Infrastructure.Data;
using projectNew.Models;
using projectNew.Models.Enums;
using projectNew.Service.ActivityLogService;
using System.Security.Claims;

namespace projectNew.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Add role check: [Authorize(Roles = "Admin")] when role-based auth is configured
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminController(ApplicationDbContext context, IActivityLogService activityLogService)
        {
            _context = context;
            _activityLogService = activityLogService;
        }

        // GET: api/Admin/lawyers
        [HttpGet("lawyers")]
        public async Task<IActionResult> GetAllLawyers()
        {
            try
            {
                var lawyers = await _context.Lawyers
                    .Select(l => new LawyerManagementDto
                    {
                        Id = l.Id,
                        Username = l.Username,
                        Email = l.Email,
                        PhoneNumber = l.PhoneNumber,
                        Specialization = l.Specialization,
                        ExperienceYears = l.ExperienceYears,
                        Rating = l.Rating,
                        CasesResolved = l.CasesResolved,
                        BarRegistrationNumber = l.BarRegistrationNumber,
                        IsAvailable = l.IsAvailable,
                        VerificationStatus = l.VerificationStatus,
                        TotalClients = _context.Enquiries
                            .Where(e => e.LawyerId == l.Id && e.EnquiryStatus == EnquiryStatus.Accepted)
                            .Select(e => e.ClientId)
                            .Distinct()
                            .Count(),
                        TotalConsultations = _context.Consultations
                            .Count(c => c.LawyerId == l.Id),
                        PendingRequests = _context.Enquiries
                            .Count(e => e.LawyerId == l.Id && e.EnquiryStatus == EnquiryStatus.Pending)
                    })
                    .OrderByDescending(l => l.Id)
                    .ToListAsync();

                return Ok(new ApiResponse<IEnumerable<LawyerManagementDto>>(lawyers, "Lawyers retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/lawyers/{id}
        [HttpGet("lawyers/{id}")]
        public async Task<IActionResult> GetLawyerById(int id)
        {
            try
            {
                var lawyer = await _context.Lawyers.FindAsync(id);
                if (lawyer == null)
                    return NotFound(new ApiResponse<object>(null, "Lawyer not found", "404"));

                var lawyerDto = new LawyerManagementDto
                {
                    Id = lawyer.Id,
                    Username = lawyer.Username,
                    Email = lawyer.Email,
                    PhoneNumber = lawyer.PhoneNumber,
                    Specialization = lawyer.Specialization,
                    ExperienceYears = lawyer.ExperienceYears,
                    Rating = lawyer.Rating,
                    CasesResolved = lawyer.CasesResolved,
                    BarRegistrationNumber = lawyer.BarRegistrationNumber,
                    IsAvailable = lawyer.IsAvailable,
                    VerificationStatus = lawyer.VerificationStatus,
                    TotalClients = await _context.Enquiries
                        .Where(e => e.LawyerId == id && e.EnquiryStatus == EnquiryStatus.Accepted)
                        .Select(e => e.ClientId)
                        .Distinct()
                        .CountAsync(),
                    TotalConsultations = await _context.Consultations
                        .CountAsync(c => c.LawyerId == id),
                    PendingRequests = await _context.Enquiries
                        .CountAsync(e => e.LawyerId == id && e.EnquiryStatus == EnquiryStatus.Pending)
                };

                return Ok(new ApiResponse<LawyerManagementDto>(lawyerDto, "Lawyer details retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // PUT: api/Admin/lawyers/{id}
        [HttpPut("lawyers/{id}")]
        public async Task<IActionResult> UpdateLawyer(int id, [FromBody] UpdateLawyerDto dto)
        {
            try
            {
                var lawyer = await _context.Lawyers.FindAsync(id);
                if (lawyer == null)
                    return NotFound(new ApiResponse<object>(null, "Lawyer not found", "404"));

                if (!string.IsNullOrEmpty(dto.Specialization))
                    lawyer.Specialization = dto.Specialization;
                
                if (dto.ExperienceYears.HasValue)
                    lawyer.ExperienceYears = dto.ExperienceYears;
                
                if (!string.IsNullOrEmpty(dto.PhoneNumber))
                    lawyer.PhoneNumber = dto.PhoneNumber;
                
                if (!string.IsNullOrEmpty(dto.Address))
                    lawyer.Address = dto.Address;
                
                if (dto.ConsultationFee.HasValue)
                    lawyer.ConsultationFee = dto.ConsultationFee;
                
                if (!string.IsNullOrEmpty(dto.Credentials))
                    lawyer.Credentials = dto.Credentials;
                
                if (!string.IsNullOrEmpty(dto.Languages))
                    lawyer.Languages = dto.Languages;
                
                if (dto.IsAvailable.HasValue)
                    lawyer.IsAvailable = dto.IsAvailable;

                await _context.SaveChangesAsync();
                return Ok(new ApiResponse<object>(null, "Lawyer updated successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // PATCH: api/Admin/lawyers/{id}/verification
        [HttpPatch("lawyers/{id}/verification")]
        public async Task<IActionResult> UpdateVerificationStatus(int id, [FromBody] LawyerVerificationDto dto)
        {
            try
            {
                var lawyer = await _context.Lawyers.FindAsync(id);
                if (lawyer == null)
                    return NotFound(new ApiResponse<object>(null, "Lawyer not found", "404"));

                var adminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var adminUsername = User.FindFirst(ClaimTypes.Name)?.Value;

                lawyer.VerificationStatus = dto.Status;
                
                // If approved, make lawyer available
                if (dto.Status == "Approved")
                    lawyer.IsAvailable = true;
                
                // If rejected or suspended, make lawyer unavailable
                if (dto.Status == "Rejected" || dto.Status == "Suspended")
                    lawyer.IsAvailable = false;

                await _context.SaveChangesAsync();

                // Log activity
                await _activityLogService.LogActivityAsync(new CreateActivityLogDto
                {
                    ActionType = $"Lawyer{dto.Status}",
                    Description = $"Lawyer '{lawyer.Username}' has been {dto.Status.ToLower()}",
                    PerformedByAdminId = adminId != null ? int.Parse(adminId) : null,
                    PerformedByUsername = adminUsername,
                    TargetUserId = lawyer.Id,
                    TargetUsername = lawyer.Username,
                    TargetUserRole = "Lawyer",
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });

                return Ok(new ApiResponse<object>(null, $"Lawyer {dto.Status.ToLower()} successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/lawyers/{id}/consultations
        [HttpGet("lawyers/{id}/consultations")]
        public async Task<IActionResult> GetLawyerConsultations(int id)
        {
            try
            {
                var consultations = await _context.Consultations
                    .Where(c => c.LawyerId == id)
                    .OrderByDescending(c => c.ScheduledDateTime)
                    .Select(c => new
                    {
                        id = c.Id,
                        clientId = c.ClientId,
                        clientName = _context.Users.Where(u => u.Id == c.ClientId).Select(u => u.Username).FirstOrDefault(),
                        title = c.Title,
                        scheduledDateTime = c.ScheduledDateTime,
                        status = c.Status,
                        durationMinutes = c.DurationMinutes
                    })
                    .ToListAsync();

                return Ok(new ApiResponse<object>(consultations, "Consultations retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/lawyers/{id}/enquiries
        [HttpGet("lawyers/{id}/enquiries")]
        public async Task<IActionResult> GetLawyerEnquiries(int id)
        {
            try
            {
                var enquiries = await _context.Enquiries
                    .Where(e => e.LawyerId == id)
                    .OrderByDescending(e => e.CreatedAt)
                    .Select(e => new
                    {
                        id = e.Id,
                        clientId = e.ClientId,
                        message = e.Message,
                        enquiryStatus = e.EnquiryStatus,
                        createdAt = e.CreatedAt
                    })
                    .ToListAsync();

                return Ok(new ApiResponse<object>(enquiries, "Enquiries retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetAdminStats()
        {
            try
            {
                var stats = new
                {
                    totalLawyers = await _context.Lawyers.CountAsync(),
                    approvedLawyers = await _context.Lawyers.CountAsync(l => l.VerificationStatus == "Approved"),
                    pendingLawyers = await _context.Lawyers.CountAsync(l => l.VerificationStatus == "Pending"),
                    suspendedLawyers = await _context.Lawyers.CountAsync(l => l.VerificationStatus == "Suspended"),
                    totalClients = await _context.Users.CountAsync(),
                    activeClients = await _context.Users.CountAsync(u => u.IsActive),
                    flaggedClients = await _context.Users.CountAsync(u => u.IsFlagged),
                    totalConsultations = await _context.Consultations.CountAsync(),
                    totalCases = await _context.Cases.CountAsync()
                };

                return Ok(new ApiResponse<object>(stats, "Stats retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // ==================== CLIENT MANAGEMENT ====================

        // GET: api/Admin/clients
        [HttpGet("clients")]
        public async Task<IActionResult> GetAllClients()
        {
            try
            {
                var clients = await _context.Users
                    .Select(u => new ClientManagementDto
                    {
                        Id = u.Id,
                        Username = u.Username,
                        Email = u.Email,
                        IsActive = u.IsActive,
                        IsFlagged = u.IsFlagged,
                        FlagReason = u.FlagReason,
                        FlaggedAt = u.FlaggedAt,
                        TotalEnquiries = _context.Enquiries.Count(e => e.ClientId == u.Id),
                        AcceptedEnquiries = _context.Enquiries.Count(e => e.ClientId == u.Id && e.EnquiryStatus == EnquiryStatus.Accepted),
                        PendingEnquiries = _context.Enquiries.Count(e => e.ClientId == u.Id && e.EnquiryStatus == EnquiryStatus.Pending),
                        TotalConsultations = _context.Consultations.Count(c => c.ClientId == u.Id),
                        AssignedLawyersCount = _context.Enquiries
                            .Where(e => e.ClientId == u.Id && e.EnquiryStatus == EnquiryStatus.Accepted)
                            .Select(e => e.LawyerId)
                            .Distinct()
                            .Count(),
                        AssignedLawyers = _context.Enquiries
                            .Where(e => e.ClientId == u.Id && e.EnquiryStatus == EnquiryStatus.Accepted)
                            .Select(e => e.LawyerId)
                            .Distinct()
                            .Select(lawyerId => new AssignedLawyerDto
                            {
                                LawyerId = lawyerId,
                                LawyerName = _context.Lawyers.Where(l => l.Id == lawyerId).Select(l => l.Username).FirstOrDefault(),
                                Specialization = _context.Lawyers.Where(l => l.Id == lawyerId).Select(l => l.Specialization).FirstOrDefault()
                            })
                            .ToList()
                    })
                    .OrderByDescending(c => c.Id)
                    .ToListAsync();

                return Ok(new ApiResponse<IEnumerable<ClientManagementDto>>(clients, "Clients retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/clients/{id}
        [HttpGet("clients/{id}")]
        public async Task<IActionResult> GetClientById(int id)
        {
            try
            {
                var client = await _context.Users.FindAsync(id);
                if (client == null)
                    return NotFound(new ApiResponse<object>(null, "Client not found", "404"));

                var clientDto = new ClientManagementDto
                {
                    Id = client.Id,
                    Username = client.Username,
                    Email = client.Email,
                    IsActive = client.IsActive,
                    IsFlagged = client.IsFlagged,
                    FlagReason = client.FlagReason,
                    FlaggedAt = client.FlaggedAt,
                    TotalEnquiries = await _context.Enquiries.CountAsync(e => e.ClientId == id),
                    AcceptedEnquiries = await _context.Enquiries.CountAsync(e => e.ClientId == id && e.EnquiryStatus == EnquiryStatus.Accepted),
                    PendingEnquiries = await _context.Enquiries.CountAsync(e => e.ClientId == id && e.EnquiryStatus == EnquiryStatus.Pending),
                    TotalConsultations = await _context.Consultations.CountAsync(c => c.ClientId == id),
                    AssignedLawyersCount = await _context.Enquiries
                        .Where(e => e.ClientId == id && e.EnquiryStatus == EnquiryStatus.Accepted)
                        .Select(e => e.LawyerId)
                        .Distinct()
                        .CountAsync(),
                    AssignedLawyers = await _context.Enquiries
                        .Where(e => e.ClientId == id && e.EnquiryStatus == EnquiryStatus.Accepted)
                        .Select(e => e.LawyerId)
                        .Distinct()
                        .Select(lawyerId => new AssignedLawyerDto
                        {
                            LawyerId = lawyerId,
                            LawyerName = _context.Lawyers.Where(l => l.Id == lawyerId).Select(l => l.Username).FirstOrDefault(),
                            Specialization = _context.Lawyers.Where(l => l.Id == lawyerId).Select(l => l.Specialization).FirstOrDefault()
                        })
                        .ToListAsync()
                };

                return Ok(new ApiResponse<ClientManagementDto>(clientDto, "Client details retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // PATCH: api/Admin/clients/{id}/flag
        [HttpPatch("clients/{id}/flag")]
        public async Task<IActionResult> FlagClient(int id, [FromBody] ClientFlagDto dto)
        {
            try
            {
                var client = await _context.Users.FindAsync(id);
                if (client == null)
                    return NotFound(new ApiResponse<object>(null, "Client not found", "404"));

                var adminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var adminUsername = User.FindFirst(ClaimTypes.Name)?.Value;

                client.IsFlagged = dto.IsFlagged;
                client.FlagReason = dto.Reason;
                client.FlaggedAt = dto.IsFlagged ? DateTime.UtcNow : null;

                await _context.SaveChangesAsync();

                // Log activity
                await _activityLogService.LogActivityAsync(new CreateActivityLogDto
                {
                    ActionType = dto.IsFlagged ? "ClientFlagged" : "ClientUnflagged",
                    Description = dto.IsFlagged 
                        ? $"Client '{client.Username}' flagged. Reason: {dto.Reason}"
                        : $"Client '{client.Username}' unflagged",
                    PerformedByAdminId = adminId != null ? int.Parse(adminId) : null,
                    PerformedByUsername = adminUsername,
                    TargetUserId = client.Id,
                    TargetUsername = client.Username,
                    TargetUserRole = "Client",
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });

                return Ok(new ApiResponse<object>(null, dto.IsFlagged ? "Client flagged successfully" : "Client unflagged successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // PATCH: api/Admin/clients/{id}/status
        [HttpPatch("clients/{id}/status")]
        public async Task<IActionResult> UpdateClientStatus(int id, [FromBody] ClientStatusDto dto)
        {
            try
            {
                var client = await _context.Users.FindAsync(id);
                if (client == null)
                    return NotFound(new ApiResponse<object>(null, "Client not found", "404"));

                var adminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var adminUsername = User.FindFirst(ClaimTypes.Name)?.Value;

                client.IsActive = dto.IsActive;

                await _context.SaveChangesAsync();

                // Log activity
                await _activityLogService.LogActivityAsync(new CreateActivityLogDto
                {
                    ActionType = dto.IsActive ? "ClientActivated" : "ClientDeactivated",
                    Description = $"Client '{client.Username}' {(dto.IsActive ? "activated" : "deactivated")}",
                    PerformedByAdminId = adminId != null ? int.Parse(adminId) : null,
                    PerformedByUsername = adminUsername,
                    TargetUserId = client.Id,
                    TargetUsername = client.Username,
                    TargetUserRole = "Client",
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                });

                return Ok(new ApiResponse<object>(null, dto.IsActive ? "Client activated successfully" : "Client deactivated successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/clients/{id}/enquiries
        [HttpGet("clients/{id}/enquiries")]
        public async Task<IActionResult> GetClientEnquiries(int id)
        {
            try
            {
                var enquiries = await _context.Enquiries
                    .Where(e => e.ClientId == id)
                    .OrderByDescending(e => e.CreatedAt)
                    .Select(e => new
                    {
                        id = e.Id,
                        lawyerId = e.LawyerId,
                        lawyerName = _context.Lawyers.Where(l => l.Id == e.LawyerId).Select(l => l.Username).FirstOrDefault(),
                        message = e.Message,
                        enquiryStatus = e.EnquiryStatus,
                        createdAt = e.CreatedAt
                    })
                    .ToListAsync();

                return Ok(new ApiResponse<object>(enquiries, "Enquiries retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/clients/{id}/consultations
        [HttpGet("clients/{id}/consultations")]
        public async Task<IActionResult> GetClientConsultations(int id)
        {
            try
            {
                var consultations = await _context.Consultations
                    .Where(c => c.ClientId == id)
                    .OrderByDescending(c => c.ScheduledDateTime)
                    .Select(c => new
                    {
                        id = c.Id,
                        lawyerId = c.LawyerId,
                        lawyerName = _context.Lawyers.Where(l => l.Id == c.LawyerId).Select(l => l.Username).FirstOrDefault(),
                        title = c.Title,
                        scheduledDateTime = c.ScheduledDateTime,
                        status = c.Status,
                        durationMinutes = c.DurationMinutes
                    })
                    .ToListAsync();

                return Ok(new ApiResponse<object>(consultations, "Consultations retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // ==================== ACTIVITY LOG ====================

        // GET: api/Admin/activity-logs
        [HttpGet("activity-logs")]
        public async Task<IActionResult> GetActivityLogs([FromQuery] string? actionType, [FromQuery] string? search)
        {
            try
            {
                IEnumerable<ActivityLogDto> logs;

                if (!string.IsNullOrEmpty(search))
                {
                    logs = await _activityLogService.SearchLogsAsync(search);
                }
                else if (!string.IsNullOrEmpty(actionType))
                {
                    logs = await _activityLogService.GetLogsByActionTypeAsync(actionType);
                }
                else
                {
                    logs = await _activityLogService.GetAllLogsAsync();
                }

                return Ok(new ApiResponse<IEnumerable<ActivityLogDto>>(logs, "Activity logs retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/activity-logs/recent
        [HttpGet("activity-logs/recent")]
        public async Task<IActionResult> GetRecentActivityLogs([FromQuery] int count = 10)
        {
            try
            {
                var logs = await _context.ActivityLogs
                    .OrderByDescending(log => log.CreatedAt)
                    .Take(count)
                    .Select(log => new ActivityLogDto
                    {
                        Id = log.Id,
                        ActionType = log.ActionType,
                        Description = log.Description,
                        PerformedByAdminId = log.PerformedByAdminId,
                        PerformedByUsername = log.PerformedByUsername,
                        TargetUserId = log.TargetUserId,
                        TargetUsername = log.TargetUsername,
                        TargetUserRole = log.TargetUserRole,
                        CreatedAt = log.CreatedAt,
                        IpAddress = log.IpAddress,
                        AdditionalData = log.AdditionalData
                    })
                    .ToListAsync();

                return Ok(new ApiResponse<IEnumerable<ActivityLogDto>>(logs, "Recent activity logs retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        // GET: api/Admin/activity-logs/{id}
        [HttpGet("activity-logs/{id}")]
        public async Task<IActionResult> GetActivityLogById(int id)
        {
            try
            {
                var log = await _activityLogService.GetLogByIdAsync(id);
                if (log == null)
                    return NotFound(new ApiResponse<object>(null, "Activity log not found", "404"));

                return Ok(new ApiResponse<ActivityLogDto>(log, "Activity log retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }
    }
}
