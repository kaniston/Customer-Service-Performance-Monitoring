
using System.ComponentModel.DataAnnotations;

namespace HyundaiPerformanceMonitoring.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Enter Employee ID or Email")]
        public string EmployeeIdOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select your role")]
        public string SelectedRole { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
