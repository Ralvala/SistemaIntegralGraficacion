using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloOrion : UserControl
    {
        private const float MaxT = 9.07f;                // tiempo de misión al amerizaje (≈ 9 d 1 h 46 min)
        private const float DiasPorSegundo = 1f / 3f;    // a velocidad ×1, un día de misión dura 3 s

        // Puntos clave de la trayectoria (día de misión, x, y) en un mundo de 1000 x 600.
        // Tierra a la izquierda, Luna a la derecha, ambas fijas (esquema no a escala).
        private static readonly (float t, float x, float y)[] Claves =
        {
            (0.00f, 150, 264), (0.10f, 190, 232), (0.30f, 245, 255), (0.50f, 255, 310),
            (0.70f, 215, 372), (0.90f, 140, 385), (1.05f, 70, 335),  (1.15f, 70, 270),
            (1.30f, 115, 213), (1.70f, 230, 175), (2.50f, 400, 142), (3.50f, 560, 160),
            (4.30f, 700, 215), (4.70f, 770, 252), (4.85f, 830, 258), (5.00f, 859, 300),
            (5.15f, 830, 342), (5.30f, 770, 348), (6.30f, 700, 392), (7.30f, 560, 442),
            (8.20f, 400, 462), (8.80f, 270, 430), (9.00f, 200, 380), (9.07f, 150, 336)
        };

        // Qué ocurre en cada día de vuelo
        private static readonly (string titulo, string texto)[] Dias =
        {
            ("Lanzamiento y órbita terrestre alta",
             "El cohete SLS despega del Centro Espacial Kennedy con cuatro astronautas. Orion queda en una órbita alta y la tripulación revisa los sistemas."),
            ("Inyección translunar (TLI)",
             "Último gran encendido del motor: saca a Orion de la órbita terrestre y lo pone en rumbo a la Luna."),
            ("Rumbo a la Luna",
             "Orion se aleja de la Tierra mientras el control de misión sigue la navegación y las comunicaciones."),
            ("Rumbo a la Luna",
             "El vehículo viaja por el espacio profundo hacia la Luna, sin frenar para entrar en órbita lunar."),
            ("Entra a la esfera de influencia lunar",
             "Orion entra en la zona dominada por la gravedad de la Luna, pero sin quedar en órbita. Hace la última corrección de trayectoria de ida."),
            ("Sobrevuelo lunar",
             "Pasa por el lado oculto de la Luna (a unos 6,544 km de su superficie) y pierde un momento el contacto por radio. Máxima distancia a la Tierra: 406,773 km."),
            ("Sale de la esfera lunar",
             "Orion deja la influencia de la Luna e inicia el regreso de unos 4 días, con la primera de 3 correcciones de trayectoria."),
            ("Regreso a la Tierra",
             "La nave sigue su trayectoria de regreso hacia la Tierra con correcciones de rumbo."),
            ("Preparando la reentrada",
             "La tripulación repasa los procedimientos de reentrada antes del último día en el espacio."),
            ("Amerizaje en el Pacífico",
             "La cápsula cae en paracaídas en el océano Pacífico y la tripulación es recuperada. Fin de la misión de 10 días.")
        };

        private static readonly float[] Velocidades = { 0.5f, 1f, 2f, 4f };

        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly LienzoDoble linea = new LienzoDoble();
        private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        private Button btnPlay = null!;
        private ComboBox cmbVel = null!;

        private float t;
        private bool reproduciendo, arrastrando;
        private float angOrion;
        private PointF[] ruta = new PointF[0];
        private PointF[] estrellas = new PointF[0];

        public ModuloOrion()
        {
            ConstruirInterfaz();

            var lista = new List<PointF>();
            for (float d = 0; d < MaxT; d += 0.02f) lista.Add(Posicion(d));
            lista.Add(Posicion(MaxT));
            ruta = lista.ToArray();

            var azar = new Random(7);
            estrellas = new PointF[170];
            for (int i = 0; i < estrellas.Length; i++)
                estrellas[i] = new PointF((float)azar.NextDouble(), (float)azar.NextDouble());

            reloj.Interval = 16;
            reloj.Tick += (s, e) =>
            {
                if (!Visible) return;
                if (reproduciendo && !arrastrando)
                {
                    t += Velocidades[cmbVel.SelectedIndex] * DiasPorSegundo * 0.016f;
                    if (t >= MaxT)
                    {
                        t = MaxT;
                        reproduciendo = false;
                        btnPlay.Text = "Reproducir";
                    }
                }
                lienzo.Invalidate();
                linea.Invalidate();
            };
            reloj.Start();
            Disposed += (s, e) => reloj.Dispose();
        }

        // =================== INTERFAZ ===================
        private void ConstruirInterfaz()
        {
            lienzo.Dock = DockStyle.Fill;
            lienzo.Paint += Lienzo_Paint;

            linea.Dock = DockStyle.Bottom;
            linea.Height = 70;
            linea.BackColor = Color.FromArgb(16, 20, 40);
            linea.Cursor = Cursors.Hand;
            linea.Paint += Linea_Paint;
            linea.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { arrastrando = true; AjustarTiempo(e.X); } };
            linea.MouseMove += (s, e) => { if (arrastrando) AjustarTiempo(e.X); };
            linea.MouseUp += (s, e) => arrastrando = false;

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            btnPlay = new Button { Text = "Reproducir", AutoSize = true };
            btnPlay.Click += (s, e) =>
            {
                if (t >= MaxT - 0.001f) t = 0;
                reproduciendo = !reproduciendo;
                btnPlay.Text = reproduciendo ? "Pausar" : "Reproducir";
            };

            var btnReiniciar = new Button { Text = "Reiniciar", AutoSize = true };
            btnReiniciar.Click += (s, e) =>
            {
                t = 0;
                reproduciendo = true;
                btnPlay.Text = "Pausar";
            };

            cmbVel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70 };
            cmbVel.Items.AddRange(new object[] { "×0.5", "×1", "×2", "×4" });
            cmbVel.SelectedIndex = 1;

            var nota = new Label
            {
                Text = "Misión de 10 días · esquema no a escala · arrastra la línea de tiempo para saltar de día",
                AutoSize = true,
                Margin = new Padding(12, 8, 3, 0)
            };

            barra.Controls.AddRange(new Control[] { btnPlay, btnReiniciar, new Label { Text = "Velocidad:", AutoSize = true, Margin = new Padding(8, 8, 0, 0) }, cmbVel, nota });

            Controls.Add(lienzo);
            Controls.Add(linea);
            Controls.Add(barra);
        }

        private void AjustarTiempo(int mx)
        {
            float x0 = 30f, x1 = Math.Max(x0 + 10, linea.Width - 30f);
            t = Math.Max(0f, Math.Min(1f, (mx - x0) / (x1 - x0))) * MaxT;
        }

        // =================== TRAYECTORIA ===================
        private static PointF Clave(int i)
        {
            i = Math.Max(0, Math.Min(Claves.Length - 1, i));
            return new PointF(Claves[i].x, Claves[i].y);
        }

        // Posición de Orion en un día de misión: spline de Catmull-Rom por los puntos clave
        private static PointF Posicion(float dia)
        {
            dia = Math.Max(0f, Math.Min(MaxT, dia));
            int i = 0;
            while (i < Claves.Length - 2 && dia >= Claves[i + 1].t) i++;

            float u = (dia - Claves[i].t) / (Claves[i + 1].t - Claves[i].t);
            u = Math.Max(0f, Math.Min(1f, u));
            PointF p0 = Clave(i - 1), p1 = Clave(i), p2 = Clave(i + 1), p3 = Clave(i + 2);
            float u2 = u * u, u3 = u2 * u;

            float x = 0.5f * (2 * p1.X + (-p0.X + p2.X) * u
                + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * u2
                + (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * u3);
            float y = 0.5f * (2 * p1.Y + (-p0.Y + p2.Y) * u
                + (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * u2
                + (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * u3);
            return new PointF(x, y);
        }

        // =================== DIBUJO ===================
        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = lienzo.Width, h = lienzo.Height;
            float sc = Math.Min(w / 1000f, h / 600f);
            float ox = (w - 1000 * sc) / 2f, oy = (h - 600 * sc) / 2f;

            g.Clear(Color.FromArgb(5, 8, 25));
            foreach (var s in estrellas)
                g.FillRectangle(Brushes.White, s.X * w, s.Y * h, 1.6f, 1.6f);

            g.TranslateTransform(ox, oy);
            g.ScaleTransform(sc, sc);

            using (var fuente = new Font("Segoe UI", 11f))
            {
                // Esfera de influencia de la Luna
                using (var dash = new Pen(Color.FromArgb(90, 190, 190, 210), 1.2f) { DashStyle = DashStyle.Dash })
                    g.DrawEllipse(dash, 820 - 150, 300 - 150, 300, 300);
                g.DrawString("Esfera de influencia lunar", fuente, Brushes.Gray, 715, 128);

                // Trayectoria: lo que falta (punteado) y lo recorrido (continuo)
                using (var futuro = new Pen(Color.FromArgb(110, 150, 160, 190), 1.5f) { DashStyle = DashStyle.Dot })
                    g.DrawLines(futuro, ruta);

                int k = Math.Min(ruta.Length - 1, (int)(t / 0.02f));
                if (k >= 1)
                {
                    var parte = new List<PointF>();
                    for (int i = 0; i <= k; i++) parte.Add(ruta[i]);
                    parte.Add(Posicion(t));
                    using (var hecho = new Pen(Color.DeepSkyBlue, 2.5f))
                        g.DrawLines(hecho, parte.ToArray());
                }

                DibujarTierra(g, fuente);
                DibujarLuna(g, fuente);

                // Marcas de la trayectoria
                Marca(g, fuente, Posicion(0), "Lanzamiento", -78, -14);
                Marca(g, fuente, Posicion(MaxT), "Amerizaje", 8, 2);

                // Orion, orientada según la dirección de su trayectoria
                PointF p = Posicion(t), antes = Posicion(t - 0.02f), despues = Posicion(t + 0.02f);
                float dx = despues.X - antes.X, dy = despues.Y - antes.Y;
                if (Math.Abs(dx) + Math.Abs(dy) > 0.001f) angOrion = (float)Math.Atan2(dy, dx);
                DibujarOrion(g, p, angOrion);
                g.DrawString("Orion", fuente, Brushes.White, p.X + 14, p.Y - 28);

                // Apagón de comunicaciones al pasar por el lado oculto
                if (t > 4.93f && t < 5.12f && (Environment.TickCount / 400) % 2 == 0)
                    using (var rojo = new Font("Segoe UI", 13f, FontStyle.Bold))
                        g.DrawString("SIN COMUNICACIÓN (lado oculto)", rojo, Brushes.OrangeRed, 640, 190);
            }

            g.ResetTransform();
            DibujarInfo(g, w);
        }

        private void Marca(Graphics g, Font fuente, PointF p, string texto, float dx, float dy)
        {
            g.FillEllipse(Brushes.White, p.X - 4, p.Y - 4, 8, 8);
            g.DrawString(texto, fuente, Brushes.White, p.X + dx, p.Y + dy);
        }

        private void DibujarTierra(Graphics g, Font fuente)
        {
            var c = new PointF(150, 300);
            const float r = 36f;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(c.X - r, c.Y - r, 2 * r, 2 * r);
                using (var pg = new PathGradientBrush(path)
                {
                    CenterColor = Color.FromArgb(120, 200, 255),
                    SurroundColors = new[] { Color.FromArgb(20, 70, 170) }
                })
                    g.FillPath(pg, path);

                var estado = g.Save();
                g.SetClip(path);
                using (var tierra = new SolidBrush(Color.FromArgb(70, 160, 80)))
                {
                    g.FillEllipse(tierra, c.X - 24, c.Y - 18, 22, 28);
                    g.FillEllipse(tierra, c.X + 4, c.Y - 4, 20, 16);
                    g.FillEllipse(tierra, c.X - 10, c.Y + 16, 16, 10);
                }
                g.Restore(estado);
            }
            using (var atm = new Pen(Color.FromArgb(80, 120, 200, 255), 4))
                g.DrawEllipse(atm, c.X - r - 2, c.Y - r - 2, 2 * r + 4, 2 * r + 4);
            g.DrawString("Tierra", fuente, Brushes.White, c.X - 20, c.Y - 8);
        }

        private void DibujarLuna(Graphics g, Font fuente)
        {
            var c = new PointF(820, 300);
            const float r = 18f;
            g.FillEllipse(Brushes.Gainsboro, c.X - r, c.Y - r, 2 * r, 2 * r);
            using (var cr = new SolidBrush(Color.FromArgb(150, 150, 150, 165)))
            {
                g.FillEllipse(cr, c.X - 8, c.Y - 8, 7, 7);
                g.FillEllipse(cr, c.X + 4, c.Y + 3, 9, 9);
                g.FillEllipse(cr, c.X - 4, c.Y + 8, 5, 5);
            }
            g.DrawString("Luna", fuente, Brushes.White, c.X - 15, c.Y + r + 3);
        }

        private void DibujarOrion(Graphics g, PointF p, float ang)
        {
            var estado = g.Save();
            g.TranslateTransform(p.X, p.Y);
            g.RotateTransform(ang * 180f / (float)Math.PI);

            using (var halo = new SolidBrush(Color.FromArgb(50, 0, 200, 255)))
                g.FillEllipse(halo, -22, -22, 44, 44);

            using (var ala = new SolidBrush(Color.FromArgb(40, 70, 160)))
            using (var borde = new Pen(Color.LightSkyBlue, 1))
            {
                g.FillRectangle(ala, -16, -20, 9, 15);      // paneles solares
                g.DrawRectangle(borde, -16, -20, 9, 15);
                g.FillRectangle(ala, -16, 5, 9, 15);
                g.DrawRectangle(borde, -16, 5, 9, 15);
            }
            g.FillRectangle(Brushes.Silver, -14, -5, 14, 10);      // módulo de servicio
            g.FillPolygon(Brushes.WhiteSmoke, new[]                // cápsula
            {
                new PointF(0, -6), new PointF(11, -3), new PointF(11, 3), new PointF(0, 6)
            });
            g.FillRectangle(Brushes.DimGray, -17, -3, 3, 6);       // motor

            g.Restore(estado);
        }

        private void DibujarInfo(Graphics g, int w)
        {
            int dia = Math.Min(10, (int)Math.Floor(t) + 1);
            var info = Dias[dia - 1];

            int dd = (int)t;
            int hh = (int)((t - dd) * 24);
            int mm = (int)(((t - dd) * 24 - hh) * 60);

            float ancho = Math.Min(w - 20, 620);
            var caja = new RectangleF(10, 10, ancho, 100);
            using (var fondo = new SolidBrush(Color.FromArgb(175, 10, 16, 40)))
                g.FillRectangle(fondo, caja);
            using (var borde = new Pen(Color.FromArgb(120, 100, 160, 255), 1))
                g.DrawRectangle(borde, caja.X, caja.Y, caja.Width, caja.Height);

            using (var f1 = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var f2 = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var f3 = new Font("Segoe UI", 9.5f))
            {
                g.DrawString($"Día de vuelo {dia} de 10   ·   T+ {dd} d {hh:00} h {mm:00} min", f1, Brushes.Gold, 18, 16);
                g.DrawString(info.titulo, f2, Brushes.White, 18, 38);
                g.DrawString(info.texto, f3, Brushes.LightGray, new RectangleF(18, 60, ancho - 16, 48));
            }
        }

        // Línea de tiempo inferior
        private void Linea_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = linea.Width, h = linea.Height;
            float x0 = 30f, x1 = Math.Max(x0 + 10, w - 30f), y = h * 0.58f;
            float X(float tt) { return x0 + (x1 - x0) * tt / MaxT; }

            using (var fondo = new SolidBrush(Color.FromArgb(50, 60, 95)))
                g.FillRectangle(fondo, x0, y - 6, x1 - x0, 12);
            using (var prog = new SolidBrush(Color.DeepSkyBlue))
                g.FillRectangle(prog, x0, y - 6, Math.Max(0, X(t) - x0), 12);

            using (var marca = new Pen(Color.Silver))
            using (var fuente = new Font("Segoe UI", 8f))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
            {
                for (int d = 0; d <= 9; d++)
                {
                    g.DrawLine(marca, X(d), y - 10, X(d), y + 10);
                    float fin = Math.Min(d + 1f, MaxT);
                    g.DrawString((d + 1).ToString(), fuente, Brushes.Silver, X((d + fin) / 2f), y + 11, fmt);
                }

                void Evento(string texto, float tt, StringAlignment alineacion)
                {
                    g.FillEllipse(Brushes.Gold, X(tt) - 4, y - 4, 8, 8);
                    using (var f = new StringFormat { Alignment = alineacion })
                        g.DrawString(texto, fuente, Brushes.Gold, X(tt), y - 26, f);
                }
                Evento("Lanzamiento", 0f, StringAlignment.Near);
                Evento("TLI", 1.1f, StringAlignment.Center);
                Evento("Sobrevuelo lunar", 5.0f, StringAlignment.Center);
                Evento("Amerizaje", MaxT, StringAlignment.Far);
            }

            g.FillEllipse(Brushes.White, X(t) - 7, y - 7, 14, 14);
        }
    }
}