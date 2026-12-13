namespace POMODORO.PPMS.Core.Entities
{
    public class TaskCategory : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }

        public TaskCategory()
        {
            Name = string.Empty;
            Description = string.Empty;
        }
    }
}
