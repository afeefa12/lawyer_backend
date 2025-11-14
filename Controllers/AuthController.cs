using Microsoft.AspNetCore.Mvc;
using projectNew.Dto;
using projectNew.Dto;
using projectNew.Dtos.projectNew.Dtos;
using projectNew.enums;
using projectNew.Service.AuthService;

namespace projectNew.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;

        public AuthController(IAuthService auth)
        {
            _auth = auth;
        }

        // Register (sends OTP)
        [HttpPost("register")]
        public async Task<IActionResult> Register(UserRegisterDto dto)
        {
            try
            {

                var res = await _auth.RegisterAsync(dto);
                return Ok(new ApiResponse<RegisterResponse>(res, "OTP sent to email. Please verify.", "200"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new ApiResponse<string>(null, ex.Message, "400"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<string>(null, "An error occurred: " + ex.Message, "500"));
            }
        }
        // Lawyer Register (if you want OTP here, add similar logic)
        [HttpPost("lawyer/register")]
        public async Task<IActionResult> RegisterLawyer(LawyerRegisterDto dto)
        {
            try
            {
                var res = await _auth.RegisterLawyerAsync(dto);
                return Ok(new ApiResponse<RegisterResponse>(res, "Lawyer registered successfully. OTP sent to email.", "200"));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new ApiResponse<string>(null, ex.Message, "400"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<string>(null, "An error occurred: " + ex.Message, "500"));
            }
        }

        // Verify OTP
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpDto dto)
        {
            try
            {
                var result = await _auth.VerifyOtpAsync(dto.Email, dto.Otp);
                if (!result)
                    return BadRequest(new ApiResponse<string>(null, "Invalid/Expired OTP.", "400"));

                return Ok(new ApiResponse<string>(null, "OTP verified successfully.", "200"));
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponse<string>(null, ex.Message, "400"));
            }
        }

        //  Resend OTP
        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] string email)
        {
            try
            {
                await _auth.SendOtpAsync(email);
                return Ok(new ApiResponse<string>(null, "OTP resent successfully.", "200"));
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponse<string>(null, ex.Message, "400"));
            }
        }

        // Login (only if OTP verified)
        [HttpPost("login")]
        public async Task<IActionResult> Login(UserLoginDto dto)
        {
            try
            {
                var res = await _auth.LoginAsync(dto);
                return Ok(new ApiResponse<UserResponseDto>(res, "Login successful.", "200"));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new ApiResponse<string>(null, ex.Message, "401"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<string>(null, "An error occurred: " + ex.Message, "500"));
            }
        }
    }
}
