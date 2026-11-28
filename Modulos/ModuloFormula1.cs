using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloFormula1 : UserControl
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static bool Tecla(Keys k)
        {
            return (GetAsyncKeyState((int)k) & 0x8000) != 0;
        }

        private const float AnchoPista = 46f;
        private const float PasoMuestreo = 4f;
        private const int Vueltas = 3;

        // Trazados estilizados (inspirados en circuitos reales) en un mundo de 1000 x 600.
        // El primer punto está en la recta principal y la carrera avanza en sentido horario.
        private static readonly (string nombre, PointF[] control)[] Circuitos =
        {
            ("Autódromo Hermanos Rodríguez (México)", new[]
            {
                new PointF(140, 500), new PointF(360, 505), new PointF(580, 500), new PointF(720, 490),
                new PointF(790, 450), new PointF(800, 390), new PointF(850, 350), new PointF(930, 320),
                new PointF(900, 250), new PointF(820, 230), new PointF(740, 260), new PointF(680, 220),
                new PointF(600, 170), new PointF(480, 150), new PointF(360, 170), new PointF(300, 230),
                new PointF(230, 250), new PointF(170, 320), new PointF(130, 390), new PointF(100, 440)
            }),
            ("Autodromo Nazionale Monza (Italia)", new[]
            {
                new PointF(150, 500), new PointF(350, 505), new PointF(560, 500), new PointF(700, 490),
                new PointF(770, 470), new PointF(800, 420), new PointF(870, 430), new PointF(920, 370),
                new PointF(900, 290), new PointF(830, 250), new PointF(790, 190), new PointF(720, 150),
                new PointF(630, 170), new PointF(560, 230), new PointF(470, 270), new PointF(390, 230),
                new PointF(310, 170), new PointF(230, 160), new PointF(160, 210), new PointF(110, 290),
                new PointF(100, 390)
            }),
            ("Circuito de Mónaco", new[]
            {
                new PointF(180, 470), new PointF(380, 480), new PointF(560, 470), new PointF(690, 440),
                new PointF(780, 390), new PointF(800, 330), new PointF(750, 280), new PointF(790, 230),
                new PointF(730, 170), new PointF(630, 150), new PointF(560, 190), new PointF(500, 150),
                new PointF(420, 120), new PointF(330, 150), new PointF(280, 220), new PointF(210, 260),
                new PointF(150, 330), new PointF(120, 400)
            })
        };

        private class Rival
        {
            public string Nombre = "";
            public Color Color;
            public float Base;        // velocidad base (unidades por paso)
            public float Recorrido;   // distancia total recorrida
            public float Carril;      // desplazamiento lateral respecto al centro de la pista
            public float X, Y, Ang;
            public bool Termino;
        }

        private enum Fase { Espera, Cuenta, Carrera, Fin }

        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        private readonly Stopwatch crono = new Stopwatch();
        private ComboBox cmbPista = null!;
        private Button btnIniciar = null!;
        private readonly Label lblVuelta = new Label();
        private readonly Label lblTiempo = new Label();
        private readonly Label lblMejor = new Label();
        private readonly Label lblPos = new Label();
        private readonly Label lblVel = new Label();

        private PointF[] pista = new PointF[0];
        private float[] factorCurva = new float[0];
        private GraphicsPath? trazo;
        private int nPuntos;
        private float largo, pasoReal;

        private Fase fase = Fase.Espera;
        private int cuentaTicks;
        private readonly List<Rival> rivales = new List<Rival>();

        // Jugador
        private float px, py, pang, pv, distPista;
        private int pidx, cruces, maxCruces, posicionFinal;
        private double lapInicio, mejorVuelta = double.MaxValue, tiempoFinal;
        private bool fuera;

        public ModuloFormula1()
        {
            ConstruirInterfaz();
            CargarCircuito(0);

            reloj.Interval = 16;
            reloj.Tick += (s, e) =>
            {
                if (!Visible) return;
                Actualizar();
                lienzo.Invalidate();
            };
            reloj.Start();

            Disposed += (s, e) => { reloj.Dispose(); trazo?.Dispose(); };
            VisibleChanged += (s, e) =>
            {
                if (Visible)
                {
                    btnIniciar.Focus();
                    if (fase == Fase.Carrera) crono.Start();
                }
                else crono.Stop();
            };
        }

        // =================== INTERFAZ ===================
        private void ConstruirInterfaz()
        {
            lienzo.Dock = DockStyle.Fill;
            lienzo.Paint += Lienzo_Paint;

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            cmbPista = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
            foreach (var c in Circuitos) cmbPista.Items.Add(c.nombre);
            cmbPista.SelectedIndex = 0;
            cmbPista.SelectedIndexChanged += (s, e) =>
            {
                CargarCircuito(cmbPista.SelectedIndex);
                btnIniciar.Focus();
            };

            btnIniciar = new Button { Text = "Iniciar carrera", AutoSize = true };
            btnIniciar.Click += (s, e) =>
            {
                Reiniciar();
                fase = Fase.Cuenta;
                cuentaTicks = 190;
                btnIniciar.Focus();
            };

            foreach (var l in new[] { lblVuelta, lblTiempo, lblMejor, lblPos, lblVel })
            {
                l.AutoSize = true;
                l.Margin = new Padding(12, 8, 3, 0);
                l.Font = new Font(Font, FontStyle.Bold);
            }

            barra.Controls.AddRange(new Control[] { cmbPista, btnIniciar, lblVuelta, lblTiempo, lblMejor, lblPos, lblVel });

            var ayuda = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Padding = new Padding(6, 4, 0, 0),
                Text = "Flechas o WASD: acelerar, frenar y girar.  Si te sales de la pista pierdes velocidad.  " +
                       "3 vueltas contra 3 rivales."
            };

            Controls.Add(lienzo);
            Controls.Add(ayuda);
            Controls.Add(barra);
        }

        // Evita que las flechas muevan el foco entre los controles
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (Visible)
            {
                switch (keyData)
                {
                    case Keys.Up:
                    case Keys.Down:
                    case Keys.Left:
                    case Keys.Right:
                    case Keys.W:
                    case Keys.A:
                    case Keys.S:
                    case Keys.D:
                        return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // =================== PISTA ===================
        // Spline de Catmull-Rom cerrada que pasa por los puntos de control
        private static List<PointF> Suavizar(PointF[] ctl, int muestras)
        {
            var pts = new List<PointF>();
            int n = ctl.Length;
            for (int i = 0; i < n; i++)
            {
                PointF p0 = ctl[(i - 1 + n) % n], p1 = ctl[i], p2 = ctl[(i + 1) % n], p3 = ctl[(i + 2) % n];
                for (int j = 0; j < muestras; j++)
                {
                    float t = j / (float)muestras, t2 = t * t, t3 = t2 * t;
                    float x = 0.5f * (2 * p1.X + (-p0.X + p2.X) * t
                        + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2
                        + (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);
                    float y = 0.5f * (2 * p1.Y + (-p0.Y + p2.Y) * t
                        + (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2
                        + (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3);
                    pts.Add(new PointF(x, y));
                }
            }
            return pts;
        }

        private static float Dist(PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // Puntos a distancia uniforme a lo largo de la pista
        private static PointF[] Remuestrear(List<PointF> pts, float paso)
        {
            int m = pts.Count;
            var acum = new float[m + 1];
            for (int i = 0; i < m; i++)
                acum[i + 1] = acum[i] + Dist(pts[i], pts[(i + 1) % m]);

            float total = acum[m];
            int n = Math.Max(8, (int)(total / paso));
            var res = new PointF[n];
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                float s = total * i / n;
                while (acum[seg + 1] < s) seg++;
                float u = (s - acum[seg]) / Math.Max(1e-6f, acum[seg + 1] - acum[seg]);
                PointF a = pts[seg], b = pts[(seg + 1) % m];
                res[i] = new PointF(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u);
            }
            return res;
        }

        private void CargarCircuito(int indice)
        {
            pista = Remuestrear(Suavizar(Circuitos[indice].control, 24), PasoMuestreo);
            nPuntos = pista.Length;

            largo = 0;
            for (int k = 0; k < nPuntos; k++)
                largo += Dist(pista[k], pista[(k + 1) % nPuntos]);
            pasoReal = largo / nPuntos;

            // Los rivales frenan en las curvas cerradas
            factorCurva = new float[nPuntos];
            for (int i = 0; i < nPuntos; i++)
            {
                PointF a = pista[(i - 4 + nPuntos) % nPuntos], b = pista[i], c = pista[(i + 4) % nPuntos];
                float v1x = b.X - a.X, v1y = b.Y - a.Y, v2x = c.X - b.X, v2y = c.Y - b.Y;
                float ang = (float)Math.Abs(Math.Atan2(v1x * v2y - v1y * v2x, v1x * v2x + v1y * v2y));
                factorCurva[i] = Math.Max(0.45f, 1f - ang * 1.1f);
            }

            trazo?.Dispose();
            trazo = new GraphicsPath();
            trazo.AddPolygon(pista);

            Reiniciar();
        }

        private void Reiniciar()
        {
            fase = Fase.Espera;
            crono.Reset();
            cruces = 0; maxCruces = 0; lapInicio = 0; mejorVuelta = double.MaxValue;
            tiempoFinal = 0; posicionFinal = 0;

            // Parrilla: el jugador sale al fondo y los rivales delante
            pidx = ((nPuntos - 22) % nPuntos + nPuntos) % nPuntos;
            px = pista[pidx].X; py = pista[pidx].Y;
            PointF sig = pista[(pidx + 1) % nPuntos];
            pang = (float)Math.Atan2(sig.Y - py, sig.X - px);
            pv = 0; fuera = false; distPista = 0;

            rivales.Clear();
            rivales.Add(new Rival { Nombre = "Azul", Color = Color.RoyalBlue, Base = 4.5f, Recorrido = -4 * pasoReal, Carril = -11 });
            rivales.Add(new Rival { Nombre = "Naranja", Color = Color.DarkOrange, Base = 4.2f, Recorrido = -10 * pasoReal, Carril = 11 });
            rivales.Add(new Rival { Nombre = "Verde", Color = Color.MediumSeaGreen, Base = 3.9f, Recorrido = -16 * pasoReal, Carril = -11 });
            foreach (var r in rivales) PosicionarRival(r);

            ActualizarHud();
        }

        private void PosicionarRival(Rival r)
        {
            float s = ((r.Recorrido % largo) + largo) % largo;
            float f = s / pasoReal;
            int i0 = ((int)f) % nPuntos;
            float u = f - (int)f;
            int i1 = (i0 + 1) % nPuntos;

            float x = pista[i0].X + (pista[i1].X - pista[i0].X) * u;
            float y = pista[i0].Y + (pista[i1].Y - pista[i0].Y) * u;
            float tx = pista[i1].X - pista[i0].X, ty = pista[i1].Y - pista[i0].Y;
            float len = Math.Max(0.001f, (float)Math.Sqrt(tx * tx + ty * ty));
            tx /= len; ty /= len;

            r.Ang = (float)Math.Atan2(ty, tx);
            r.X = x - ty * r.Carril;   // se desplaza por la normal de la pista
            r.Y = y + tx * r.Carril;
        }

        // Índice del punto de la pista más cercano (se busca cerca del anterior)
        private int IndiceCercano(float x, float y, int previo, out float dist)
        {
            int mejor = previo;
            float mejorD = float.MaxValue;
            for (int d = -40; d <= 40; d++)
            {
                int i = ((previo + d) % nPuntos + nPuntos) % nPuntos;
                float dx = pista[i].X - x, dy = pista[i].Y - y;
                float dd = dx * dx + dy * dy;
                if (dd < mejorD) { mejorD = dd; mejor = i; }
            }

            if (mejorD > 120f * 120f)   // te saliste muy lejos: búsqueda completa
            {
                for (int i = 0; i < nPuntos; i++)
                {
                    float dx = pista[i].X - x, dy = pista[i].Y - y;
                    float dd = dx * dx + dy * dy;
                    if (dd < mejorD) { mejorD = dd; mejor = i; }
                }
            }
            dist = (float)Math.Sqrt(mejorD);
            return mejor;
        }

        // =================== LÓGICA ===================
        private void Actualizar()
        {
            if (nPuntos == 0) return;

            if (fase == Fase.Cuenta)
            {
                if (--cuentaTicks <= 0) { fase = Fase.Carrera; crono.Restart(); }
                return;
            }
            if (fase != Fase.Carrera) return;

            // ---- Jugador (física sencilla de tipo arcade) ----
            bool arriba = Tecla(Keys.Up) || Tecla(Keys.W);
            bool abajo = Tecla(Keys.Down) || Tecla(Keys.S);
            bool izq = Tecla(Keys.Left) || Tecla(Keys.A);
            bool der = Tecla(Keys.Right) || Tecla(Keys.D);
            if (Form.ActiveForm == null) arriba = abajo = izq = der = false;   // la app no tiene el foco

            float vmax = fuera ? 2.4f : 5.2f;
            if (arriba) pv += 0.10f;
            else if (abajo) pv -= 0.22f;
            else pv *= 0.992f;
            if (pv > vmax) pv = Math.Max(vmax, pv - 0.12f);
            if (pv < -1.5f) pv = -1.5f;

            // El volante responde según la velocidad
            float giro = 0.058f * Math.Min(1f, Math.Abs(pv) / 2.5f) * Math.Sign(pv);
            pang += ((der ? 1 : 0) - (izq ? 1 : 0)) * giro;

            px += (float)Math.Cos(pang) * pv;
            py += (float)Math.Sin(pang) * pv;
            if (px < 8) { px = 8; pv *= 0.5f; }
            if (px > 992) { px = 992; pv *= 0.5f; }
            if (py < 8) { py = 8; pv *= 0.5f; }
            if (py > 592) { py = 592; pv *= 0.5f; }

            int nuevo = IndiceCercano(px, py, pidx, out distPista);
            fuera = distPista > AnchoPista / 2f + 3f;

            // Cruce de la línea de meta (se ignora si cruzas hacia atrás)
            if (pidx > nPuntos * 0.8 && nuevo < nPuntos * 0.2) cruces++;
            else if (pidx < nPuntos * 0.2 && nuevo > nPuntos * 0.8) cruces--;
            pidx = nuevo;

            if (cruces > maxCruces)
            {
                maxCruces = cruces;
                AlCruzarMeta();
            }

            // ---- Rivales: siguen la pista y frenan en las curvas ----
            foreach (var r in rivales)
            {
                float s = ((r.Recorrido % largo) + largo) % largo;
                int i = ((int)(s / pasoReal)) % nPuntos;
                r.Recorrido += r.Base * factorCurva[i];
                if (!r.Termino && r.Recorrido >= Vueltas * largo) r.Termino = true;
                PosicionarRival(r);
            }

            ActualizarHud();
        }

        private void AlCruzarMeta()
        {
            double ahora = crono.Elapsed.TotalSeconds;
            if (cruces == 1)
            {
                lapInicio = ahora;       // la salida: empieza la vuelta 1
            }
            else
            {
                double vuelta = ahora - lapInicio;
                if (vuelta < mejorVuelta) mejorVuelta = vuelta;
                lapInicio = ahora;
                if (cruces - 1 >= Vueltas) Terminar();
            }
        }

        private void Terminar()
        {
            fase = Fase.Fin;
            crono.Stop();
            tiempoFinal = crono.Elapsed.TotalSeconds;
            posicionFinal = 1;
            foreach (var r in rivales) if (r.Termino) posicionFinal++;
            ActualizarHud();
        }

        private static string Formato(double segundos)
        {
            int min = (int)(segundos / 60);
            double seg = segundos - min * 60;
            return $"{min}:{seg:00.000}";
        }

        private void ActualizarHud()
        {
            float progreso = (cruces - 1) * largo + pidx * pasoReal;
            int pos = 1;
            foreach (var r in rivales) if (r.Termino || r.Recorrido > progreso) pos++;
            if (fase == Fase.Fin) pos = posicionFinal;

            lblVuelta.Text = $"Vuelta: {Math.Min(Vueltas, Math.Max(1, cruces))}/{Vueltas}";
            lblTiempo.Text = $"Tiempo: {Formato(crono.Elapsed.TotalSeconds)}";
            lblMejor.Text = "Mejor vuelta: " + (mejorVuelta == double.MaxValue ? "--" : Formato(mejorVuelta));
            lblPos.Text = $"Posición: {pos}/{rivales.Count + 1}";
            lblVel.Text = $"{(int)Math.Abs(pv * 60)} km/h";
        }

        // =================== DIBUJO ===================
        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = lienzo.Width, h = lienzo.Height;
            float sc = Math.Min(w / 1000f, h / 600f);
            float ox = (w - 1000 * sc) / 2f, oy = (h - 600 * sc) / 2f;

            g.Clear(Color.FromArgb(30, 105, 50));
            g.TranslateTransform(ox, oy);
            g.ScaleTransform(sc, sc);

            using (var pasto = new LinearGradientBrush(new RectangleF(0, 0, 1000, 600),
                   Color.FromArgb(46, 145, 68), Color.FromArgb(30, 112, 52), 90f))
                g.FillRectangle(pasto, 0, 0, 1000, 600);

            if (trazo != null)
            {
                using (var pianoRojo = new Pen(Color.Red, AnchoPista + 10) { LineJoin = LineJoin.Round })
                using (var pianoBlanco = new Pen(Color.White, AnchoPista + 10)
                { LineJoin = LineJoin.Round, DashPattern = new[] { 0.35f, 0.35f } })
                using (var asfalto = new Pen(Color.FromArgb(55, 58, 64), AnchoPista) { LineJoin = LineJoin.Round })
                using (var centro = new Pen(Color.FromArgb(120, 255, 255, 255), 1.5f)
                { DashPattern = new[] { 6f, 10f } })
                {
                    g.DrawPath(pianoRojo, trazo);      // pianos (curbs) rojo y blanco
                    g.DrawPath(pianoBlanco, trazo);
                    g.DrawPath(asfalto, trazo);
                    g.DrawPath(centro, trazo);
                }
                LineaMeta(g);
            }

            foreach (var r in rivales) DibujarCoche(g, r.X, r.Y, r.Ang, r.Color, false);
            DibujarCoche(g, px, py, pang, Color.Crimson, true);

            g.ResetTransform();
            DibujarMensajes(g, w, h);
        }

        private void LineaMeta(Graphics g)
        {
            PointF a = pista[0], b = pista[1];
            float tx = b.X - a.X, ty = b.Y - a.Y;
            float len = (float)Math.Sqrt(tx * tx + ty * ty);
            tx /= len; ty /= len;
            float nx = -ty, ny = tx;
            float cuadro = AnchoPista / 8f;

            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 2; j++)
                {
                    float lat = (i - 3.5f) * cuadro, lon = (j - 0.5f) * cuadro;
                    float cx = a.X + nx * lat + tx * lon, cy = a.Y + ny * lat + ty * lon;
                    float m = cuadro / 2f;
                    var pts = new[]
                    {
                        new PointF(cx - tx * m - nx * m, cy - ty * m - ny * m),
                        new PointF(cx + tx * m - nx * m, cy + ty * m - ny * m),
                        new PointF(cx + tx * m + nx * m, cy + ty * m + ny * m),
                        new PointF(cx - tx * m + nx * m, cy - ty * m + ny * m)
                    };
                    g.FillPolygon(((i + j) % 2 == 0) ? Brushes.White : Brushes.Black, pts);
                }
        }

        private void DibujarCoche(Graphics g, float x, float y, float ang, Color color, bool jugador)
        {
            var estado = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(ang * 180f / (float)Math.PI);

            g.FillRectangle(Brushes.Black, -10, -9, 8, 4);     // llantas
            g.FillRectangle(Brushes.Black, -10, 5, 8, 4);
            g.FillRectangle(Brushes.Black, 6, -9, 7, 4);
            g.FillRectangle(Brushes.Black, 6, 5, 7, 4);

            using (var cuerpo = new SolidBrush(color))
            {
                g.FillRectangle(cuerpo, -13, -4, 26, 8);       // chasis
                g.FillRectangle(cuerpo, 11, -2, 5, 4);         // nariz
            }
            g.FillRectangle(Brushes.Black, 14, -8, 3, 16);     // alerón delantero
            g.FillRectangle(Brushes.Black, -16, -8, 3, 16);    // alerón trasero
            g.FillEllipse(Brushes.White, -2, -3, 6, 6);        // casco del piloto

            if (jugador)
                using (var aro = new Pen(Color.Yellow, 1.5f))
                    g.DrawEllipse(aro, -20, -20, 40, 40);

            g.Restore(estado);
        }

        private void DibujarMensajes(Graphics g, int w, int h)
        {
            string titulo = "", sub = "";
            Color color = Color.White;

            if (fase == Fase.Espera)
            {
                titulo = "Elige un circuito";
                sub = "Pulsa «Iniciar carrera» · 3 vueltas · sal de la pista y perderás velocidad";
                color = Color.Gold;
            }
            else if (fase == Fase.Cuenta)
            {
                titulo = cuentaTicks < 15 ? "¡YA!" : ((cuentaTicks + 61) / 62).ToString();
                color = cuentaTicks < 15 ? Color.LimeGreen : Color.Red;
            }
            else if (fase == Fase.Fin)
            {
                titulo = $"¡Carrera terminada! Posición {posicionFinal} de {rivales.Count + 1}";
                sub = $"Tiempo total: {Formato(tiempoFinal)}    Mejor vuelta: {Formato(mejorVuelta)}";
                color = posicionFinal == 1 ? Color.Gold : Color.White;
            }
            else if (fuera)
            {
                using (var f = new Font("Segoe UI", 16f, FontStyle.Bold))
                    g.DrawString("FUERA DE PISTA", f, Brushes.OrangeRed, 12, 8);
            }

            if (titulo == "") return;

            using (var velo = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                g.FillRectangle(velo, 0, h / 2 - 70, w, 140);
            using (var f1 = new Font("Segoe UI", Math.Max(20f, Math.Min(w / 16f, 52f)), FontStyle.Bold))
            using (var f2 = new Font("Segoe UI", 12f))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var b1 = new SolidBrush(color))
            {
                g.DrawString(titulo, f1, b1, new RectangleF(0, h / 2 - 60, w, 80), fmt);
                g.DrawString(sub, f2, Brushes.White, new RectangleF(0, h / 2 + 15, w, 40), fmt);
            }
        }
    }
}