using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ManuPlan.IAM.Enums
{
    public enum AuditActions
    {
        Created,
        Updated,
        Deleted,
        Login,
        Logout,
        PasswordChanged,
        RoleChanged,
        StatusChanged
    }
}
