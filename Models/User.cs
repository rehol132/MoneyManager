using System;

namespace MoneyManager.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public decimal MonthlySalary { get; set; }
        public decimal TargetSavings { get; set; }
        public string AvatarPath { get; set; }
        public string ThemePref { get; set; }
    }
}