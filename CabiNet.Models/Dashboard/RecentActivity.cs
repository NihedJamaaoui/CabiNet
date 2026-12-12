using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Models.Dashboard
{
    //représente une activité effectuée dans l'application.
    public class RecentActivity
    {
        public int ActivityId { get; set; }

        public string UserName { get; set; }

        public string ActionName { get; set; }

        public string Description { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
