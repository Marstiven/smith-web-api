using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryAPI.DTOs;

namespace InventoryAPI.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDBContext _context;

        public UserService(ApplicationDBContext context)
        {
            _context = context;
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
                return new NotFoundObjectResult(new { message = "Usuario no encontrado." });
            }

            return new OkObjectResult(userProfile);
        }

        public async Task<ActionResult> UpdateProfile(int userId, UpdateProfileDto dto)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return new NotFoundObjectResult(new { message = "El usuario no existe en el sistema." });
            }

            if (await _context.Users.AnyAsync(u => u.Telefono == dto.Telefono && u.Id != userId))
                return new ConflictObjectResult(new { message = "El telefono ya esta registrado" });

            user.Name = dto.Name;
            user.LastName = dto.Lastname;
            user.Telefono = dto.Telefono;
            user.Address = dto.Address;
            user.lastUpdated = DateTime.UtcNow;

            _context.Entry(user).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Users.AnyAsync(u => u.Id == userId))
                {
                    return new NotFoundObjectResult(new { message = "El usuario ya no existe en el sistema." });
                }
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
                return new NotFoundObjectResult(new { message = "Usuario no encontrado" });
            }

            return new OkObjectResult(user);
        }

        public async Task<IActionResult> PutUser(int id, User user)
        {
            if (id != user.Id)
            {
                return new BadRequestObjectResult(new { message = "El identificador del usuario no coincide." });
            }

            _context.Entry(user).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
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

            return new OkObjectResult(users);
        }

        public async Task<ActionResult> GetUserForAdmin(int id)
        {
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
                return new NotFoundObjectResult(new { message = "Usuario no encontrado." });
            }

            return new OkObjectResult(user);
        }

        public async Task<ActionResult> PostUser(UserDto userDto)
        {
            if (string.IsNullOrWhiteSpace(userDto.Password))
            {
                return new BadRequestObjectResult(new { message = "La contraseña es obligatoria." });
            }

            if (await _context.Users.AnyAsync(u => u.Username == userDto.Username))
                return new BadRequestObjectResult(new { message = "El nombre de usuario ya est� en uso." });

            if (await _context.Users.AnyAsync(u => u.Email == userDto.Email))
                return new BadRequestObjectResult(new { message = "El correo electr�nico ya est� registrado." });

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

            return new CreatedAtActionResult(nameof(GetUserForAdmin), "Users", new { id = user.Id }, new { message = "Usuario creado con �xito." });
        }

        public async Task<IActionResult> PutStatus(UpdateStatusDto dto)
        {
            User? user = await _context.Users.FindAsync(dto.IdUser);

            if (user == null)
            {
                return new NotFoundObjectResult(new { message = "El usuario que deseas modificar no existe." });
            }

            user.Status = dto.Status;
            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return new OkObjectResult(new { message = "Estado de usuario cambiado con �xito." });
        }

        public async Task<IActionResult> ResetPasswordAdmin(int id, ResetPasswordDto dto)
        {
            User? user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return new NotFoundObjectResult(new { message = "El usuario que deseas modificar no existe." });
            }

            user.CreatePasswordHash(dto.Password);
            _context.Entry(user).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return new OkObjectResult(new { message = "Contrase�a restablecida con �xito." });
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.Id == id);
        }
    }
}
