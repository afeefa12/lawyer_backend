using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using projectNew.Dto;
using projectNew.Dto.Consultation;
using projectNew.Service.ConsultationService;
using projectNew.Service.NotificationService;
using System.Security.Claims;

namespace projectNew.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ConsultationController : ControllerBase
    {
        private readonly IConsultationService _consultationService;
        private readonly INotificationService _notificationService;

        public ConsultationController(IConsultationService consultationService, INotificationService notificationService)
        {
            _consultationService = consultationService;
            _notificationService = notificationService;
        }

        [HttpGet("lawyer/{lawyerId}")]
        public async Task<IActionResult> GetConsultationsByLawyer(int lawyerId)
        {
            try
            {
                var consultations = await _consultationService.GetConsultationsByLawyerIdAsync(lawyerId);
                return Ok(new ApiResponse<IEnumerable<ConsultationDto>>(consultations, "Consultations retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpGet("lawyer/{lawyerId}/upcoming")]
        public async Task<IActionResult> GetUpcomingConsultations(int lawyerId)
        {
            try
            {
                var consultations = await _consultationService.GetUpcomingConsultationsAsync(lawyerId);
                return Ok(new ApiResponse<IEnumerable<ConsultationDto>>(consultations, "Upcoming consultations retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpGet("lawyer/{lawyerId}/range")]
        public async Task<IActionResult> GetConsultationsForDateRange(int lawyerId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            try
            {
                var consultations = await _consultationService.GetConsultationsForDateRangeAsync(lawyerId, startDate, endDate);
                return Ok(new ApiResponse<IEnumerable<ConsultationDto>>(consultations, "Consultations retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpGet("client/{clientId}")]
        public async Task<IActionResult> GetConsultationsByClient(int clientId)
        {
            try
            {
                var consultations = await _consultationService.GetConsultationsByClientIdAsync(clientId);
                return Ok(new ApiResponse<IEnumerable<ConsultationDto>>(consultations, "Consultations retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetConsultationById(int id)
        {
            try
            {
                var consultation = await _consultationService.GetConsultationByIdAsync(id);
                if (consultation == null)
                    return NotFound(new ApiResponse<object>(null, "Consultation not found", "404"));

                return Ok(new ApiResponse<ConsultationDto>(consultation, "Consultation retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateConsultation([FromBody] CreateConsultationDto dto)
        {
            try
            {
                var consultation = await _consultationService.CreateConsultationAsync(dto);
                
                // Send notification to the lawyer
                await _notificationService.CreateNotificationAsync(
                    userId: dto.LawyerId,
                    type: "ConsultationBooked",
                    message: $"New consultation booked: {dto.Title}",
                    relatedId: consultation.Id,
                    relatedType: "Consultation"
                );
                
                return Ok(new ApiResponse<object>(new { id = consultation.Id }, "Consultation created successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateConsultation(int id, [FromBody] UpdateConsultationDto dto)
        {
            try
            {
                var success = await _consultationService.UpdateConsultationAsync(id, dto);
                if (!success)
                    return NotFound(new ApiResponse<object>(null, "Consultation not found", "404"));

                return Ok(new ApiResponse<object>(null, "Consultation updated successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPatch("{id}/cancel")]
        public async Task<IActionResult> CancelConsultation(int id)
        {
            try
            {
                var success = await _consultationService.CancelConsultationAsync(id);
                if (!success)
                    return NotFound(new ApiResponse<object>(null, "Consultation not found", "404"));

                return Ok(new ApiResponse<object>(null, "Consultation cancelled successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPatch("{id}/complete")]
        public async Task<IActionResult> CompleteConsultation(int id)
        {
            try
            {
                var success = await _consultationService.CompleteConsultationAsync(id);
                if (!success)
                    return NotFound(new ApiResponse<object>(null, "Consultation not found", "404"));

                return Ok(new ApiResponse<object>(null, "Consultation marked as completed", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }
    }
}
