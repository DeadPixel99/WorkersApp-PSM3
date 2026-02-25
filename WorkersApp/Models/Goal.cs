using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace WorkersApp.Models
{
    public class Goal
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Precision(18,2)]
        public decimal StartValue { get; set; } = 0;

        [Precision(18,2)]
        public decimal TargetValue { get; set; } = 100;

        [Precision(18,2)]
        public decimal CurrentValue { get; set; } = 0;

        [StringLength(20)]
        public string Unit { get; set; } = "%";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? ReviewerId { get; set; }

        [ForeignKey(nameof(ReviewerId))]
        public IdentityUser? Reviewer { get; set; }

        public string? Feedback { get; set; }

        [Range(1,5)]
        public int? Rating { get; set; }

        public DateTime? DueDate { get; set; }

        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public IdentityUser User { get; set; } = null!;

        public List<SubGoal> SubGoals { get; set; } = new();
    }
}
