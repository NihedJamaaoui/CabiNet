using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models;
using CabiNet.Presentation.Controllers;

namespace CabiNet.Presentation.Forms
{
    public sealed class MedicalNotificationForm : Form
    {
        private readonly UserSession _session;
        private readonly MedicalNotificationController _controller;
        private readonly DataGridView _grid;
        private readonly Label _summary;

        public MedicalNotificationForm(UserSession session)
        {
            if (session == null) throw new ArgumentNullException("session");
            _session = session;
            _controller = new MedicalNotificationController(session.UserId);

            Text = "Notifications médicales";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 560);
            MinimumSize = new Size(760, 440);
            BackColor = Color.FromArgb(244, 247, 250);
            Font = new Font("Segoe UI", 9F);

            var header = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.White, Padding = new Padding(18, 10, 18, 8) };
            var title = new Label { Text = "Centre de notifications", Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 17F, FontStyle.Bold), ForeColor = Color.FromArgb(25, 52, 82) };
            _summary = new Label { Dock = DockStyle.Top, Height = 22, ForeColor = Color.FromArgb(100, 116, 139) };
            header.Controls.Add(_summary);
            header.Controls.Add(title);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false, BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CreatedAt", HeaderText = "Date", FillWeight = 22, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm" } });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Title", HeaderText = "Notification", FillWeight = 28 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Message", HeaderText = "Détail", FillWeight = 40 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "IsRead", HeaderText = "État", FillWeight = 10 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "NotificationId", DataPropertyName = "NotificationId", Visible = false });

            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10), BackColor = Color.White };
            var close = new Button { Text = "Fermer", Width = 100, Height = 32, DialogResult = DialogResult.Cancel };
            var readAll = new Button { Text = "Tout marquer comme lu", Width = 170, Height = 32, BackColor = Color.FromArgb(25, 132, 153), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            readAll.FlatAppearance.BorderSize = 0;
            readAll.Click += (s, e) => { _controller.MarkAllAsRead(); Reload(); };
            footer.Controls.Add(close);
            footer.Controls.Add(readAll);

            Controls.Add(_grid);
            Controls.Add(footer);
            Controls.Add(header);
            CancelButton = close;

            _grid.CellClick += (s, e) =>
{
    if (e.RowIndex < 0) return;

    var id = _grid.Rows[e.RowIndex]
        .Cells["NotificationId"].Value;

    long notificationId;

    if (id == null ||
        !Int64.TryParse(id.ToString(), out notificationId))
        return;

    try
    {
        using (var detailsForm =
            new MedicalAlertDetailsForm(_controller, notificationId))
        {
            var result = detailsForm.ShowDialog(this);

            if (result == DialogResult.OK)
            {
                Reload();
            }
            else
            {
                Reload();
            }
        }
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            "Impossible d'ouvrir les détails :\n" + ex.Message,
            "Erreur",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
};
            Reload();
        }

        private void Reload()
        {
            var items = _controller.Load();
            _grid.DataSource = items.Select(x => new
            {
                NotificationId = x.MedicalNotificationId,
                CreatedAt = x.CreatedAt,
                Title = x.Title,
                Message = x.Message,
                IsRead = x.IsRead ? "Lue" : "Non lue"
            }).ToList();

            _summary.Text = _controller.CountUnread() + " notification(s) non lue(s)";
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // MedicalNotificationForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "MedicalNotificationForm";
            this.Load += new System.EventHandler(this.MedicalNotificationForm_Load);
            this.ResumeLayout(false);

        }

        private void MedicalNotificationForm_Load(object sender, EventArgs e)
        {

        }
    }
}
