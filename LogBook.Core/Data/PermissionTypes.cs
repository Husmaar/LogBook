namespace LogBook.Core.Data
{
    using System.Collections.Generic;

    public partial class PermissionTypes
    {
        public PermissionTypes()
        {
            Permissions = new HashSet<Permissions>();
        }

        public long PermissionTypeId { get; set; }
        public string? Name { get; set; }
        public string? ExternalGroup { get; set; }

        public virtual ICollection<Permissions> Permissions { get; set; }
    }
}
