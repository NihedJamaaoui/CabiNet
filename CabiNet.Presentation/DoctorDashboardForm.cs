using CabiNet.Models;

namespace CabiNet.Presentation.Forms
{
    public class DoctorDashboardForm : RoleDashboardForm
    {
        public DoctorDashboardForm(UserSession session)
            : base(session, "Espace Médecin")
        {
        }
    }
}