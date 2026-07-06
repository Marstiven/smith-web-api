using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InventoryAPI.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public string Address { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Phone] 
        [StringLength(15)] 
        public string Telefono { get; set; } = string.Empty;

        [Required]
        [JsonIgnore]
        public byte[] PasswordHash { get; set; } = Array.Empty<byte>();

        [Required]
        [JsonIgnore]
        public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();

        public int RoleId { get; set; } = 3;

        [ForeignKey("RoleId")]
        [JsonIgnore]
        public Role? Role { get; set; }

        public string Status { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? lastUpdated { get; set; }

        [JsonIgnore] 
        public bool IsAdmin => Role?.Name == "Admin";

        public void CreatePasswordHash(string password)
        {
            using (var hmac = new System.Security.Cryptography.HMACSHA512())
            {
                this.PasswordSalt = hmac.Key;
                this.PasswordHash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            }
        }
    }
}
