using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using InventoryAPI.DTOs;

namespace InventoryAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _config;
        private readonly ApplicationDBContext _context;

        public AuthService(IConfiguration config, ApplicationDBContext context)
        {
            _config = config;
            _context = context;
        }

        public async Task<ActionResult> Register(UserDto data)
        {
            if (await _context.Users.AnyAsync(u => u.Username == data.Username))
                return new BadRequestObjectResult(new { message = "El nombre de usuario ya est� en uso." });

            if (await _context.Users.AnyAsync(u => u.Email == data.Email))
                return new BadRequestObjectResult(new { message = "El correo electr�nico ya est� registrado." });

            User user = new User
            {
                Address = data.Address,
                Email = data.Email,
                LastName = data.Lastname,
                Name = data.Name,
                Username = data.Username,
                Telefono = data.Telefono
            };

            user.CreatePasswordHash(data.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            string token = GenerateToken(user.Id, user.Username, user.Role);

            return new OkObjectResult(new { message = "Usuario registrado exitosamente.", token });
        }

        public async Task<ActionResult> Login(LoginDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);

            if (user == null)
                return new UnauthorizedObjectResult(new { message = "Usuario no encontrado." });

            if (!VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                return new UnauthorizedObjectResult(new { message = "Contrase�a incorrecta." });
            }

            if (user.Status == "Inactive")
                return new ConflictObjectResult(new { message = "Usuario Inactivo!, contacta un Administrador" });

            string token = GenerateToken(user.Id, user.Username, user.Role);

            return new OkObjectResult(new { message = "Login correcto.", token });
        }

        public Task<IActionResult> Logout()
        {
            return Task.FromResult<IActionResult>(new OkObjectResult(new { message = "Sesi�n cerrada correctamente." }));
        }

        public string GenerateToken(int userId, string username, string roleName)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, roleName)
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public void AppendAuthCookie(string token, HttpResponse response)
        {
            var cookieOptions = new Microsoft.AspNetCore.Http.CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddHours(2),
                Path = "/",
                IsEssential = true
            };

            response.Cookies.Append("X-Access-Token", token, cookieOptions);
        }

        public void RemoveAuthCookie(HttpResponse response)
        {
            response.Cookies.Delete("X-Access-Token", new Microsoft.AspNetCore.Http.CookieOptions
            {
                Path = "/"
            });
        }

        public bool VerifyPasswordHash(string password, byte[] passwordHash, byte[] passwordSalt)
        {
            using (var hmac = new System.Security.Cryptography.HMACSHA512(passwordSalt))
            {
                var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
                return computedHash.SequenceEqual(passwordHash);
            }
        }
    }
}
