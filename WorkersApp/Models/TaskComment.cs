using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace WorkersApp.Models
{
    public class TaskComment
    {
        public int Id { get; set; }

        [Required]
        public int TaskItemId { get; set; }

        [ForeignKey("TaskItemId")]
        public TaskItem TaskItem { get; set; } = null!;

        [Required]
        public string AuthorId { get; set; } = string.Empty;

        [ForeignKey(nameof(AuthorId))]
        public IdentityUser Author { get; set; } = null!;

        [Required]
        [StringLength(500)]
        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
