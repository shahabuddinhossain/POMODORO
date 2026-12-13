using System.Collections.Generic;

namespace POMODORO.PPMS.Core.Entities
{
    public class Role : BaseEntity
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public System.Collections.Generic.ICollection<Permission> Permissions { get; set; }

        public Role()
        {
            Name = string.Empty;
            Description = string.Empty;
            Permissions = new System.Collections.Generic.List<Permission>();
        }
    }
}
