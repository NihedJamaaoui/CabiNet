using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Models.Entities
{
    public class RolePermission
    {
        public int RoleId { get; set; }

        public int PermissionId { get; set; }

        public DateTime AssignedAt { get; set; }

        // Informations complémentaires pour l'affichage
        public string PermissionCode { get; set; }

        public string PermissionName { get; set; }

        public string Module { get; set; }
    }
}
