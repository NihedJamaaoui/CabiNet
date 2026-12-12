
using System;
using System.Drawing;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models;

namespace CabiNet.Presentation.Forms
{
    public class LoginForm : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;
        private Label lblError;

        private readonly AuthenticationService _authService;

        public UserSession AuthenticatedUser { get; private set; }

        public LoginForm()
        {
            _authService = new AuthenticationService();
            InitializeLoginForm();
        }

        private void InitializeLoginForm()
        {
            Text = "CabiNet - Connexion";
            Size = new Size(480, 560);
            MinimumSize = new Size(480, 560);
            MaximumSize = new Size(480, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(244, 247, 250);
            Font = new Font("Segoe UI", 10);

            Label title = new Label
            {
                Text = "CabiNet",
                Font = new Font("Segoe UI", 27, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 43, 74),
                AutoSize = true,
                Location = new Point(125, 55)
            };

            Label subtitle = new Label
            {
                Text = "Connectez-vous à votre espace",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(100, 116, 139),
                AutoSize = true,
                Location = new Point(115, 112)
            };

            Label lblUsername = new Label
            {
                Text = "Nom d'utilisateur",
                Location = new Point(55, 180),
                AutoSize = true
            };

            txtUsername = new TextBox
            {
                Location = new Point(55, 210),
                Size = new Size(350, 38),
                Font = new Font("Segoe UI", 11)
            };

            Label lblPassword = new Label
            {
                Text = "Mot de passe",
                Location = new Point(55, 270),
                AutoSize = true
            };

            txtPassword = new TextBox
            {
                Location = new Point(55, 300),
                Size = new Size(350, 38),
                Font = new Font("Segoe UI", 11),
                UseSystemPasswordChar = true
            };

            btnLogin = new Button
            {
                Text = "Se connecter",
                Location = new Point(55, 370),
                Size = new Size(350, 48),
                BackColor = Color.FromArgb(22, 125, 154),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += BtnLogin_Click;

            lblError = new Label
            {
                Location = new Point(55, 430),
                Size = new Size(350, 40),
                ForeColor = Color.Firebrick,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Controls.AddRange(new Control[]
            {
                title,
                subtitle,
                lblUsername,
                txtUsername,
                lblPassword,
                txtPassword,
                btnLogin,
                lblError
            });

            AcceptButton = btnLogin;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            lblError.Text = "";

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
            {
                lblError.Text = "Veuillez remplir tous les champs.";
                return;
            }

            try
            {
                btnLogin.Enabled = false;

                UserSession session =
                    _authService.Authenticate(username, password);

                if (session == null)
                {
                    lblError.Text =
                        "Identifiants incorrects ou compte désactivé.";
                    return;
                }

                AuthenticatedUser = session;
                
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception)
            {
                lblError.Text =
                    "Impossible de se connecter. Vérifiez la base de données.";
            }
            finally
            {
                btnLogin.Enabled = true;
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // LoginForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "LoginForm";
            this.Load += new System.EventHandler(this.LoginForm_Load);
            this.ResumeLayout(false);

        }

        private void LoginForm_Load(object sender, EventArgs e)
        {

        }
    }
}
