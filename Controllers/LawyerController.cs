using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using projectNew.Dto;
using projectNew.Dto.Admin; // Add this using directive
using projectNew.Services;
using System.Security.Claims; // Add this using directive

namespace projectNew.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Add authorization
    public class LawyerController : ControllerBase
    {
        private readonly ILawyerService _lawyerService;

        public LawyerController(ILawyerService lawyerService)
        {
            _lawyerService = lawyerService;
        }

        // GET: api/Lawyer
        [HttpGet]
        public async Task<IActionResult> GetAllLawyers()
        {
            try
            {
                var lawyers = await _lawyerService.GetAllLawyersAsync();
                return Ok(new ApiResponse<object>(lawyers, "Lawyers retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error retrieving lawyers: {ex.Message}", "500"));
            }
        }

        // GET: api/Lawyer/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetLawyerById(int id)
        {
            try
            {
                var lawyer = await _lawyerService.GetLawyerByIdAsync(id);
                
                if (lawyer == null)
                {
                    return NotFound(new ApiResponse<object>(null, "Lawyer not found", "404"));
                }

                return Ok(new ApiResponse<object>(lawyer, "Lawyer retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error retrieving lawyer: {ex.Message}", "500"));
            }
        }

        // PUT: api/Lawyer/profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateLawyerProfile([FromBody] UpdateLawyerDto dto)
        {
            try
            {
                // Get the logged-in lawyer's ID from the token
                var lawyerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(lawyerIdClaim) || !int.TryParse(lawyerIdClaim, out int lawyerId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                // Update the lawyer's profile
                var result = await _lawyerService.UpdateLawyerProfileAsync(lawyerId, dto);
                
                if (!result)
                {
                    return NotFound(new ApiResponse<object>(null, "Lawyer not found", "404"));
                }

                return Ok(new ApiResponse<object>(null, "Profile updated successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error updating profile: {ex.Message}", "500"));
            }
        }

        // GET: api/Lawyer/profile
        [HttpGet("profile")]
        public async Task<IActionResult> GetLawyerProfile()
        {
            try
            {
                // Get the logged-in lawyer's ID from the token
                var lawyerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(lawyerIdClaim) || !int.TryParse(lawyerIdClaim, out int lawyerId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid user", "401"));
                }

                var lawyer = await _lawyerService.GetLawyerByIdAsync(lawyerId);
                
                if (lawyer == null)
                {
                    return NotFound(new ApiResponse<object>(null, "Lawyer not found", "404"));
                }

                return Ok(new ApiResponse<object>(lawyer, "Lawyer profile retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error retrieving profile: {ex.Message}", "500"));
            }
        }
    }
}