namespace POMODORO.PPMS.Core.Entities
{
    public class Permission : BaseEntity
    {
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }

        public Permission()
        {
            Name = string.Empty;
            Code = string.Empty;
            Description = string.Empty;
        }
    }
}
