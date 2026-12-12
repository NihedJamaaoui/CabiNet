
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using CabiNet.Models.DTOs;

namespace CabiNet.Presentation.Controls.Medical
{
    /// <summary>
    /// Graphique médical GDI+.
    /// L'axe X représente le temps réel et l'axe Y les valeurs mesurées.
    /// Chaque mesure est représentée par un point identifiable.
    /// </summary>
    internal sealed class TrendChartView : Control
    {
        private List<PatientMeasurementRow> _points =
            new List<PatientMeasurementRow>();

        private readonly Color _navy = Color.FromArgb(25, 52, 82);
        private readonly Color _teal = Color.FromArgb(25, 132, 153);
        private readonly Color _muted = Color.FromArgb(100, 116, 139);
        private readonly Color _grid = Color.FromArgb(230, 235, 240);

        public TrendChartView()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            ForeColor = _navy;
            Font = new Font("Segoe UI", 9F);
            MinimumSize = new Size(400, 230);
            ResizeRedraw = true;
        }

        /// <summary>
        /// Charge les mesures et les trie chronologiquement.
        /// </summary>
        public void SetData(IEnumerable<PatientMeasurementRow> points)
        {
            _points = points == null
                ? new List<PatientMeasurementRow>()
                : points
                    .Where(x => x != null)
                    .OrderBy(x => x.RecordedAt)
                    .ToList();

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint =
                System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            g.Clear(Color.White);

            using (var titleFont = new Font(
                "Segoe UI", 10F, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(_navy))
            using (var mutedBrush = new SolidBrush(_muted))
            {
                string title = _points.Count == 0
                    ? "Évolution des mesures"
                    : "Évolution — " + _points[0].MeasurementName;

                g.DrawString(title, titleFont, titleBrush, 16, 12);

                if (_points.Count == 0)
                {
                    g.DrawString(
                        "Aucune donnée disponible pour ce type de mesure.",
                        Font, mutedBrush, 18, 55);
                    return;
                }

                if (_points.Count == 1)
                {
                    DrawSinglePoint(g, _points[0], titleBrush, mutedBrush);
                    return;
                }

                DrawChart(g);
            }
        }

        /// <summary>
        /// Affiche une mesure unique sans créer une fausse tendance.
        /// </summary>
        private void DrawSinglePoint(
            Graphics g,
            PatientMeasurementRow point,
            Brush titleBrush,
            Brush mutedBrush)
        {
            float centerX = Width / 2f;
            float centerY = Height / 2f;

            using (var pointBrush = new SolidBrush(_teal))
            using (var valueFont = new Font(
                "Segoe UI", 13F, FontStyle.Bold))
            using (var dateFont = new Font("Segoe UI", 9F))
            {
                g.FillEllipse(
                    pointBrush,
                    centerX - 7,
                    centerY - 7,
                    14,
                    14);

                string value = point.Value.ToString("0.###")
                    + " " + (point.Unit ?? "");

                SizeF valueSize = g.MeasureString(value, valueFont);

                g.DrawString(
                    value,
                    valueFont,
                    titleBrush,
                    centerX - valueSize.Width / 2,
                    centerY - 38);

                string date = point.RecordedAt.ToString(
                    "dd/MM/yyyy HH:mm");

                SizeF dateSize = g.MeasureString(date, dateFont);

                g.DrawString(
                    date,
                    dateFont,
                    mutedBrush,
                    centerX - dateSize.Width / 2,
                    centerY + 18);
            }
        }

        /// <summary>
        /// Dessine le graphique avec une échelle temporelle réelle.
        /// </summary>
        private void DrawChart(Graphics g)
        {
            float left = 72;
            float right = Math.Max(left + 80, Width - 28);
            float top = 55;
            float bottom = Math.Max(top + 70, Height - 76);

            DateTime minDate = _points.Min(x => x.RecordedAt);
            DateTime maxDate = _points.Max(x => x.RecordedAt);

            decimal minValue = _points.Min(x => x.Value);
            decimal maxValue = _points.Max(x => x.Value);

            decimal valueRange = maxValue - minValue;

            // Ajoute une marge verticale pour mieux distinguer les points.
            decimal padding = valueRange == 0
                ? Math.Max(Math.Abs(maxValue) * 0.05m, 1m)
                : valueRange * 0.18m;

            minValue -= padding;
            maxValue += padding;

            // Si plusieurs mesures ont exactement le même horodatage,
            // on les place au même X, conformément à l'échelle temporelle.
            long timeRange = maxDate.Ticks - minDate.Ticks;

            using (var gridPen = new Pen(_grid, 1))
            using (var axisPen = new Pen(Color.FromArgb(170, 180, 190), 1))
            using (var linePen = new Pen(_teal, 2.8F))
            using (var pointBrush = new SolidBrush(_teal))
            using (var pointBorder = new Pen(Color.White, 2))
            using (var valueBrush = new SolidBrush(_navy))
            using (var labelBrush = new SolidBrush(_muted))
            using (var labelFont = new Font("Segoe UI", 8F))
            using (var valueFont = new Font(
                "Segoe UI", 8F, FontStyle.Bold))
            {
                // Grille horizontale et graduations de l'axe Y.
                for (int i = 0; i <= 4; i++)
                {
                    float y = top + (bottom - top) * i / 4f;

                    decimal tick = maxValue -
                        (maxValue - minValue) * i / 4m;

                    g.DrawLine(gridPen, left, y, right, y);

                    string label = tick.ToString("0.##");

                    SizeF size = g.MeasureString(label, labelFont);

                    g.DrawString(
                        label,
                        labelFont,
                        labelBrush,
                        left - size.Width - 9,
                        y - size.Height / 2);
                }

                // Axes.
                g.DrawLine(axisPen, left, top, left, bottom);
                g.DrawLine(axisPen, left, bottom, right, bottom);

                // Unité sur l'axe Y.
                string unit = _points[0].Unit ?? "";

                g.DrawString(
                    unit,
                    labelFont,
                    labelBrush,
                    10,
                    top - 18);

                // Conversion d'une date en position horizontale.
                Func<DateTime, float> getX = date =>
                {
                    if (timeRange == 0)
                        return (left + right) / 2f;

                    double ratio =
                        (double)(date.Ticks - minDate.Ticks)
                        / timeRange;

                    return left + (float)ratio * (right - left);
                };

                // Conversion d'une valeur en position verticale.
                Func<decimal, float> getY = value =>
                {
                    return bottom -
                        (float)((value - minValue) /
                        (maxValue - minValue)) *
                        (bottom - top);
                };

                // Dessin de la ligne reliant les mesures.
                PointF[] chartPoints = _points
                    .Select(p => new PointF(
                        getX(p.RecordedAt),
                        getY(p.Value)))
                    .ToArray();

                if (chartPoints.Length >= 2)
                    g.DrawLines(linePen, chartPoints);

                // Affichage des marqueurs et des valeurs.
                for (int i = 0; i < _points.Count; i++)
                {
                    var point = _points[i];

                    float x = chartPoints[i].X;
                    float y = chartPoints[i].Y;

                    // Point plus grand et contour blanc.
                    g.FillEllipse(
                        pointBrush,
                        x - 6,
                        y - 6,
                        12,
                        12);

                    g.DrawEllipse(
                        pointBorder,
                        x - 6,
                        y - 6,
                        12,
                        12);

                    // Valeur exacte au-dessus du point.
                    string valueText = point.Value.ToString("0.###");

                    SizeF valueSize =
                        g.MeasureString(valueText, valueFont);

                    float valueX = x - valueSize.Width / 2f;

                    // Évite de couper les valeurs aux extrémités.
                    valueX = Math.Max(
                        left,
                        Math.Min(valueX, right - valueSize.Width));

                    float valueY = y - 24;

                    if (valueY < top - 2)
                        valueY = y + 10;

                    g.DrawString(
                        valueText,
                        valueFont,
                        valueBrush,
                        valueX,
                        valueY);
                }

                // Dates et heures sur l'axe X.
                // On espace les étiquettes si la fenêtre est étroite,
                // sans modifier la position réelle des points.
                int labelStep = Math.Max(
                    1,
                    (int)Math.Ceiling(
                        _points.Count / Math.Max(1, (right - left) / 105f)));

                var displayedIndexes = new HashSet<int>();

                for (int i = 0; i < _points.Count; i += labelStep)
                    displayedIndexes.Add(i);

                displayedIndexes.Add(_points.Count - 1);

                foreach (int i in displayedIndexes.OrderBy(x => x))
                {
                    var point = _points[i];

                    float x = chartPoints[i].X;

                    string dateText = point.RecordedAt.ToString(
                        "dd/MM/yy HH:mm");

                    SizeF textSize =
                        g.MeasureString(dateText, labelFont);

                    float labelX = x - textSize.Width / 2f;

                    labelX = Math.Max(
                        left,
                        Math.Min(labelX, right - textSize.Width));

                    g.DrawLine(
                        axisPen,
                        x,
                        bottom,
                        x,
                        bottom + 4);

                    g.DrawString(
                        dateText,
                        labelFont,
                        labelBrush,
                        labelX,
                        bottom + 9);
                }
            }
        }
    }
}
