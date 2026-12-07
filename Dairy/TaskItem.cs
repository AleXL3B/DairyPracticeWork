using System;
using System.Runtime.Serialization;

namespace Dairy
{
    [DataContract]
    public class TaskItem
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Title { get; set; }

        [DataMember]
        public string Description { get; set; }

        [DataMember]
        public DateTime DueDate { get; set; }

        [DataMember]
        public string PriorityColor { get; set; }

        [DataMember]
        public string PriorityName { get; set; }

        [DataMember]
        public int PriorityLevel { get; set; } // 1 - Низкий, 2 - Средний, 3 - Высокий, 4 - Критический

        [DataMember]
        public bool IsCompleted { get; set; }

        [DataMember]
        public bool HasReminder { get; set; }

        [DataMember]
        public bool IsReminderShown { get; set; }

        public string FormattedDate
        {
            get { return DueDate.ToString("dd.MM.yyyy в HH:mm"); }
        }

        public TaskItem()
        {
            Id = Guid.NewGuid().ToString();
        }
    }
}
