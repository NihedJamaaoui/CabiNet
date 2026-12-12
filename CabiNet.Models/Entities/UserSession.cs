using System;
using System.Collections.Generic;
using System.Linq;

namespace CabiNet.Models
{
    public class UserSession
    {
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string FullName
        {
            get { return ((FirstName ?? "") + " " + (LastName ?? "")).Trim(); }
        }

        public List<string> Permissions { get; set; } = new List<string>();

        public bool HasPermission(string code)
        {
            return !string.IsNullOrWhiteSpace(code)
                && Permissions != null
                && Permissions.Exists(p =>
                    string.Equals(
                        p,
                        code,
                        StringComparison.OrdinalIgnoreCase));
        }
    }
}
