using System;

namespace MoneyManager.Models { 
    public class Transaction { 
        public int Id { get; set; } 
        public int UserId { get; set; } 
        public int AccountId { get; set; } 
        public int CategoryId { get; set; } 
        public string Type { get; set; } 
        public decimal Amount { get; set; } 
        public DateTime Date { get; set; } 
        public string Description { get; set; } 
        public DateTime CreatedAt { get; set; } 
    } 
}