using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Petifor.Dtos;
using Petifor.Models.Entities;

namespace Petifor.Controllers.Api
{
    [ApiController]
    [Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AuthApiController(UserManager<ApplicationUser> userManager,
                                 SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // POST /api/auth/token  { "email": "...", "password": "..." }
        [HttpPost("token")]
        [AllowAnonymous]
        public async Task<IActionResult> Token(TokenRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return Unauthorized(new { message = "E-posta veya şifre hatalı." });

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
            if (!result.Succeeded)
                return Unauthorized(new { message = "E-posta veya şifre hatalı." });

            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            return SignIn(principal, IdentityConstants.BearerScheme);
        }
    }
}