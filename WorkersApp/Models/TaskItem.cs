using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace WorkersApp.Models
{
    public class TaskItem
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime? DueDate { get; set; }

        [Required]
        public IdentityUser Creator { get; set; } = null!;

        public string? AssigneeId { get; set; }

        [ForeignKey(nameof(AssigneeId))]
        public IdentityUser? Assignee { get; set; }

        public string? ReviewerId { get; set; }

        [ForeignKey(nameof(ReviewerId))]
        public IdentityUser? Reviewer { get; set; }

        public TaskStatus Status { get; set; } = TaskStatus.New;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public List<SubTask> SubTasks { get; set; } = new();

        public List<TaskComment> Comments { get; set; } = new();

        public List<TaskAttachment> Attachments { get; set; } = new();
    }
}
