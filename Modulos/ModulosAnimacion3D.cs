using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloAnimacion3D : UserControl
    {
        private class Cuerpo
        {
            public string Nombre = "";
            public float Radio;          // tamaño del cuerpo
            public float Orbita;         // radio de la órbita
            public float Velocidad;      // radianes por cuadro
            public float Fase;           // ángulo actual en la órbita
            public float Inclinacion;    // inclinación del plano orbital
            public Color Color;
            public Cuerpo? Padre;        // alrededor de quién gira (null = fijo en el centro)
            public Vector3 Posicion;
        }

        private readonly List<Cuerpo> cuerpos = new List<Cuerpo>();
        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();

        private float yaw = -0.4f, pitch = 0.5f, zoom = 1.2f;   // cámara
        private float velocidad = 1f;                            // multiplicador de tiempo
        private bool pausado = false;
        private Point ultimoMouse;

        public ModuloAnimacion3D()
        {
            
            ConstruirInterfaz();
            CrearSistema();

            reloj.Interval = 30; // ~33 cuadros por segundo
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
            lienzo.BackColor = Color.Black;
            lienzo.Paint += Lienzo_Paint;
            lienzo.MouseDown += (s, e) => ultimoMouse = e.Location;
            lienzo.MouseMove += Lienzo_MouseMove;
            lienzo.MouseEnter += (s, e) => lienzo.Focus();
            lienzo.MouseWheel += (s, e) =>
            {
                zoom *= e.Delta > 0 ? 1.1f : 0.9f;
                zoom = Math.Max(0.3f, Math.Min(4f, zoom));
            };

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            var btnPausa = new Button { Text = "Pausar", AutoSize = true };
            btnPausa.Click += (s, e) =>
            {
                pausado = !pausado;
                btnPausa.Text = pausado ? "Reanudar" : "Pausar";
            };

            var btnRapido = new Button { Text = "Más rápido", AutoSize = true };
            btnRapido.Click += (s, e) => velocidad = Math.Min(velocidad * 1.5f, 10f);

            var btnLento = new Button { Text = "Más lento", AutoSize = true };
            btnLento.Click += (s, e) => velocidad = Math.Max(velocidad / 1.5f, 0.1f);

            var btnVista = new Button { Text = "Reiniciar vista", AutoSize = true };
            btnVista.Click += (s, e) => { yaw = -0.4f; pitch = 0.5f; zoom = 1.2f; };

            var ayuda = new Label
            {
                Text = "Arrastra con el mouse para girar la cámara. Rueda del mouse = zoom.",
                AutoSize = true,
                Margin = new Padding(12, 8, 3, 0)
            };

            barra.Controls.AddRange(new Control[] { btnPausa, btnRapido, btnLento, btnVista, ayuda });

            Controls.Add(lienzo);
            Controls.Add(barra);
        }

        private void Lienzo_MouseMove(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                yaw += (e.X - ultimoMouse.X) * 0.01f;
                pitch += (e.Y - ultimoMouse.Y) * 0.01f;
                pitch = Math.Max(-1.5f, Math.Min(1.5f, pitch));
                ultimoMouse = e.Location;
            }
        }

        // ---------- Modelo: Sol, planetas y una luna ----------
        private void CrearSistema()
        {
            cuerpos.Clear();

            var sol = new Cuerpo { Nombre = "Sol", Radio = 40, Color = Color.Gold };
            cuerpos.Add(sol);

            cuerpos.Add(new Cuerpo { Nombre = "Mercurio", Radio = 8, Orbita = 90, Velocidad = 0.045f, Inclinacion = 0.10f, Color = Color.Silver, Padre = sol, Fase = 0.5f });
            cuerpos.Add(new Cuerpo { Nombre = "Venus", Radio = 12, Orbita = 140, Velocidad = 0.032f, Inclinacion = 0.05f, Color = Color.Orange, Padre = sol, Fase = 2.0f });

            var tierra = new Cuerpo { Nombre = "Tierra", Radio = 13, Orbita = 200, Velocidad = 0.024f, Inclinacion = 0f, Color = Color.DodgerBlue, Padre = sol, Fase = 4.0f };
            cuerpos.Add(tierra);
            cuerpos.Add(new Cuerpo { Nombre = "Luna", Radio = 5, Orbita = 32, Velocidad = 0.12f, Inclinacion = 0.3f, Color = Color.LightGray, Padre = tierra });

            cuerpos.Add(new Cuerpo { Nombre = "Marte", Radio = 10, Orbita = 260, Velocidad = 0.018f, Inclinacion = 0.08f, Color = Color.OrangeRed, Padre = sol, Fase = 1.0f });
            cuerpos.Add(new Cuerpo { Nombre = "Júpiter", Radio = 24, Orbita = 340, Velocidad = 0.010f, Inclinacion = 0.02f, Color = Color.Peru, Padre = sol, Fase = 3.0f });

            Avanzar();
        }

        // Posición de un cuerpo respecto a su padre en una fase dada
        private Vector3 PuntoOrbita(Cuerpo c, float fase)
        {
            var local = new Vector3((float)Math.Cos(fase) * c.Orbita, 0, (float)Math.Sin(fase) * c.Orbita);
            local = Vector3.Transform(local, Matrix4x4.CreateRotationX(c.Inclinacion)); // plano inclinado
            return local + (c.Padre != null ? c.Padre.Posicion : Vector3.Zero);
        }

        private void Avanzar()
        {
            // El orden de la lista garantiza que el padre se calcula antes que sus lunas
            foreach (var c in cuerpos)
            {
                if (c.Padre == null) { c.Posicion = Vector3.Zero; continue; }
                c.Fase += c.Velocidad * velocidad;
                c.Posicion = PuntoOrbita(c, c.Fase);
            }
        }

        // ---------- Proyección en perspectiva ----------
        private Matrix4x4 Camara()
        {
            return Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateRotationX(pitch);
        }

        // Devuelve el punto en pantalla, la escala y la profundidad
        private (PointF punto, float escala, float prof) Proyectar(Vector3 p, Matrix4x4 cam)
        {
            Vector3 v = Vector3.Transform(p, cam);
            float dist = 1000f;
            float prof = dist + v.Z;
            float escala = dist / Math.Max(prof, 50f) * zoom;
            var punto = new PointF(lienzo.Width / 2f + v.X * escala,
                                   lienzo.Height / 2f - v.Y * escala);
            return (punto, escala, v.Z);
        }

        // ---------- Dibujo ----------
        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Matrix4x4 cam = Camara();

            // 1) Órbitas (anillos)
            using (var penOrbita = new Pen(Color.FromArgb(70, 255, 255, 255), 1))
            {
                foreach (var c in cuerpos)
                {
                    if (c.Padre == null) continue;
                    var anillo = new PointF[91];
                    for (int i = 0; i <= 90; i++)
                        anillo[i] = Proyectar(PuntoOrbita(c, i * 2f * (float)Math.PI / 90f), cam).punto;
                    g.DrawLines(penOrbita, anillo);
                }
            }

            // 2) Cuerpos ordenados por profundidad (algoritmo del pintor: lejos primero)
            var visibles = new List<(Cuerpo c, PointF p, float escala, float prof)>();
            foreach (var c in cuerpos)
            {
                var r = Proyectar(c.Posicion, cam);
                visibles.Add((c, r.punto, r.escala, r.prof));
            }
            visibles.Sort((a, b) => b.prof.CompareTo(a.prof));

            foreach (var v in visibles)
            {
                float radio = Math.Max(v.c.Radio * v.escala, 2f);

                if (v.c.Padre == null) // el Sol brilla
                {
                    using (var brillo = new SolidBrush(Color.FromArgb(60, 255, 200, 0)))
                        g.FillEllipse(brillo, v.p.X - radio * 1.6f, v.p.Y - radio * 1.6f, radio * 3.2f, radio * 3.2f);
                }

                using (var pincel = new SolidBrush(v.c.Color))
                    g.FillEllipse(pincel, v.p.X - radio, v.p.Y - radio, radio * 2, radio * 2);

                // Reflejo para dar sensación de volumen
                using (var luz = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                    g.FillEllipse(luz, v.p.X - radio * 0.6f, v.p.Y - radio * 0.7f, radio * 0.7f, radio * 0.7f);

                g.DrawString(v.c.Nombre, Font, Brushes.White, v.p.X + radio + 3, v.p.Y - 6);
            }

            g.DrawString($"Velocidad: ×{velocidad:0.0}", Font, Brushes.White, 8, lienzo.Height - 24);
        }

      
    }
}