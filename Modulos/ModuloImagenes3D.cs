using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloImagenes3D : UserControl
    {
        // Cada arista o eje del modelo es un segmento entre dos puntos 3D
        private class Segmento
        {
            public Vector3 A, B;
            public Color Color;
            public bool EsArista; // aristas del sólido: sirven para calcular las tapas del recorte

            public Segmento(Vector3 a, Vector3 b, Color color, bool esArista)
            {
                A = a; B = b; Color = color; EsArista = esArista;
            }
        }

        private readonly List<Segmento> modelo = new List<Segmento>();
        private Vector3 centro = Vector3.Zero; // punto de pivote del objeto

        private ComboBox cmbEje = new ComboBox();
        private Label lblEstado = new Label();
        private LienzoDoble lienzo = new LienzoDoble();

        // Rotación fija de la "cámara" para ver el objeto en perspectiva
        private readonly Matrix4x4 camara =
            Matrix4x4.CreateRotationX(0.5f) * Matrix4x4.CreateRotationY(-0.6f);

        public ModuloImagenes3D()
        {
            InitializeComponent();
            ConstruirInterfaz();
            CrearModelo();
        }

        // ---------- Interfaz (creada por código) ----------
        private void ConstruirInterfaz()
        {
            lienzo.Dock = DockStyle.Fill;
            lienzo.BackColor = Color.White;
            lienzo.Paint += Lienzo_Paint;

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            cmbEje.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbEje.Width = 60;
            cmbEje.Items.AddRange(new object[] { "X", "Y", "Z" });
            cmbEje.SelectedIndex = 0;

            barra.Controls.Add(new Label { Text = "Eje:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) });
            barra.Controls.Add(cmbEje);

            AgregarBoton(barra, "Escalar +", () => Escalar(1.1f));
            AgregarBoton(barra, "Escalar −", () => Escalar(0.9f));
            AgregarBoton(barra, "Trasladar +", () => Trasladar(20f));
            AgregarBoton(barra, "Trasladar −", () => Trasladar(-20f));
            AgregarBoton(barra, "Rotar +10°", () => Rotar(10f));
            AgregarBoton(barra, "Rotar −10°", () => Rotar(-10f));
            AgregarBoton(barra, "Voltear", Voltear);
            AgregarBoton(barra, "Recortar +", () => Recortar(true));
            AgregarBoton(barra, "Recortar −", () => Recortar(false));
            AgregarBoton(barra, "Reiniciar", () => { CrearModelo(); });

            lblEstado.Dock = DockStyle.Top;
            lblEstado.Height = 24;
            lblEstado.TextAlign = ContentAlignment.MiddleLeft;
            lblEstado.Padding = new Padding(6, 0, 0, 0);

            // El control Fill se agrega primero para que se acomode al final
            Controls.Add(lienzo);
            Controls.Add(lblEstado);
            Controls.Add(barra);
        }

        private void AgregarBoton(Control padre, string texto, Action accion)
        {
            var b = new Button { Text = texto, AutoSize = true };
            b.Click += (s, e) => accion();
            padre.Controls.Add(b);
        }

        private void Estado(string mensaje)
        {
            lblEstado.Text = $"{mensaje}   |   Centro: ({centro.X:0.#}, {centro.Y:0.#}, {centro.Z:0.#})";
            lienzo.Invalidate();
        }

        // ---------- Modelo: cubo de 8 vértices + ejes propios ----------
        private static Vector3 Vertice(int i, float h)
        {
            return new Vector3((i & 1) == 0 ? -h : h,
                               (i & 2) == 0 ? -h : h,
                               (i & 4) == 0 ? -h : h);
        }

        private void CrearModelo()
        {
            modelo.Clear();
            centro = Vector3.Zero;
            float h = 120f;

            // 12 aristas: dos vértices que difieren en un solo bit
            for (int i = 0; i < 8; i++)
            {
                for (int bit = 1; bit <= 4; bit <<= 1)
                {
                    int j = i ^ bit;
                    if (j > i)
                        modelo.Add(new Segmento(Vertice(i, h), Vertice(j, h), Color.DimGray, true));
                }
            }

            // Ejes propios del objeto: hacen visibles el volteo y la rotación
            modelo.Add(new Segmento(Vector3.Zero, new Vector3(h * 1.5f, 0, 0), Color.Red, false));
            modelo.Add(new Segmento(Vector3.Zero, new Vector3(0, h * 1.5f, 0), Color.Green, false));
            modelo.Add(new Segmento(Vector3.Zero, new Vector3(0, 0, h * 1.5f), Color.Blue, false));

            Estado("Objeto reiniciado");
        }

        // ---------- Utilidades por eje ----------
        private static float Get(Vector3 v, int eje)
        {
            return eje == 0 ? v.X : eje == 1 ? v.Y : v.Z;
        }

        private static Vector3 Set(Vector3 v, int eje, float valor)
        {
            if (eje == 0) v.X = valor;
            else if (eje == 1) v.Y = valor;
            else v.Z = valor;
            return v;
        }

        private string NombreEje(int eje)
        {
            return eje == 0 ? "X" : eje == 1 ? "Y" : "Z";
        }

        // Aplica una función a todos los puntos del modelo y al centro
        private void Transformar(Func<Vector3, Vector3> f)
        {
            foreach (var s in modelo)
            {
                s.A = f(s.A);
                s.B = f(s.B);
            }
            centro = f(centro);
        }

        // ---------- Transformaciones ----------
        private void Escalar(float factor)
        {
            int eje = cmbEje.SelectedIndex;
            float c = Get(centro, eje);
            Transformar(p => Set(p, eje, c + (Get(p, eje) - c) * factor));
            Estado($"Escala ×{factor:0.00} en el eje {NombreEje(eje)}");
        }

        private void Trasladar(float delta)
        {
            int eje = cmbEje.SelectedIndex;
            Transformar(p => Set(p, eje, Get(p, eje) + delta));
            Estado($"Traslación de {delta:0} en el eje {NombreEje(eje)}");
        }

        private void Rotar(float grados)
        {
            int eje = cmbEje.SelectedIndex;
            Vector3 u = eje == 0 ? Vector3.UnitX : eje == 1 ? Vector3.UnitY : Vector3.UnitZ;
            var m = Matrix4x4.CreateFromAxisAngle(u, grados * (float)Math.PI / 180f);
            Vector3 c0 = centro;
            Transformar(p => Vector3.Transform(p - c0, m) + c0);
            Estado($"Rotación de {grados:0}° alrededor del eje {NombreEje(eje)}");
        }

        // Volteo: reflexión respecto al plano que pasa por el centro y es perpendicular al eje
        private void Voltear()
        {
            int eje = cmbEje.SelectedIndex;
            float c = Get(centro, eje);
            Transformar(p => Set(p, eje, 2 * c - Get(p, eje)));
            Estado($"Volteo respecto al plano perpendicular al eje {NombreEje(eje)}");
        }

        // Recorte: elimina el 20% del objeto en el lado + o − del eje elegido
        // y dibuja la "tapa" (cara de corte) en naranja.
        private void Recortar(bool ladoPositivo)
        {
            int eje = cmbEje.SelectedIndex;

            float min = float.MaxValue, max = float.MinValue;
            foreach (var s in modelo.Where(x => x.EsArista))
            {
                min = Math.Min(min, Math.Min(Get(s.A, eje), Get(s.B, eje)));
                max = Math.Max(max, Math.Max(Get(s.A, eje), Get(s.B, eje)));
            }

            float rango = max - min;
            if (rango < 10f)
            {
                Estado($"El objeto ya es muy delgado en el eje {NombreEje(eje)}");
                return;
            }

            float corte = ladoPositivo ? max - 0.2f * rango : min + 0.2f * rango;
            bool conservarMenores = ladoPositivo;

            var nuevo = new List<Segmento>();
            var cruces = new List<Vector3>();

            foreach (var s in modelo)
            {
                float a = Get(s.A, eje), b = Get(s.B, eje);
                bool ia = conservarMenores ? a <= corte : a >= corte;
                bool ib = conservarMenores ? b <= corte : b >= corte;

                if (ia && ib) { nuevo.Add(s); continue; }
                if (!ia && !ib) continue;

                // El segmento cruza el plano: se recorta en el punto de intersección
                float t = (corte - a) / (b - a);
                Vector3 p = Set(s.A + t * (s.B - s.A), eje, corte);
                if (s.EsArista) cruces.Add(p);

                nuevo.Add(ia
                    ? new Segmento(s.A, p, s.Color, s.EsArista)
                    : new Segmento(p, s.B, s.Color, s.EsArista));
            }

            // Tapa: une los puntos de corte ordenados alrededor de su centro
            var unicos = new List<Vector3>();
            foreach (var pc in cruces)
                if (!unicos.Any(q => Vector3.Distance(pc, q) < 0.01f))
                    unicos.Add(pc);

            if (unicos.Count >= 3)
            {
                Vector3 c = Vector3.Zero;
                foreach (var pu in unicos) c += pu;
                c /= unicos.Count;

                int u = (eje + 1) % 3, v = (eje + 2) % 3;
                double Angulo(Vector3 q) =>
                    Math.Atan2(Get(q, v) - Get(c, v), Get(q, u) - Get(c, u));

                unicos.Sort((m, n) => Angulo(m).CompareTo(Angulo(n)));

                for (int i = 0; i < unicos.Count; i++)
                    nuevo.Add(new Segmento(unicos[i], unicos[(i + 1) % unicos.Count],
                                           Color.DarkOrange, true));
            }

            modelo.Clear();
            modelo.AddRange(nuevo);
            Estado($"Recorte del lado {(ladoPositivo ? "+" : "−")} en el eje {NombreEje(eje)}");
        }

        // ---------- Proyección en perspectiva y dibujo ----------
        private PointF Proyectar(Vector3 p)
        {
            Vector3 v = Vector3.Transform(p, camara);
            float d = 900f;
            float prof = Math.Max(d + v.Z, 50f);
            float escala = d / prof;
            return new PointF(lienzo.Width / 2f + v.X * escala,
                              lienzo.Height / 2f - v.Y * escala);
        }

        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            foreach (var s in modelo)
            {
                using (var pen = new Pen(s.Color, s.EsArista ? 2f : 3f))
                    g.DrawLine(pen, Proyectar(s.A), Proyectar(s.B));
            }

            g.DrawString("Ejes del objeto: rojo = X, verde = Y, azul = Z", Font, Brushes.Black, 8, 8);
        }
    }

    // Panel con doble búfer para que el dibujo no parpadee
    public class LienzoDoble : Panel
    {
        public LienzoDoble()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}