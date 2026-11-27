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

            var imagenes3D = new Modulos.ModuloImagenes3D { Dock = DockStyle.Fill };
            tabImagenes3D.Controls.Add(imagenes3D);

            var subAnimacion = new TabControl { Dock = DockStyle.Fill };
            var pagina3D = new TabPage("Animación 3D");
            pagina3D.Controls.Add(new Modulos.ModuloAnimacion3D { Dock = DockStyle.Fill });
            subAnimacion.TabPages.Add(pagina3D);
            tabAnimacion.Controls.Add(subAnimacion);

            var imagenes2D = new Modulos.ModuloImagenes2D { Dock = DockStyle.Fill };
            tabImagenes2D.Controls.Add(imagenes2D);
        }


        private void tabColores_Click(object sender, EventArgs e)
        {
        }
    }
}