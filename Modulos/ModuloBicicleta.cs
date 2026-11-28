using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloBicicleta : UserControl
    {
        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        private readonly Label lblInfo = new Label();

        private double mundoX = 0;       // posición de la bici en el mundo
        private double velocidad = 3.0;  // píxeles por cuadro
        private double giro = 0;         // giro de las ruedas (radianes)
        private double pedal = 0;        // ángulo de los pedales
        private bool pausado = false;
        private double f1 = 0, f2 = 1.3, f3 = 0.7; // fases del terreno

        private const float Radio = 20f;
        private const float DistEjes = 70f;

        public ModuloBicicleta()
        {
            ConstruirInterfaz();

            reloj.Interval = 20; // ~50 cuadros por segundo
            reloj.Tick += (s, e) =>
            {
                if (!pausado) Avanzar();
                lienzo.Invalidate();
            };
            reloj.Start();
            Disposed += (s, e) => reloj.Dispose();
        }

        // ---------- Interfaz (por código) ----------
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

            var btnMas = new Button { Text = "Acelerar", AutoSize = true };
            btnMas.Click += (s, e) => { velocidad = Math.Min(velocidad + 1, 12); ActualizarInfo(); };

            var btnMenos = new Button { Text = "Frenar", AutoSize = true };
            btnMenos.Click += (s, e) => { velocidad = Math.Max(velocidad - 1, 0); ActualizarInfo(); };

            var btnPausa = new Button { Text = "Pausar", AutoSize = true };
            btnPausa.Click += (s, e) =>
            {
                pausado = !pausado;
                btnPausa.Text = pausado ? "Reanudar" : "Pausar";
            };

            var btnTerreno = new Button { Text = "Terreno nuevo", AutoSize = true };
            btnTerreno.Click += (s, e) =>
            {
                var azar = new Random();
                f1 = azar.NextDouble() * 6.28;
                f2 = azar.NextDouble() * 6.28;
                f3 = azar.NextDouble() * 6.28;
            };

            lblInfo.AutoSize = true;
            lblInfo.Margin = new Padding(12, 8, 3, 0);

            barra.Controls.AddRange(new Control[] { btnMas, btnMenos, btnPausa, btnTerreno, lblInfo });
            Controls.Add(lienzo);
            Controls.Add(barra);
            ActualizarInfo();
        }

        private void ActualizarInfo()
        {
            lblInfo.Text = $"Velocidad: {velocidad:0} px/cuadro";
        }

        private void Avanzar()
        {
            mundoX += velocidad;
            giro += velocidad / Radio;        // la rueda gira según lo que avanza
            pedal += velocidad / Radio * 0.6; // los pedales giran más lento
        }

        // ---------- Terreno irregular: suma de senoidales ----------
        private double Relieve(double x)
        {
            double suma = 40 * Math.Sin(x * 0.010 + f1)
                        + 25 * Math.Sin(x * 0.023 + f2)
                        + 8 * Math.Sin(x * 0.051 + f3);
            return suma / 73.0; // valor entre -1 y 1
        }

        private float YPantalla(double xMundo)
        {
            float amplitud = Math.Min(lienzo.Height * 0.10f, 55f);
            return lienzo.Height * 0.68f - (float)(Relieve(xMundo) * amplitud);
        }

        private static float Mod(double a, double b)
        {
            double r = a % b;
            return (float)(r < 0 ? r + b : r);
        }

        // ---------- Dibujo ----------
        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = lienzo.Width, h = lienzo.Height;
            if (w < 100 || h < 150) return;

            float bicicletaX = w * 0.35f;
            double offset = mundoX - bicicletaX; // pantalla x = mundo x - offset

            // Cielo y sol
            using (var cielo = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                   Color.FromArgb(120, 190, 255), Color.FromArgb(225, 242, 255), 90f))
                g.FillRectangle(cielo, 0, 0, w, h);
            using (var sol = new SolidBrush(Color.Gold))
                g.FillEllipse(sol, w - 120, 30, 60, 60);

            // Montañas lejanas (parallax: se mueven más lento que el suelo)
            var montes = new List<PointF>();
            for (int sx = 0; sx <= w + 8; sx += 8)
            {
                double wx = sx + offset * 0.3;
                float y = (float)(h * 0.55 - (Math.Sin(wx * 0.004 + 2) * 0.5 + 0.5) * h * 0.18);
                montes.Add(new PointF(sx, y));
            }
            montes.Add(new PointF(w + 8, h));
            montes.Add(new PointF(0, h));
            using (var pm = new SolidBrush(Color.FromArgb(150, 170, 200)))
                g.FillPolygon(pm, montes.ToArray());

            // Nubes (parallax aún más lento)
            using (var nube = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            {
                for (int i = 0; i < 4; i++)
                {
                    float nx = Mod(i * 260 - offset * 0.15, w + 240) - 120;
                    float ny = 40 + (i % 2) * 40;
                    g.FillEllipse(nube, nx, ny, 90, 28);
                    g.FillEllipse(nube, nx + 20, ny - 14, 55, 30);
                    g.FillEllipse(nube, nx + 45, ny - 6, 60, 26);
                }
            }

            // Terreno: franja de pasto y debajo tierra
            var linea = new List<PointF>();
            for (int sx = 0; sx <= w + 4; sx += 4)
                linea.Add(new PointF(sx, YPantalla(sx + offset)));

            var pasto = new List<PointF>(linea) { new PointF(w + 4, h), new PointF(0, h) };
            using (var bp = new SolidBrush(Color.FromArgb(70, 170, 80)))
                g.FillPolygon(bp, pasto.ToArray());

            var tierra = new List<PointF>();
            foreach (var p in linea) tierra.Add(new PointF(p.X, p.Y + 22));
            tierra.Add(new PointF(w + 4, h));
            tierra.Add(new PointF(0, h));
            using (var bt = new SolidBrush(Color.FromArgb(130, 90, 50)))
                g.FillPolygon(bt, tierra.ToArray());
            using (var pl = new Pen(Color.FromArgb(40, 120, 50), 3))
                g.DrawLines(pl, linea.ToArray());

            // Bicicleta: la rueda trasera apoya en el terreno y la delantera
            // se busca para que la distancia entre ejes sea constante
            double xR = mundoX - DistEjes / 2;
            float yR = YPantalla(xR);
            double xF = xR + DistEjes;
            for (int i = 0; i < 6; i++)
            {
                double dy = YPantalla(xF) - yR;
                double dx = Math.Sqrt(Math.Max(DistEjes * DistEjes - dy * dy, 1));
                xF = xR + dx;
            }
            float yF = YPantalla(xF);
            double ang = Math.Atan2(yF - yR, xF - xR);

            float sxR = (float)(xR - offset), sxF = (float)(xF - offset);
            float sn = (float)Math.Sin(ang), cs = (float)Math.Cos(ang);

            // El centro de cada rueda queda a un radio de distancia, perpendicular al terreno
            var cR = new PointF(sxR + Radio * sn, yR - Radio * cs);
            var cF = new PointF(sxF + Radio * sn, yF - Radio * cs);
            var medio = new PointF((cR.X + cF.X) / 2f, (cR.Y + cF.Y) / 2f);

            var estado = g.Save();
            g.TranslateTransform(medio.X, medio.Y);
            g.RotateTransform((float)(ang * 180 / Math.PI));
            DibujarBicicleta(g);
            g.Restore(estado);
        }

        // Todo se dibuja en coordenadas locales de la bici (eje X = dirección del cuadro)
        private void DibujarBicicleta(Graphics g)
        {
            var R = new PointF(-DistEjes / 2, 0);
            var F = new PointF(DistEjes / 2, 0);
            var B = new PointF(-3, 4);        // eje de los pedales
            var S = new PointF(-14, -34);     // asiento
            var H = new PointF(24, -32);      // tubo de dirección
            var T = new PointF(22, -44);      // poste del manubrio
            var G = new PointF(30, -42);      // puño

            DibujarRueda(g, R);
            DibujarRueda(g, F);

            // Pierna y pedal de atrás (más oscuros)
            var caderaPos = new PointF(-14, -38);
            var pedalAtras = new PointF(B.X - 10 * (float)Math.Cos(pedal), B.Y - 10 * (float)Math.Sin(pedal));
            using (var penOsc = new Pen(Color.FromArgb(20, 30, 80), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                var rod = Rodilla(caderaPos, pedalAtras, 30f);
                g.DrawLine(penOsc, caderaPos, rod);
                g.DrawLine(penOsc, rod, pedalAtras);
            }

            // Cuadro
            using (var cuadro = new Pen(Color.Crimson, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(cuadro, R, B);
                g.DrawLine(cuadro, B, S);
                g.DrawLine(cuadro, S, R);
                g.DrawLine(cuadro, S, H);
                g.DrawLine(cuadro, B, H);
                g.DrawLine(cuadro, H, F);
                g.DrawLine(cuadro, H, T);
                g.DrawLine(cuadro, T, G);
            }
            using (var asiento = new Pen(Color.Black, 5) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(asiento, S.X - 8, S.Y - 3, S.X + 4, S.Y - 3);

            // Pedal de adelante y biela
            var pedalFrente = new PointF(B.X + 10 * (float)Math.Cos(pedal), B.Y + 10 * (float)Math.Sin(pedal));
            using (var biela = new Pen(Color.DimGray, 3))
            {
                g.DrawLine(biela, pedalAtras, pedalFrente);
            }

            // Ciclista
            var hombro = new PointF(2, -68);
            using (var cuerpo = new Pen(Color.FromArgb(30, 50, 130), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(cuerpo, caderaPos, hombro);  // torso
                var rodF = Rodilla(caderaPos, pedalFrente, 30f);
                g.DrawLine(cuerpo, caderaPos, rodF);    // pierna delantera
                g.DrawLine(cuerpo, rodF, pedalFrente);
            }
            using (var brazo = new Pen(Color.FromArgb(240, 190, 150), 4) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(brazo, hombro, G);
            using (var piel = new SolidBrush(Color.FromArgb(240, 190, 150)))
                g.FillEllipse(piel, 0, -86, 16, 16);
            using (var casco = new SolidBrush(Color.OrangeRed))
                g.FillPie(casco, 0, -88, 16, 16, 180, 180);
        }

        private void DibujarRueda(Graphics g, PointF c)
        {
            using (var llanta = new Pen(Color.Black, 3))
                g.DrawEllipse(llanta, c.X - Radio, c.Y - Radio, Radio * 2, Radio * 2);
            using (var rayo = new Pen(Color.Gray, 1))
            {
                for (int k = 0; k < 6; k++)
                {
                    double a = giro + k * Math.PI / 3;
                    g.DrawLine(rayo, c.X, c.Y,
                        c.X + (float)(Radio * Math.Cos(a)), c.Y + (float)(Radio * Math.Sin(a)));
                }
            }
            g.FillEllipse(Brushes.DimGray, c.X - 3, c.Y - 3, 6, 6);
        }

        // Cinemática inversa de dos segmentos: calcula dónde queda la rodilla
        private static PointF Rodilla(PointF cadera, PointF pie, float largo)
        {
            float dx = pie.X - cadera.X, dy = pie.Y - cadera.Y;
            float dist = Math.Max((float)Math.Sqrt(dx * dx + dy * dy), 0.01f);
            float efectiva = Math.Min(dist, 2 * largo - 0.1f);
            float a = efectiva / 2;
            float alto = (float)Math.Sqrt(Math.Max(largo * largo - a * a, 0));
            float mx = cadera.X + dx / 2, my = cadera.Y + dy / 2;
            return new PointF(mx + dy / dist * alto, my - dx / dist * alto);
        }
    }
}