using System;
namespace MoneyManager.Models { 
    public class Account { public int Id { get; set; } 
    public int UserId { get; set; } 
    public string Name { get; set; }
    public string Type { get; set; } 
    public string CurrencyCode { get; set; } 
    public decimal InitialBalance { get; set; } 
    public decimal CurrentBalance { get; set; }
    public DateTime CreatedAt { get; set; } 
    public bool IsActive { get; set; } } }