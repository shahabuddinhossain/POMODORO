namespace POMODORO.PPMS.Core.Entities
{
    public class Configuration : BaseEntity
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public string Description { get; set; }

        public Configuration()
        {
            Key = string.Empty;
            Value = string.Empty;
            Description = string.Empty;
        }
    }
}
