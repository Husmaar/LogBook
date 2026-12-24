namespace LogBook.Core.Data
{
    using System;

    public partial class Permissions
    {
        public long PermissionId { get; set; }
        public long PermissionTypeId { get; set; }
        public long MemberNumber { get; set; }
        public DateTime CreatedAt { get; set; }

        public virtual Rowers Rowers { get; set; } = null!;
        public virtual PermissionTypes PermissionTypes { get; set; } = null!;
    }
}
