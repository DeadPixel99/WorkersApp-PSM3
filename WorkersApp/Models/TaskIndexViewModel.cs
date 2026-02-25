using System.Collections.Generic;

namespace WorkersApp.Models
{
    public class TaskIndexViewModel
    {
        public IEnumerable<TaskItem> Tasks { get; set; } = new List<TaskItem>();
        public IEnumerable<TaskItem> ReviewTasks { get; set; } = new List<TaskItem>();
        public int UnclosedAssignedCount { get; set; }
        public int UnclosedReviewCount { get; set; }
        public int TotalAssignedCount { get; set; }
        public string Filter { get; set; } = string.Empty;
    }
}
