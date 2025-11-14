using Microsoft.AspNetCore.Mvc;
using projectNew.Models;
using projectNew.Services;

namespace projectNew.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateBooking([FromBody] BookingRequest request)
        {
            try
            {
                var booking = await _bookingService.CreateBookingAsync(request.ClientId, request.LawyerId);
                return Ok(new { message = "Booking created successfully", data = booking });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("client/{clientId}")]
        public async Task<IActionResult> GetClientBookings(int clientId)
        {
            var bookings = await _bookingService.GetBookingsByClientAsync(clientId);
            return Ok(bookings);
        }

        [HttpGet("lawyer/{lawyerId}")]
        public async Task<IActionResult> GetLawyerBookings(int lawyerId)
        {
            var bookings = await _bookingService.GetBookingsByLawyerAsync(lawyerId);
            return Ok(bookings);
        }
    }

    public class BookingRequest
    {
        public int ClientId { get; set; }
        public int LawyerId { get; set; }
    }
}

