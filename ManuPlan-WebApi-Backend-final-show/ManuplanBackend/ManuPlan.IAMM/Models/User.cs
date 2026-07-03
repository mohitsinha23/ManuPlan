using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.Models
{
    public class User
    {
        public Guid UserId { get; set; } = Guid.NewGuid();
        public string Name { get; set; }
        public string Email { get; set; }
        public UserRoles Role { get; set; }
        public string PasswordHash { get; set; }
        public bool MFAEnabled { get; set; }
        public  UserStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt
        {
            get; set;
        }

    }
}
