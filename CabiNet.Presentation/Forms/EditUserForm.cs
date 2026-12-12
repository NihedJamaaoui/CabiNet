using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CabiNet.Presentation.Forms
{
    public class EditUserForm : UserEditorForm
    {
        public EditUserForm(int userId)
            : base(true, userId)
        {
        }
    }
}
