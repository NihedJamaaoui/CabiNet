using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Models.Entities
{
    public class Permission
    {
        public int PermissionId { get; set; }

        public string Code { get; set; }

        public string Name { get; set; }

        public string Module { get; set; }

        public string Description { get; set; }

        public bool IsActive { get; set; }
    }
}
