using InventoryAPI.Common;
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

        public async Task<ActionResult<ApiResponseDto<UserResponseDto>>> GetProfile(int userId)
        {
            var userProfile = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.Id == userId)
                .Select(u => new UserResponseDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    LastName = u.LastName,
                    Username = u.Username,
                    Email = u.Email,
                    Telefono = u.Telefono,
                    Address = u.Address,
                    RoleId = u.RoleId,
                    Role = u.Role!.Name,
                    Status = u.Status,
                    CreatedAt = u.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (userProfile == null)
            {
                _logger.LogWarning("Perfil no encontrado - UserId: {UserId}", userId);
                return new NotFoundObjectResult(new ApiResponseDto<UserResponseDto>(
                    Data: null, Success: false, Message: "Usuario no encontrado."
                ));
            }

            _logger.LogInformation("Perfil obtenido - UserId: {UserId}", userId);
            return new OkObjectResult(new ApiResponseDto<UserResponseDto>(
                Data: userProfile, Message: ""
            ));
        }

        public async Task<ActionResult<ApiResponseDto<UserResponseDto>>> UpdateProfile(int userId, UpdateProfileDto dto)
        {
            _logger.LogInformation("Actualizando perfil - UserId: {UserId}", userId);

            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                _logger.LogWarning("Intento de actualizar perfil inexistente - UserId: {UserId}", userId);
                return new NotFoundObjectResult(new ApiResponseDto<UserResponseDto>(
                    Data: null, Success: false, Message: "El usuario no existe en el sistema."
                ));
            }

            if (await _context.Users.AnyAsync(u => u.Telefono == dto.Telefono && u.Id != userId))
            {
                _logger.LogWarning("Teléfono duplicado al actualizar perfil - UserId: {UserId}, Telefono: {Telefono}", userId, dto.Telefono);
                return new ConflictObjectResult(new ApiResponseDto<UserResponseDto>(
                    Data: null, Success: false, Message: "El telefono ya esta registrado"
                ));
            }
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email && u.Id != userId))
                return new ConflictObjectResult(new ApiResponseDto<UserResponseDto>(
                    Data: null, Success: false, Message: "Email ya registrado"
                ));

            user.Name = dto.Name;
            user.LastName = dto.LastName;
            user.Telefono = dto.Telefono;
            user.Address = dto.Address;
            user.Email = dto.Email;
            user.lastUpdated = DateTime.UtcNow;
           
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
                    return new NotFoundObjectResult(new ApiResponseDto<UserResponseDto>(
                        Data: null, Success: false, Message: "El usuario ya no existe en el sistema."
                    ));
                }
                _logger.LogError("Error de concurrencia actualizando perfil - UserId: {UserId}", userId);
                throw;
            }

            await _context.Entry(user).Reference(u => u.Role).LoadAsync();

            UserResponseDto updatedProfile = new UserResponseDto()
            {
                Id = user.Id,
                Name = user.Name,
                LastName = user.LastName,
                Username = user.Username,
                Email = user.Email,
                Telefono = user.Telefono,
                Address = user.Address,
                RoleId = user.RoleId,
                Role = user.Role?.Name ?? string.Empty,
                Status = user.Status,
                CreatedAt = user.CreatedAt,
                LastUpdated = user.lastUpdated
            };

            return new OkObjectResult(new ApiResponseDto<UserResponseDto>(
                Data: updatedProfile, Message: "Perfil actualizado exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<object>>> IsAuthenticated(int userId)
        {
            _logger.LogDebug("Verificando autenticación - UserId: {UserId}", userId);

            var user = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Username,
                    u.Email,
                    RoleId = u.RoleId,
                    Role = u.Role!.Name
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                _logger.LogWarning("Usuario no encontrado al verificar autenticación - UserId: {UserId}", userId);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Usuario no encontrado"
                ));
            }

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: user, Message: ""
            ));
        }

        public async Task<IActionResult> PutUser(int id, UpdateUserDto userDto)
        {
            _logger.LogInformation("Actualizando usuario (admin) - ID: {UserId}", id);

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                _logger.LogWarning("Intento de actualizar usuario inexistente - ID: {UserId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El usuario no existe."
                ));
            }

            if (!string.IsNullOrWhiteSpace(userDto.Name)) user.Name = userDto.Name;
            if (!string.IsNullOrWhiteSpace(userDto.LastName)) user.LastName = userDto.LastName;
            if (!string.IsNullOrWhiteSpace(userDto.Address)) user.Address = userDto.Address;
            if (!string.IsNullOrWhiteSpace(userDto.Telefono)) user.Telefono = userDto.Telefono;
            if (!string.IsNullOrWhiteSpace(userDto.Email)) user.Email = userDto.Email;
            if (userDto.RoleId.HasValue) user.RoleId = userDto.RoleId.Value;

            user.lastUpdated = DateTime.UtcNow;
            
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
                    return new NotFoundObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "El usuario ya no existe."
                    ));
                }
                throw;
            }

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Usuario actualizado exitosamente."
            ));
        }

        public async Task<ActionResult> GetUsers()
        {
            _logger.LogDebug("Obteniendo lista de usuarios (no admins)");

            var users = await _context.Users
                .Include(u => u.Role)
                .Where(user => user.RoleId != 1)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.LastName,
                    u.Username,
                    u.Email,
                    RoleId = u.RoleId,
                    Role = u.Role!.Name,
                    u.Status,
                    u.CreatedAt
                })
                .ToListAsync();

            _logger.LogInformation("Usuarios obtenidos - Count: {Count}", users.Count);
            return new OkObjectResult(users);
        }

        public async Task<ActionResult<ApiResponseDto<object>>> GetUserForAdmin(int id)
        {
            _logger.LogDebug("Obteniendo usuario para admin - ID: {UserId}", id);

            var user = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.LastName,
                    u.Username,
                    u.Email,
                    RoleId = u.RoleId,
                    Role = u.Role!.Name,
                    u.Status
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                _logger.LogWarning("Usuario no encontrado para admin - ID: {UserId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Usuario no encontrado."
                ));
            }

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: user, Message: ""
            ));
        }

        public async Task<ActionResult<ApiResponseDto<object>>> PostUser(CreateUserAdminDto userDto)
        {
            _logger.LogInformation("Creando usuario (admin) - Username: {Username}, Email: {Email}, RoleId: {RoleId}", userDto.Username, userDto.Email, userDto.RoleId);

            if (string.IsNullOrWhiteSpace(userDto.Password))
            {
                _logger.LogWarning("Intento de crear usuario sin contraseña - Username: {Username}", userDto.Username);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "La contraseña es obligatoria."
                ));
            }

            if (await _context.Users.AnyAsync(u => u.Username == userDto.Username))
            {
                _logger.LogWarning("Username duplicado al crear usuario - Username: {Username}", userDto.Username);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El nombre de usuario ya está en uso."
                ));
            }

            if (await _context.Users.AnyAsync(u => u.Email == userDto.Email))
            {
                _logger.LogWarning("Email duplicado al crear usuario - Email: {Email}", userDto.Email);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El correo electrónico ya está registrado."
                ));
            }

            var roleExists = await _context.Roles.AnyAsync(r => r.Id == userDto.RoleId);
            if (!roleExists)
            {
                _logger.LogWarning("RoleId inválido al crear usuario - RoleId: {RoleId}", userDto.RoleId);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El rol especificado no existe."
                ));
            }

            var user = new User
            {
                Name = userDto.Name,
                LastName = userDto.LastName,
                Address = userDto.Address,
                Telefono = userDto.Telefono,
                Email = userDto.Email,
                Username = userDto.Username,
                RoleId = userDto.RoleId,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            user.CreatePasswordHash(userDto.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Usuario creado (admin) - ID: {UserId}, Username: {Username}", user.Id, userDto.Username);
            return new CreatedAtActionResult(nameof(GetUserForAdmin), "Users", new { id = user.Id },
                new ApiResponseDto<object>(Data: null, Message: "Usuario creado con éxito.")
            );
        }

        public async Task<IActionResult> PutStatus(UpdateStatusDto dto)
        {
            _logger.LogInformation("Cambiando estado de usuario - ID: {UserId}, NewStatus: {Status}", dto.IdUser, dto.Status);

            User? user = await _context.Users.FindAsync(dto.IdUser);

            if (user == null)
            {
                _logger.LogWarning("Intento de cambiar estado de usuario inexistente - ID: {UserId}", dto.IdUser);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El usuario que deseas modificar no existe."
                ));
            }

            var previousStatus = user.Status;
            user.Status = dto.Status;
            _context.Entry(user).State = EntityState.Modified;
            
            await _context.SaveChangesAsync();

            _logger.LogInformation("Estado de usuario cambiado - ID: {UserId}, Previous: {Previous}, New: {New}", dto.IdUser, previousStatus, dto.Status);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Estado de usuario cambiado con éxito."
            ));
        }

        public async Task<IActionResult> ResetPasswordAdmin(int id, ResetPasswordDto dto)
        {
            _logger.LogInformation("Restableciendo contraseña (admin) - ID: {UserId}", id);

            User? user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                _logger.LogWarning("Intento de restablecer contraseña de usuario inexistente - ID: {UserId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El usuario que deseas modificar no existe."
                ));
            }

            user.CreatePasswordHash(dto.Password);
            _context.Entry(user).State = EntityState.Modified;
            
            await _context.SaveChangesAsync();

            _logger.LogWarning("Contraseña restablecida (admin) - ID: {UserId}", id);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Contraseña restablecida con éxito."
            ));
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.Id == id);
        }
    }
}
