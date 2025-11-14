using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using projectNew.Dto;
using projectNew.Dto.Case;
using projectNew.Service.CaseService;
using System.Security.Claims;

namespace projectNew.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CaseController : ControllerBase
    {
        private readonly ICaseService _caseService;

        public CaseController(ICaseService caseService)
        {
            _caseService = caseService;
        }

        [HttpGet("lawyer/{lawyerId}")]
        public async Task<IActionResult> GetCasesByLawyer(int lawyerId)
        {
            try
            {
                var cases = await _caseService.GetCasesByLawyerIdAsync(lawyerId);
                return Ok(new ApiResponse<IEnumerable<CaseDto>>(cases, "Cases retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpGet("client/{clientId}")]
        public async Task<IActionResult> GetCasesByClient(int clientId)
        {
            try
            {
                var cases = await _caseService.GetCasesByClientIdAsync(clientId);
                return Ok(new ApiResponse<IEnumerable<CaseDto>>(cases, "Cases retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCaseById(int id)
        {
            try
            {
                var caseDto = await _caseService.GetCaseByIdAsync(id);
                if (caseDto == null)
                    return NotFound(new ApiResponse<object>(null, "Case not found", "404"));

                return Ok(new ApiResponse<CaseDto>(caseDto, "Case retrieved successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateCase([FromBody] CreateCaseDto dto)
        {
            try
            {
                var lawyerIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(lawyerIdClaim) || !int.TryParse(lawyerIdClaim, out int lawyerId))
                {
                    return Unauthorized(new ApiResponse<object>(null, "Invalid lawyer", "401"));
                }

                var createdCase = await _caseService.CreateCaseAsync(lawyerId, dto);
                return Ok(new ApiResponse<object>(new { id = createdCase.Id }, "Case created successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCase(int id, [FromBody] UpdateCaseDto dto)
        {
            try
            {
                var success = await _caseService.UpdateCaseAsync(id, dto);
                if (!success)
                    return NotFound(new ApiResponse<object>(null, "Case not found", "404"));

                return Ok(new ApiResponse<object>(null, "Case updated successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCase(int id)
        {
            try
            {
                var success = await _caseService.DeleteCaseAsync(id);
                if (!success)
                    return NotFound(new ApiResponse<object>(null, "Case not found", "404"));

                return Ok(new ApiResponse<object>(null, "Case deleted successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }

        [HttpPatch("{id}/close")]
        public async Task<IActionResult> CloseCase(int id)
        {
            try
            {
                var success = await _caseService.CloseCaseAsync(id);
                if (!success)
                    return NotFound(new ApiResponse<object>(null, "Case not found", "404"));

                return Ok(new ApiResponse<object>(null, "Case closed successfully", "200"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>(null, $"Error: {ex.Message}", "500"));
            }
        }
    }
}
