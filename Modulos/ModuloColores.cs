using System;
using System.Drawing;
using System.Windows.Forms;
using SistemaIntegralGraficacion.Logica;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloColores : UserControl
    {
        public ModuloColores()
        {
            InitializeComponent();
            cmbModelo.Items.AddRange(new[] { "RGB", "HEX", "HSL", "HSV" });
            cmbModelo.SelectedIndex = 0;
            dgvEquivalencias.Columns.Add("modelo", "Modelo");
            dgvEquivalencias.Columns.Add("valor", "Valor");
        }

        private void ModuloColores_Load(object sender, EventArgs e)
        {
        }

        private void btnConvertir_Click(object sender, EventArgs e)
        {
            try
            {
                // 1) Obtener RGB según el modelo de entrada
                int r, g, b;
                switch (cmbModelo.SelectedItem.ToString())
                {
                    case "RGB":
                        r = int.Parse(txtV1.Text);
                        g = int.Parse(txtV2.Text);
                        b = int.Parse(txtV3.Text);
                        break;
                    case "HEX":
                        (r, g, b) = ConversorColores.HexARgb(txtHex.Text);
                        break;
                    case "HSL":
                        (r, g, b) = ConversorColores.HslARgb(
                            double.Parse(txtV1.Text), double.Parse(txtV2.Text),
                            double.Parse(txtV3.Text));
                        break;
                    default: // HSV
                        (r, g, b) = ConversorColores.HsvARgb(
                            double.Parse(txtV1.Text), double.Parse(txtV2.Text),
                            double.Parse(txtV3.Text));
                        break;
                }

                if (r < 0 || r > 255 || g < 0 || g > 255 || b < 0 || b > 255)
                    throw new ArgumentException("RGB debe estar entre 0 y 255.");

                // 2) Calcular todos los modelos
                string hex = ConversorColores.RgbAHex(r, g, b);
                var hsl = ConversorColores.RgbAHsl(r, g, b);
                var hsv = ConversorColores.RgbAHsv(r, g, b);

                // 3) Mostrar resultados (el HEX siempre)
                lblHexResultado.Text = "HEX: " + hex;
                pnlMuestra.BackColor = Color.FromArgb(r, g, b);

                dgvEquivalencias.Rows.Clear();
                dgvEquivalencias.Rows.Add("RGB", $"({r}, {g}, {b})");
                dgvEquivalencias.Rows.Add("HEX", hex);
                dgvEquivalencias.Rows.Add("HSL", $"({hsl.h:F1}°, {hsl.s:F1}%, {hsl.l:F1}%)");
                dgvEquivalencias.Rows.Add("HSV", $"({hsv.h:F1}°, {hsv.s:F1}%, {hsv.v:F1}%)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Entrada inválida: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}