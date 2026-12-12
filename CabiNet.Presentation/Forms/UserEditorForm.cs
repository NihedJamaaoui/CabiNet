
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using CabiNet.Business.Services;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Forms
{
    public class UserEditorForm : Form
    {
        protected readonly UserService service;

        protected TextBox firstNameTextBox;
        protected TextBox lastNameTextBox;
        protected TextBox emailTextBox;
        protected TextBox usernameTextBox;
        protected TextBox passwordTextBox;
        protected ComboBox roleComboBox;

        protected CheckBox activeCheckBox;

        protected Button saveButton;
        protected Button cancelButton;

        protected int userId;
        protected bool isEditMode;

        protected Color navyBlue =
            Color.FromArgb(20, 43, 74);

        protected Color medicalBlue =
            Color.FromArgb(22, 125, 154);

        protected Color mutedColor =
            Color.FromArgb(100, 116, 139);

        protected Color backgroundColor =
            Color.FromArgb(244, 247, 250);

        public UserEditorForm(bool editMode, int id = 0)
        {
            service = new UserService();

            isEditMode = editMode;
            userId = id;

            InitializeForm();
        }

        private void InitializeForm()
        {
            Text = isEditMode
                ? "Modifier un utilisateur - CabiNet AI"
                : "Ajouter un utilisateur - CabiNet AI";

            Size = new Size(600, 680);

            MinimumSize = new Size(560, 620);

            StartPosition = FormStartPosition.CenterParent;

            BackColor = backgroundColor;

            Font = new Font("Segoe UI", 9.5F);

            FormBorderStyle = FormBorderStyle.FixedDialog;

            MaximizeBox = false;

            BuildInterface();

            Load += UserEditorForm_Load;
        }

        private void BuildInterface()
        {
            TableLayoutPanel root =
                new TableLayoutPanel();

            root.Dock = DockStyle.Fill;

            root.Padding = new Padding(25);

            root.ColumnCount = 1;
            root.RowCount = 3;

            root.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 75F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100F));

            root.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 65F));

            Controls.Add(root);

            // HEADER
            Panel header = new Panel();

            header.Dock = DockStyle.Fill;

            Label title = new Label();

            title.Text = isEditMode
                ? "Modifier l'utilisateur"
                : "Nouvel utilisateur";

            title.Font = new Font(
                "Segoe UI", 19F, FontStyle.Bold);

            title.ForeColor = navyBlue;

            title.AutoSize = true;

            title.Location = new Point(0, 0);

            header.Controls.Add(title);

            Label subtitle = new Label();

            subtitle.Text =
                "Renseignez les informations du compte.";

            subtitle.ForeColor = mutedColor;

            subtitle.AutoSize = true;

            subtitle.Location = new Point(3, 38);

            header.Controls.Add(subtitle);

            root.Controls.Add(header, 0, 0);

            // FORMULAIRE
            TableLayoutPanel fields =
                new TableLayoutPanel();

            fields.Dock = DockStyle.Fill;

            fields.ColumnCount = 2;
            fields.RowCount = isEditMode ? 6 : 7;

            fields.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 35F));

            fields.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 65F));

            for (int i = 0; i < fields.RowCount; i++)
            {
                fields.RowStyles.Add(
                    new RowStyle(SizeType.Absolute, 58F));
            }

            firstNameTextBox = new TextBox();
            lastNameTextBox = new TextBox();
            emailTextBox = new TextBox();
            usernameTextBox = new TextBox();
            passwordTextBox = new TextBox();

            roleComboBox = new ComboBox();

            roleComboBox.DropDownStyle =
                ComboBoxStyle.DropDownList;

            activeCheckBox = new CheckBox();

            activeCheckBox.Text = "Compte actif";

            activeCheckBox.Checked = true;

            int row = 0;

            AddField(fields, "Prénom", firstNameTextBox, row++);
            AddField(fields, "Nom", lastNameTextBox, row++);
            AddField(fields, "Adresse email", emailTextBox, row++);
            AddField(fields, "Nom d'utilisateur", usernameTextBox, row++);

            if (!isEditMode)
            {
                passwordTextBox.UseSystemPasswordChar = true;

                AddField(
                    fields,
                    "Mot de passe",
                    passwordTextBox,
                    row++
                );
            }

            AddField(fields, "Rôle", roleComboBox, row++);

            if (isEditMode)
            {
                AddField(
                    fields,
                    "Statut",
                    activeCheckBox,
                    row
                );
            }

            root.Controls.Add(fields, 0, 1);

            // BOUTONS
            FlowLayoutPanel buttons =
                new FlowLayoutPanel();

            buttons.Dock = DockStyle.Fill;

            buttons.FlowDirection =
                FlowDirection.RightToLeft;

            buttons.Padding = new Padding(0, 10, 0, 0);

            saveButton = CreateButton(
                isEditMode ? "Enregistrer" : "Créer le compte",
                medicalBlue,
                Color.White
            );

            cancelButton = CreateButton(
                "Annuler",
                Color.FromArgb(226, 232, 240),
                navyBlue
            );

            buttons.Controls.Add(saveButton);
            buttons.Controls.Add(cancelButton);

            root.Controls.Add(buttons, 0, 2);

            saveButton.Click += SaveButton_Click;

            cancelButton.Click += (sender, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
        }

        protected void AddField(
            TableLayoutPanel layout,
            string title,
            Control input,
            int row)
        {
            Label label = new Label();

            label.Text = title;

            label.Dock = DockStyle.Fill;

            label.TextAlign =
                ContentAlignment.MiddleLeft;

            label.ForeColor = navyBlue;

            label.Font = new Font(
                "Segoe UI", 9F, FontStyle.Bold);

            layout.Controls.Add(label, 0, row);

            input.Dock = DockStyle.Fill;

            input.Margin = new Padding(5, 12, 5, 12);

            if (input is TextBox)
            {
                ((TextBox)input).BorderStyle =
                    BorderStyle.FixedSingle;
            }

            layout.Controls.Add(input, 1, row);
        }

        protected Button CreateButton(
            string text,
            Color background,
            Color foreground)
        {
            Button button = new Button();

            button.Text = text;

            button.Size = new Size(145, 38);

            button.BackColor = background;

            button.ForeColor = foreground;

            button.FlatStyle = FlatStyle.Flat;

            button.FlatAppearance.BorderSize = 0;

            button.Font = new Font(
                "Segoe UI", 9F, FontStyle.Bold);

            button.Cursor = Cursors.Hand;

            return button;
        }

        private async void UserEditorForm_Load(
            object sender,
            EventArgs e)
        {
            try
            {
                List<Role> roles = service.GetRoles();

                roleComboBox.DataSource = roles;

                roleComboBox.DisplayMember = "RoleName";

                roleComboBox.ValueMember = "RoleId";

                if (isEditMode)
                {
                    await LoadUserAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de charger les rôles ou l'utilisateur.\n\n" +
                    ex.Message,
                    "Erreur",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                Close();
            }
        }

        private async System.Threading.Tasks.Task LoadUserAsync()
        {
            var user = await service.GetUserByIdAsync(userId);

            firstNameTextBox.Text = user.FirstName;
            lastNameTextBox.Text = user.LastName;
            emailTextBox.Text = user.Email;
            usernameTextBox.Text = user.Username;

            roleComboBox.SelectedValue = user.RoleId;

            activeCheckBox.Checked = user.IsActive;
        }

        private async void SaveButton_Click(
            object sender,
            EventArgs e)
        {
            try
            {
                saveButton.Enabled = false;

                User user = new User
                {
                    UserId = userId,

                    FirstName = firstNameTextBox.Text.Trim(),

                    LastName = lastNameTextBox.Text.Trim(),

                    Email = emailTextBox.Text.Trim(),

                    Username = usernameTextBox.Text.Trim(),

                    RoleId = roleComboBox.SelectedValue == null
                        ? 0
                        : Convert.ToInt32(roleComboBox.SelectedValue),

                    IsActive = isEditMode
                        ? activeCheckBox.Checked
                        : true
                };

                if (isEditMode)
                {
                    await service.UpdateUserAsync(user);

                    // Le statut passe par la méthode métier dédiée.
                    // Cela permet de contrôler le dernier administrateur.
                    await service.SetUserActiveAsync(
                        user.UserId,
                        user.IsActive
                    );
                }
                else
                {
                    await service.AddUserAsync(
                        user,
                        passwordTextBox.Text
                    );
                }

                DialogResult = DialogResult.OK;

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Vérification du formulaire",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
            finally
            {
                if (!IsDisposed)
                    saveButton.Enabled = true;
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // UserEditorForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "UserEditorForm";
            this.Load += new System.EventHandler(this.UserEditorForm_Load_1);
            this.ResumeLayout(false);

        }

        private void UserEditorForm_Load_1(object sender, EventArgs e)
        {

        }
    }
}
