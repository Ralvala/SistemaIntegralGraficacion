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

            var imagenes2D = new Modulos.ModuloImagenes2D { Dock = DockStyle.Fill };
            tabImagenes2D.Controls.Add(imagenes2D);

            var imagenes3D = new Modulos.ModuloImagenes3D { Dock = DockStyle.Fill };
            tabImagenes3D.Controls.Add(imagenes3D);

            var subAnimacion = new TabControl { Dock = DockStyle.Fill };
            AgregarPagina(subAnimacion, "Pac-Man TESE", new Modulos.ModuloPacman());
            AgregarPagina(subAnimacion, "Fórmula 1", new Modulos.ModuloFormula1());
            AgregarPagina(subAnimacion, "Misión Orión", new Modulos.ModuloOrion());
            AgregarPagina(subAnimacion, "Bicicleta", new Modulos.ModuloBicicleta());
            AgregarPagina(subAnimacion, "Buscaminas TESE", new Modulos.ModuloBuscaminas());
            AgregarPagina(subAnimacion, "Animación 3D", new Modulos.ModuloAnimacion3D());
            tabAnimacion.Controls.Add(subAnimacion);
        }

        // Evento que el diseñador tiene conectado (no borrar)
        private void tabColores_Click(object sender, EventArgs e)
        {
        }

        private void AgregarPagina(TabControl tc, string titulo, Control modulo)
        {
            modulo.Dock = DockStyle.Fill;
            var pagina = new TabPage(titulo);
            pagina.Controls.Add(modulo);
            tc.TabPages.Add(pagina);
        }
    }
}