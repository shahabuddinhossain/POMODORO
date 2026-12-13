namespace POMODORO.PPMS.Core.Entities
{
    public class Department : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Code { get; set; }

        public Department()
        {
            Name = string.Empty;
            Description = string.Empty;
            Code = string.Empty;
        }
    }
}
