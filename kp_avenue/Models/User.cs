namespace kp_avenue.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; } // "Admin" или "User"
        public int? ClientId { get; set; }
        public bool IsActive { get; set; } = true;
    }
}