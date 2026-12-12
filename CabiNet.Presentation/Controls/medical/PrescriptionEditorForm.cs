using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Business.Services;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controls.Medical
{
    internal class PrescriptionEditorForm : Form
    {
        private readonly int _userId;
        private readonly PrescriptionService _service;

        private ComboBox _patient, _consultation, _medication;
        private ComboBox _dosageUnit, _frequencyUnit, _durationUnit, _quantityUnit;
        private TextBox _dosageValue, _frequencyValue, _durationValue, _quantityValue;
        private TextBox _generalInstructions, _itemInstructions;
        private DataGridView _itemsGrid;
        private List<Patient> _patients;
        private List<Consultation> _consultations;
        private List<Medication> _medications;
        private readonly List<PrescriptionItem> _items = new List<PrescriptionItem>();

        private readonly Color Navy = Color.FromArgb(25, 52, 82);
        private readonly Color Teal = Color.FromArgb(25, 132, 153);

        public PrescriptionEditorForm(int userId, PrescriptionService service)
        {
            _userId = userId;
            _service = service ?? throw new ArgumentNullException("service");

            Text = "Nouvelle ordonnance";
            Width = 1160;
            Height = 850;
            MinimumSize = new Size(1050, 760);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(244, 247, 250);
            Font = new Font("Segoe UI", 9F);

            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                AutoScroll = true
            };
            Controls.Add(root);

            root.Controls.Add(new Label
            {
                Text = "Créer une ordonnance",
                Left = 8,
                Top = 5,
                Width = 800,
                Height = 42,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Navy
            });

            AddLabel(root, "Patient", 8, 58, 400);
            _patient = new ComboBox
            {
                Left = 8,
                Top = 82,
                Width = 490,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FormattingEnabled = true
            };
            _patient.SelectedIndexChanged += (s, e) => LoadConsultations();
            root.Controls.Add(_patient);

            AddLabel(root, "Consultation terminée (obligatoire)", 520, 58, 500);
            _consultation = new ComboBox
            {
                Left = 520,
                Top = 82,
                Width = 590,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FormattingEnabled = true
            };
            root.Controls.Add(_consultation);

            root.Controls.Add(new Label
            {
                Text = "Médicaments prescrits",
                Left = 8,
                Top = 135,
                Width = 500,
                Height = 30,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Navy
            });

            AddLabel(root, "Médicament", 8, 175, 430);
            _medication = new ComboBox
            {
                Left = 8,
                Top = 199,
                Width = 430,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FormattingEnabled = true
            };
            root.Controls.Add(_medication);

            AddLabel(root, "Dosage (valeur)", 455, 175, 145);
            _dosageValue = NumericTextBox(455, 199, 85);
            root.Controls.Add(_dosageValue);
            _dosageUnit = UnitCombo(545, 199, 115,
                "mg", "µg", "g", "ml", "comprimé(s)", "gélule(s)", "goutte(s)", "sachet(s)", "unité(s)");
            root.Controls.Add(_dosageUnit);

            AddLabel(root, "Nombre de prises", 675, 175, 180);
            _frequencyValue = NumericTextBox(675, 199, 55);
            root.Controls.Add(_frequencyValue);
            _frequencyUnit = UnitCombo(735, 199, 150,
                "fois par jour", "fois par semaine", "fois par mois");
            root.Controls.Add(_frequencyUnit);

            AddLabel(root, "Durée", 900, 175, 100);
            _durationValue = NumericTextBox(900, 199, 65);
            root.Controls.Add(_durationValue);
            _durationUnit = UnitCombo(970, 199, 140, "jours", "semaines", "mois");
            root.Controls.Add(_durationUnit);

            AddLabel(root, "Quantité totale à délivrer", 8, 245, 260);
            _quantityValue = NumericTextBox(8, 269, 100);
            root.Controls.Add(_quantityValue);
            _quantityUnit = UnitCombo(115, 269, 150,
                "comprimés", "gélules", "ml", "gouttes", "sachets", "ampoules", "flacons", "unités", "tubes");
            root.Controls.Add(_quantityUnit);

            AddLabel(root, "Instructions particulières (pour ce médicament)", 285, 245, 500);
            _itemInstructions = new TextBox
            {
                Left = 285,
                Top = 269,
                Width = 600,
                Height = 30,
                MaxLength = 500
            };
            root.Controls.Add(_itemInstructions);

            var add = Button("Ajouter le médicament", 900, 265, 210);
            add.Click += (s, e) => AddItem();
            root.Controls.Add(add);

            var hint = new Label
            {
                Text = "Exemple de saisie : dosage 1 comprimé • fréquence 2 fois par jour • durée 5 jours • quantité totale 10 comprimés",
                Left = 8,
                Top = 310,
                Width = 1100,
                Height = 25,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic)
            };
            root.Controls.Add(hint);

            _itemsGrid = new DataGridView
            {
                Left = 8,
                Top = 345,
                Width = 1102,
                Height = 205,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                EnableHeadersVisualStyles = false
            };
            _itemsGrid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            _itemsGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            _itemsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _itemsGrid.Columns.Add("Medication", "Médicament");
            _itemsGrid.Columns.Add("Dosage", "Dosage");
            _itemsGrid.Columns.Add("Frequency", "Fréquence");
            _itemsGrid.Columns.Add("Duration", "Durée");
            _itemsGrid.Columns.Add("Quantity", "Quantité totale");
            root.Controls.Add(_itemsGrid);

            var remove = Button("Retirer la ligne sélectionnée", 8, 560, 250);
            remove.Click += (s, e) => RemoveItem();
            root.Controls.Add(remove);

            AddLabel(root, "Instructions générales / conseils au patient (pour toute l'ordonnance)", 8, 610, 800);
            _generalInstructions = new TextBox
            {
                Left = 8,
                Top = 635,
                Width = 1102,
                Height = 75,
                Multiline = true,
                MaxLength = 1000,
                ScrollBars = ScrollBars.Vertical
            };
            root.Controls.Add(_generalInstructions);

            var close = Button("Fermer", 760, 730, 140);
            close.Click += (s, e) => Close();
            root.Controls.Add(close);

            var save = Button("Enregistrer l'ordonnance", 910, 730, 200);
            save.Click += (s, e) => SavePrescription();
            root.Controls.Add(save);
        }

        private static void AddLabel(Control parent, string text, int left, int top, int width)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Left = left,
                Top = top,
                Width = width,
                Height = 22,
                ForeColor = Color.FromArgb(65, 75, 85)
            });
        }

        private static TextBox NumericTextBox(int left, int top, int width)
        {
            return new TextBox
            {
                Left = left,
                Top = top,
                Width = width,
                Height = 28,
                MaxLength = 12
            };
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // PrescriptionEditorForm
            // 
            this.ClientSize = new System.Drawing.Size(282, 253);
            this.Name = "PrescriptionEditorForm";
            this.Load += new System.EventHandler(this.PrescriptionEditorForm_Load);
            this.ResumeLayout(false);

        }

        private void PrescriptionEditorForm_Load(object sender, EventArgs e)
        {

        }

        private static ComboBox UnitCombo(int left, int top, int width, params string[] values)
        {
            var combo = new ComboBox
            {
                Left = left,
                Top = top,
                Width = width,
                Height = 28,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            combo.Items.AddRange(values.Cast<object>().ToArray());
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            return combo;
        }

        private Button Button(string text, int left, int top, int width)
        {
            return new Button
            {
                Text = text,
                Left = left,
                Top = top,
                Width = width,
                Height = 36,
                BackColor = Teal,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
        }

        private void LoadData()
        {
            try
            {
                _patients = _service.GetPatients(_userId);
                _patient.DataSource = _patients;
                _patient.Format += (s, e) =>
                {
                    var patient = e.ListItem as Patient;
                    if (patient != null)
                        e.Value = patient.LastName + " " + patient.FirstName + " — " + patient.MedicalRecordNumber;
                };
                _patient.ValueMember = "PatientId";

                _medications = _service.GetMedications(_userId);
                _medication.DataSource = _medications;
                _medication.Format += (s, e) =>
                {
                    var medication = e.ListItem as Medication;
                    if (medication != null)
                        e.Value = medication.Name + " " + medication.Strength + " (" + medication.Form + ")";
                };
                _medication.ValueMember = "MedicationId";

                if (_patient.Items.Count > 0)
                    _patient.SelectedIndex = 0;
                else
                    _consultation.Items.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Chargement", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadConsultations()
        {
            var patient = _patient.SelectedItem as Patient;
            if (patient == null) return;

            try
            {
                _consultations = _service.GetCompletedConsultations(_userId, patient.PatientId);
                _consultation.DataSource = null;
                _consultation.DataSource = _consultations;
                _consultation.Format += (s, e) =>
                {
                    var consultation = e.ListItem as Consultation;
                    if (consultation != null)
                        e.Value = consultation.ConsultationDate.ToString("dd/MM/yyyy HH:mm") + " — " + consultation.Reason;
                };
                _consultation.ValueMember = "ConsultationId";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Consultations", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static bool IsPositiveDecimal(string value)
        {
            decimal parsed;
            return decimal.TryParse(value, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.CurrentCulture, out parsed) && parsed > 0;
        }

        private static bool IsPositiveInteger(string value)
        {
            int parsed;
            return int.TryParse(value, out parsed) && parsed > 0;
        }

        private void AddItem()
        {
            var medication = _medication.SelectedItem as Medication;
            if (medication == null)
            {
                MessageBox.Show("Aucun médicament actif dans le catalogue.", "Médicament", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!IsPositiveDecimal(_dosageValue.Text))
            {
                MessageBox.Show("Saisissez un dosage numérique supérieur à zéro.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _dosageValue.Focus();
                return;
            }
            if (!IsPositiveInteger(_frequencyValue.Text))
            {
                MessageBox.Show("Saisissez une fréquence entière supérieure à zéro.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _frequencyValue.Focus();
                return;
            }
            if (!IsPositiveInteger(_durationValue.Text))
            {
                MessageBox.Show("Saisissez une durée entière supérieure à zéro.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _durationValue.Focus();
                return;
            }
            if (!IsPositiveInteger(_quantityValue.Text))
            {
                MessageBox.Show("Saisissez une quantité totale entière supérieure à zéro.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _quantityValue.Focus();
                return;
            }
            if (_items.Any(i => i.MedicationId == medication.MedicationId))
            {
                MessageBox.Show("Ce médicament est déjà présent. Retirez sa ligne avant de l'ajouter à nouveau.", "Médicament en double", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Les champs structurés sont conservés dans les colonnes texte existantes.
            // Aucune migration SQL n'est nécessaire : l'unité fait partie de la valeur.
            string dosage = _dosageValue.Text.Trim() + " " + _dosageUnit.SelectedItem;
            string frequency = _frequencyValue.Text.Trim() + " " + _frequencyUnit.SelectedItem;
            string duration = _durationValue.Text.Trim() + " " + _durationUnit.SelectedItem;
            string quantity = _quantityValue.Text.Trim() + " " + _quantityUnit.SelectedItem;

            _items.Add(new PrescriptionItem
            {
                MedicationId = medication.MedicationId,
                Dosage = dosage,
                Frequency = frequency,
                Duration = duration,
                Quantity = quantity,
                Instructions = string.IsNullOrWhiteSpace(_itemInstructions.Text)
                    ? null : _itemInstructions.Text.Trim()
            });

            _itemsGrid.Rows.Add(
                medication.Name + " " + medication.Strength + " (" + medication.Form + ")",
                dosage, frequency, duration, quantity);

            _dosageValue.Clear();
            _frequencyValue.Clear();
            _durationValue.Clear();
            _quantityValue.Clear();
            _itemInstructions.Clear();
            _dosageValue.Focus();
        }

        private void RemoveItem()
        {
            if (_itemsGrid.CurrentRow == null) return;
            int index = _itemsGrid.CurrentRow.Index;
            if (index >= 0 && index < _items.Count)
            {
                _items.RemoveAt(index);
                _itemsGrid.Rows.RemoveAt(index);
            }
        }

        private void SavePrescription()
        {
            var patient = _patient.SelectedItem as Patient;
            var consultation = _consultation.SelectedItem as Consultation;

            if (patient == null || consultation == null)
            {
                MessageBox.Show("Sélectionnez un patient et une consultation terminée.", "Ordonnance", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_items.Count == 0)
            {
                MessageBox.Show("Ajoutez au moins un médicament avant d'enregistrer l'ordonnance.", "Ordonnance", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int id = _service.Create(_userId, patient.PatientId, consultation.ConsultationId,
                    _generalInstructions.Text, _items);

                MessageBox.Show("Ordonnance N° " + id + " enregistrée avec succès.", "CabiNet AI",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Enregistrement", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    internal class MedicationCatalogForm : Form
    {
        private readonly int _userId;
        private readonly PrescriptionService _service;
        private TextBox _name, _ingredient, _form, _strength;
        private DataGridView _grid;
        private List<Medication> _catalog = new List<Medication>();

        public MedicationCatalogForm(int userId, PrescriptionService service)
        {
            _userId = userId; _service = service;
            Text = "Catalogue des médicaments"; Width = 850; Height = 650;
            StartPosition = FormStartPosition.CenterParent; MinimumSize = new Size(760, 560);
            BackColor = Color.White;
            Build();
            Load += (s, e) => RefreshCatalog();
        }

        private void Build()
        {
            Controls.Add(new Label
            {
                Text = "Catalogue des médicaments",
                Left = 20,
                Top = 15,
                Width = 700,
                Height = 32,
                Font = new Font("Segoe UI", 17, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 52, 82)
            });
            _grid = new DataGridView
            {
                Left = 20,
                Top = 58,
                Width = 790,
                Height = 300,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White
            };
            _grid.Columns.Add("MedicationId", "ID");
            _grid.Columns.Add("Name", "Nom");
            _grid.Columns.Add("Ingredient", "Principe actif");
            _grid.Columns.Add("Form", "Forme");
            _grid.Columns.Add("Strength", "Dosage");
            _grid.Columns.Add("Active", "Actif");
            Controls.Add(_grid);

            Controls.Add(new Label
            {
                Text = "Ajouter un médicament au catalogue",
                Left = 20,
                Top = 375,
                Width = 600,
                Height = 25,
                Font = new Font("Segoe UI", 12, FontStyle.Bold)
            });
            string[] labels = { "Nom commercial", "Principe actif", "Forme", "Dosage / concentration" };
            TextBox[] fields = new TextBox[4];
            for (int i = 0; i < labels.Length; i++)
            {
                int x = 20 + (i % 2) * 395;
                int y = 415 + (i / 2) * 65;
                Controls.Add(new Label { Text = labels[i], Left = x, Top = y, Width = 180 });
                fields[i] = new TextBox { Left = x, Top = y + 22, Width = 360 };
                Controls.Add(fields[i]);
            }
            _name = fields[0]; _ingredient = fields[1]; _form = fields[2]; _strength = fields[3];
            var save = new Button
            {
                Text = "Ajouter",
                Left = 650,
                Top = 545,
                Width = 155,
                Height = 35,
                BackColor = Color.FromArgb(25, 132, 153),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            save.Click += (s, e) => Save(); Controls.Add(save);
            var toggle = new Button
            {
                Text = "Activer / désactiver",
                Left = 450,
                Top = 545,
                Width = 185,
                Height = 35,
                BackColor = Color.FromArgb(90, 105, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            toggle.Click += (s, e) => ToggleSelected(); Controls.Add(toggle);
            var close = new Button { Text = "Fermer", Left = 20, Top = 545, Width = 100, Height = 35 };
            close.Click += (s, e) => Close(); Controls.Add(close);
        }

        private void RefreshCatalog()
        {
            try
            {
                _catalog = _service.GetMedicationCatalog(_userId);
                _grid.Rows.Clear();
                foreach (var m in _catalog)
                    _grid.Rows.Add(m.MedicationId, m.Name, m.ActiveIngredient, m.Form, m.Strength, m.IsActive ? "Oui" : "Non");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void Save()
        {
            try
            {
                _service.AddMedication(_userId, new Medication
                {
                    Name = _name.Text,
                    ActiveIngredient = _ingredient.Text,
                    Form = _form.Text,
                    Strength = _strength.Text
                });
                _name.Clear(); _ingredient.Clear(); _form.Clear(); _strength.Clear();
                RefreshCatalog();
                MessageBox.Show("Médicament ajouté au catalogue.");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Catalogue", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void ToggleSelected()
        {
            if (_grid.CurrentRow == null) return;
            int id = Convert.ToInt32(_grid.CurrentRow.Cells[0].Value);
            var med = _catalog.FirstOrDefault(m => m.MedicationId == id);
            if (med == null) return;
            try { _service.SetMedicationActive(_userId, id, !med.IsActive); RefreshCatalog(); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
    }
}
