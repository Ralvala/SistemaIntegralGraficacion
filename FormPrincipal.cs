namespace SistemaIntegralGraficacion
{
    public partial class FormPrincipal : Form
    {
        public FormPrincipal()
        {
            InitializeComponent();

            var colores = new Modulos.ModuloColores { Dock = DockStyle.Fill };
            tabColores.Controls.Add(colores);
        }

        private void tabColores_Click(object sender, EventArgs e)
        {
        }
    }
}