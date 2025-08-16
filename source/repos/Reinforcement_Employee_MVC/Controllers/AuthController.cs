using Business_Layer.Interface;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Model_Layer_Emp.Models;

namespace Reinforcement_Employee_MVC.Controllers
{
    [Route("account")]
    public class AuthController : Controller
    {
        private readonly IAuthService _auth;
        private readonly IConfiguration _config;
        public AuthController(IAuthService auth, IConfiguration config) { _auth = auth; _config = config; }

        [HttpGet("register")] public IActionResult Register() => View();
        [HttpPost("register")]
        public IActionResult Register(string username, string password, string role = "Employee")
        {
            var user = _auth.Register(username, password, role);
            if (user == null) { ModelState.AddModelError("", "User exists"); return View(); }
            return RedirectToAction("Login");
        }

        [HttpGet("login")] public IActionResult Login() => View();
        [HttpPost("login")]
        public IActionResult Login(string username, string password)
        {
            var user = _auth.Authenticate(username, password);
            if (user == null) { ModelState.AddModelError("", "Invalid"); return View(); }

            // generate token
            var token = GenerateJwt(user);
            // For MVC, you can store token in cookie if you want
            Response.Cookies.Append("jwt", token, new CookieOptions { HttpOnly = true, Secure = true });

            // redirect to employee list or profile based on role
            return RedirectToAction("Index", "Employee");
        }

        private string GenerateJwt(User user)
        {
            var jwt = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[] {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role)
        };

            var token = new JwtSecurityToken(jwt["Issuer"], jwt["Audience"], claims,
                expires: DateTime.UtcNow.AddHours(2), signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
