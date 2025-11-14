using Microsoft.AspNetCore.Mvc;
using projectNew.Dto.Enquiry;
using projectNew.Models;
using projectNew.Models.Enums;
using projectNew.Service.EnquiryService;
using System.Threading.Tasks;

namespace projectNew.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EnquiryController : ControllerBase
    {
        private readonly IEnquiryService _enquiryService;

        public EnquiryController(IEnquiryService enquiryService)
        {
            _enquiryService = enquiryService;
        }
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] CreateEnquiryDto enquiry)
        {
            if (enquiry == null) return BadRequest("Invalid enquiry");
            var created = await _enquiryService.CreateAsync(enquiry);
            return Ok(new { message = "Request sent successfully!", data = created });
        }
        [HttpGet("lawyer/{lawyerId}")]
        public async Task<IActionResult> GetRequestsForLawyer(int lawyerId)
        {
            var requests = await _enquiryService.GetEnquiriesForLawyerAsync(lawyerId);
            return Ok(requests);
        }

        [HttpGet("client/{clientId}")]
        public async Task<IActionResult> GetRequestsForClient(int clientId)
        {
            var requests = await _enquiryService.GetEnquiriesForClientAsync(clientId);
            return Ok(new { statusCode = "200", message = "Enquiries retrieved successfully", data = requests });
        }

        [HttpPut("{id}/update-status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromQuery] EnquiryStatus status)
        {
            var result = await _enquiryService.AcceptEnquiryAsync(id, status);

            if (!result)
                return NotFound(new { message = "Enquiry not found" });

            return Ok(new { message = $"Enquiry {status} successfully!" });
        }


    }
}
