namespace SistemaIntegralGraficacion
{
    public partial class FormPrincipal : Form
    {
        public FormPrincipal()
        {
            InitializeComponent();

            var colores = new Modulos.ModuloColores { Dock = DockStyle.Fill };
            tabColores.Controls.Add(colores);

            var curvas = new Modulos.ModuloCurvas { Dock = DockStyle.Fill };
            tabCurvas.Controls.Add(curvas);
        }

        private void tabColores_Click(object sender, EventArgs e)
        {
        }
    }
}