using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace InventoryAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _config;
        private readonly ApplicationDBContext _context;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IConfiguration config, ApplicationDBContext context, ILogger<AuthService> logger)
        {
            _config = config;
            _context = context;
            _logger = logger;
        }

        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Register(CreateUserDto data)
        {
            _logger.LogInformation("Registrando usuario - Username: {Username}, Email: {Email}", data.Username, data.Email);

            if (await _context.Users.AnyAsync(u => u.Username == data.Username))
            {
                _logger.LogWarning("Intento de registro con username duplicado - Username: {Username}", data.Username);
                return new BadRequestObjectResult(new ApiResponseDto<AuthResponseDto>(
                    Data: null, Success: false, Message: "El nombre de usuario ya está en uso."
                ));
            }

            if (await _context.Users.AnyAsync(u => u.Email == data.Email))
            {
                _logger.LogWarning("Intento de registro con email duplicado - Email: {Email}", data.Email);
                return new BadRequestObjectResult(new ApiResponseDto<AuthResponseDto>(
                    Data: null, Success: false, Message: "El correo electrónico ya está registrado."
                ));
            }

            User user = new User
            {
                Address = data.Address,
                Email = data.Email,
                LastName = data.LastName,
                Name = data.Name,
                Username = data.Username,
                Telefono = data.Telefono,
                RoleId = 3
            };

            user.CreatePasswordHash(data.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            string token = GenerateToken(user.Id, user.Username, "Customer");

            _logger.LogInformation("Usuario registrado exitosamente - ID: {UserId}, Username: {Username}", user.Id, user.Username);
            return new OkObjectResult(new ApiResponseDto<AuthResponseDto>(
                Data: new AuthResponseDto { Token = token }, Message: "Usuario registrado exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login(LoginDto request)
        {
            _logger.LogInformation("Intento de login - Username: {Username}", request.Username);

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Username == request.Username);

            if (user == null)
            {
                _logger.LogWarning("Login fallido - Usuario no encontrado: {Username}", request.Username);
                return new UnauthorizedObjectResult(new ApiResponseDto<AuthResponseDto>(
                    Data: null, Success: false, Message: "Usuario no encontrado."
                ));
            }

            if (!VerifyPasswordHash(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                _logger.LogWarning("Login fallido - Contraseña incorrecta para: {Username}", request.Username);
                return new UnauthorizedObjectResult(new ApiResponseDto<AuthResponseDto>(
                    Data: null, Success: false, Message: "Contraseña incorrecta."
                ));
            }

            if (user.Status == "Inactive")
            {
                _logger.LogWarning("Login fallido - Usuario inactivo: {Username}", request.Username);
                return new ConflictObjectResult(new ApiResponseDto<AuthResponseDto>(
                    Data: null, Success: false, Message: "Usuario Inactivo!, contacta un Administrador"
                ));
            }

            string token = GenerateToken(user.Id, user.Username, user.Role?.Name ?? "Customer");

            _logger.LogInformation("Login exitoso - UserId: {UserId}, Username: {Username}, Role: {Role}", user.Id, user.Username, user.Role?.Name);
            return new OkObjectResult(new ApiResponseDto<AuthResponseDto>(
                Data: new AuthResponseDto { Token = token }, Message: "Login correcto."
            ));
        }

        public Task<IActionResult> Logout()
        {
            _logger.LogDebug("Logout solicitado");
            return Task.FromResult<IActionResult>(new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Sesión cerrada correctamente."
            )));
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
