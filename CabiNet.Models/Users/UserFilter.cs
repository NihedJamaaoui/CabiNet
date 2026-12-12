using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Models.Users
{
    public class UserFilter
    {
        public string SearchText { get; set; }

        public int? RoleId { get; set; }

        // null = tous les comptes
        // true = actifs
        // false = désactivés
        public bool? IsActive { get; set; }

        public UserFilter()
        {
            SearchText = "";
            RoleId = null;
            IsActive = null;
        }
    }
}
