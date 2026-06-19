using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using InventoryAPI.DTOs;

namespace InventoryAPI.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<UserService> _logger;

        public UserService(ApplicationDBContext context, ILogger<UserService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<ActionResult> GetProfile(int userId)
        {
            var userProfile = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.LastName,
                    u.Username,
                    u.Email,
                    u.Telefono,
                    u.Address,
                    u.Role,
                    u.Status,
                    u.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (userProfile == null)
            {
                _logger.LogWarning("Perfil no encontrado - UserId: {UserId}", userId);
                return new NotFoundObjectResult(new { message = "Usuario no encontrado." });
            }

            _logger.LogInformation("Perfil obtenido - UserId: {UserId}", userId);
            return new OkObjectResult(userProfile);
        }

        public async Task<ActionResult> UpdateProfile(int userId, UpdateProfileDto dto)
        {
            _logger.LogInformation("Actualizando perfil - UserId: {UserId}", userId);

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                _logger.LogWarning("Intento de actualizar perfil inexistente - UserId: {UserId}", userId);
                return new NotFoundObjectResult(new { message = "El usuario no existe en el sistema." });
            }

            if (await _context.Users.AnyAsync(u => u.Telefono == dto.Telefono && u.Id != userId))
            {
                _logger.LogWarning("Teléfono duplicado al actualizar perfil - UserId: {UserId}, Telefono: {Telefono}", userId, dto.Telefono);
                return new ConflictObjectResult(new { message = "El telefono ya esta registrado" });
            }

            user.Name = dto.Name;
            user.LastName = dto.Lastname;
            user.Telefono = dto.Telefono;
            user.Address = dto.Address;
            user.lastUpdated = DateTime.UtcNow;

            _context.Entry(user).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Perfil actualizado - UserId: {UserId}", userId);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Users.AnyAsync(u => u.Id == userId))
                {
                    _logger.LogWarning("Conflicto de concurrencia - Usuario ya no existe - UserId: {UserId}", userId);
                    return new NotFoundObjectResult(new { message = "El usuario ya no existe en el sistema." });
                }
                _logger.LogError("Error de concurrencia actualizando perfil - UserId: {UserId}", userId);
                throw;
            }

            var updatedProfile = new
            {
                id = user.Id,
                name = user.Name,
                lastname = user.LastName,
                username = user.Username,
                email = user.Email,
                telefono = user.Telefono,
                address = user.Address,
                role = user.Role,
                status = user.Status,
                createdAt = user.CreatedAt
            };

            return new OkObjectResult(updatedProfile);
        }

        public async Task<ActionResult> IsAuthenticated(int userId)
        {
            _logger.LogDebug("Verificando autenticación - UserId: {UserId}", userId);

            var user = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Username,
                    u.Email,
                    u.Role
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                _logger.LogWarning("Usuario no encontrado al verificar autenticación - UserId: {UserId}", userId);
                return new NotFoundObjectResult(new { message = "Usuario no encontrado" });
            }

            return new OkObjectResult(user);
        }

        public async Task<IActionResult> PutUser(int id, User user)
        {
            _logger.LogInformation("Actualizando usuario (admin) - ID: {UserId}", id);

            if (id != user.Id)
            {
                _logger.LogWarning("ID mismatch al actualizar usuario - RequestID: {RequestId}, UserID: {UserId}", id, user.Id);
                return new BadRequestObjectResult(new { message = "El identificador del usuario no coincide." });
            }

            _context.Entry(user).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Usuario actualizado (admin) - ID: {UserId}", id);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(id))
                {
                    return new NotFoundObjectResult(new { message = "El usuario a actualizar ya no existe." });
                }
                throw;
            }

            return new NoContentResult();
        }

        public async Task<ActionResult> GetUsers()
        {
            _logger.LogDebug("Obteniendo lista de usuarios (no admins)");

            var users = await _context.Users
                .Where(user => user.Role != "Admin")
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.LastName,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.Status,
                    u.CreatedAt
                })
                .ToListAsync();

            _logger.LogInformation("Usuarios obtenidos - Count: {Count}", users.Count);
            return new OkObjectResult(users);
        }

        public async Task<ActionResult> GetUserForAdmin(int id)
        {
            _logger.LogDebug("Obteniendo usuario para admin - ID: {UserId}", id);

            var user = await _context.Users
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.LastName,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.Status
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                _logger.LogWarning("Usuario no encontrado para admin - ID: {UserId}", id);
                return new NotFoundObjectResult(new { message = "Usuario no encontrado." });
            }

            return new OkObjectResult(user);
        }

        public async Task<ActionResult> PostUser(UserDto userDto)
        {
            _logger.LogInformation("Creando usuario (admin) - Username: {Username}, Email: {Email}, Role: {Role}", userDto.Username, userDto.Email, userDto.Role);

            if (string.IsNullOrWhiteSpace(userDto.Password))
            {
                _logger.LogWarning("Intento de crear usuario sin contraseña - Username: {Username}", userDto.Username);
                return new BadRequestObjectResult(new { message = "La contraseña es obligatoria." });
            }

            if (await _context.Users.AnyAsync(u => u.Username == userDto.Username))
            {
                _logger.LogWarning("Username duplicado al crear usuario - Username: {Username}", userDto.Username);
                return new BadRequestObjectResult(new { message = "El nombre de usuario ya est� en uso." });
            }

            if (await _context.Users.AnyAsync(u => u.Email == userDto.Email))
            {
                _logger.LogWarning("Email duplicado al crear usuario - Email: {Email}", userDto.Email);
                return new BadRequestObjectResult(new { message = "El correo electr�nico ya est� registrado." });
            }

            var user = new User
            {
                Name = userDto.Name,
                LastName = userDto.Lastname,
                Address = userDto.Address,
                Telefono = userDto.Telefono,
                Email = userDto.Email,
                Username = userDto.Username,
                Role = userDto.Role ?? "Cliente",
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            user.CreatePasswordHash(userDto.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Usuario creado (admin) - ID: {UserId}, Username: {Username}", user.Id, user.Username);
            return new CreatedAtActionResult(nameof(GetUserForAdmin), "Users", new { id = user.Id }, new { message = "Usuario creado con �xito." });
        }

        public async Task<IActionResult> PutStatus(UpdateStatusDto dto)
        {
            _logger.LogInformation("Cambiando estado de usuario - ID: {UserId}, NewStatus: {Status}", dto.IdUser, dto.Status);

            User? user = await _context.Users.FindAsync(dto.IdUser);

            if (user == null)
            {
                _logger.LogWarning("Intento de cambiar estado de usuario inexistente - ID: {UserId}", dto.IdUser);
                return new NotFoundObjectResult(new { message = "El usuario que deseas modificar no existe." });
            }

            var previousStatus = user.Status;
            user.Status = dto.Status;
            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Estado de usuario cambiado - ID: {UserId}, Previous: {Previous}, New: {New}", dto.IdUser, previousStatus, dto.Status);
            return new OkObjectResult(new { message = "Estado de usuario cambiado con �xito." });
        }

        public async Task<IActionResult> ResetPasswordAdmin(int id, ResetPasswordDto dto)
        {
            _logger.LogInformation("Restableciendo contraseña (admin) - ID: {UserId}", id);

            User? user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                _logger.LogWarning("Intento de restablecer contraseña de usuario inexistente - ID: {UserId}", id);
                return new NotFoundObjectResult(new { message = "El usuario que deseas modificar no existe." });
            }

            user.CreatePasswordHash(dto.Password);
            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            _logger.LogWarning("Contraseña restablecida (admin) - ID: {UserId}", id);
            return new OkObjectResult(new { message = "Contrase�a restablecida con �xito." });
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.Id == id);
        }
    }
}
