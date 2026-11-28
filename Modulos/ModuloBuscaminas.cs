using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloBuscaminas : UserControl
    {
        private int filas = 9, columnas = 9, totalMinas = 10;
        private bool[,] mina = new bool[9, 9];
        private bool[,] abierta = new bool[9, 9];
        private bool[,] bandera = new bool[9, 9];
        private int[,] vecinas = new int[9, 9];
        private bool minasColocadas, terminado, victoria;
        private int explotadaF = -1, explotadaC = -1;
        private int segundos;
        private Image? logo;

        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly Label lblInfo = new Label();
        private readonly ComboBox cmbNivel = new ComboBox();
        private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();

        private static readonly Color[] ColoresNumero =
        {
            Color.Blue, Color.Green, Color.Red, Color.Navy,
            Color.Maroon, Color.Teal, Color.Black, Color.Gray
        };

        public ModuloBuscaminas()
        {
            ConstruirInterfaz();
            CargarLogoPorDefecto();
            NuevoJuego();

            reloj.Interval = 1000;
            reloj.Tick += (s, e) =>
            {
                if (minasColocadas && !terminado) segundos++;
                ActualizarInfo();
            };
            reloj.Start();
            Disposed += (s, e) => { reloj.Dispose(); logo?.Dispose(); };
        }

        // ---------- Interfaz (por código) ----------
        private void ConstruirInterfaz()
        {
            lienzo.Dock = DockStyle.Fill;
            lienzo.BackColor = Color.FromArgb(230, 235, 245);
            lienzo.Paint += Lienzo_Paint;
            lienzo.MouseDown += Lienzo_MouseDown;

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            cmbNivel.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbNivel.Width = 190;
            cmbNivel.Items.AddRange(new object[]
            {
                "Fácil (9×9, 10 minas)",
                "Medio (12×12, 24 minas)",
                "Difícil (16×16, 40 minas)"
            });
            cmbNivel.SelectedIndex = 0;
            cmbNivel.SelectedIndexChanged += (s, e) => NuevoJuego();

            var btnNuevo = new Button { Text = "Nuevo juego", AutoSize = true };
            btnNuevo.Click += (s, e) => NuevoJuego();

            var btnLogo = new Button { Text = "Cargar logo TESE...", AutoSize = true };
            btnLogo.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog { Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp|Todos|*.*" })
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        CargarLogo(dlg.FileName);
                        lienzo.Invalidate();
                    }
            };

            lblInfo.AutoSize = true;
            lblInfo.Margin = new Padding(12, 8, 3, 0);
            lblInfo.Font = new Font(Font, FontStyle.Bold);

            barra.Controls.AddRange(new Control[] { cmbNivel, btnNuevo, btnLogo, lblInfo });
            Controls.Add(lienzo);
            Controls.Add(barra);
        }

        // El logo se busca en Recursos\logo_tese.png junto al ejecutable;
        // si no existe, se dibuja un escudo con las siglas TESE
        private void CargarLogoPorDefecto()
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, "Recursos", "logo_tese.png");
            if (File.Exists(ruta)) CargarLogo(ruta);
        }

        private void CargarLogo(string ruta)
        {
            try
            {
                using (var tmp = Image.FromFile(ruta))
                {
                    logo?.Dispose();
                    logo = new Bitmap(tmp);
                }
            }
            catch
            {
                MessageBox.Show("No se pudo cargar el logo.");
            }
        }

        // ---------- Lógica del juego ----------
        private void NuevoJuego()
        {
            switch (cmbNivel.SelectedIndex)
            {
                case 1: filas = columnas = 12; totalMinas = 24; break;
                case 2: filas = columnas = 16; totalMinas = 40; break;
                default: filas = columnas = 9; totalMinas = 10; break;
            }

            mina = new bool[filas, columnas];
            abierta = new bool[filas, columnas];
            bandera = new bool[filas, columnas];
            vecinas = new int[filas, columnas];
            minasColocadas = terminado = victoria = false;
            explotadaF = explotadaC = -1;
            segundos = 0;
            ActualizarInfo();
            lienzo.Invalidate();
        }

        private bool Dentro(int f, int c)
        {
            return f >= 0 && f < filas && c >= 0 && c < columnas;
        }

        // Las minas se colocan después del primer clic para que nunca sea una mina
        private void ColocarMinas(int fSegura, int cSegura)
        {
            var azar = new Random();
            int puestas = 0;
            while (puestas < totalMinas)
            {
                int f = azar.Next(filas), c = azar.Next(columnas);
                if (mina[f, c]) continue;
                if (Math.Abs(f - fSegura) <= 1 && Math.Abs(c - cSegura) <= 1) continue;
                mina[f, c] = true;
                puestas++;
            }

            for (int f = 0; f < filas; f++)
                for (int c = 0; c < columnas; c++)
                {
                    int n = 0;
                    for (int df = -1; df <= 1; df++)
                        for (int dc = -1; dc <= 1; dc++)
                            if ((df != 0 || dc != 0) && Dentro(f + df, c + dc) && mina[f + df, c + dc])
                                n++;
                    vecinas[f, c] = n;
                }
            minasColocadas = true;
        }

        // Si la celda no tiene minas vecinas, se abren también sus vecinas
        private void Revelar(int f0, int c0)
        {
            var pila = new Stack<(int f, int c)>();
            pila.Push((f0, c0));
            while (pila.Count > 0)
            {
                var (f, c) = pila.Pop();
                if (!Dentro(f, c) || abierta[f, c] || bandera[f, c]) continue;
                abierta[f, c] = true;
                if (vecinas[f, c] == 0 && !mina[f, c])
                    for (int df = -1; df <= 1; df++)
                        for (int dc = -1; dc <= 1; dc++)
                            pila.Push((f + df, c + dc));
            }
        }

        private void ComprobarVictoria()
        {
            int abiertas = 0;
            for (int f = 0; f < filas; f++)
                for (int c = 0; c < columnas; c++)
                    if (abierta[f, c]) abiertas++;

            if (abiertas == filas * columnas - totalMinas)
            {
                terminado = victoria = true;
                for (int f = 0; f < filas; f++)
                    for (int c = 0; c < columnas; c++)
                        if (mina[f, c]) bandera[f, c] = true;
            }
        }

        private void ActualizarInfo()
        {
            int banderas = 0;
            foreach (bool b in bandera) if (b) banderas++;

            string estado = terminado ? (victoria ? "   ¡GANASTE!" : "   ¡BOOM! Perdiste") : "";
            lblInfo.Text = $"Minas: {totalMinas - banderas}   Tiempo: {segundos} s{estado}";
        }

        // ---------- Entrada del mouse ----------
        private int TamanoCelda()
        {
            return Math.Max(20, Math.Min(44, Math.Min((lienzo.Width - 20) / columnas,
                                                      (lienzo.Height - 20) / filas)));
        }

        private Point Origen(int celda)
        {
            return new Point((lienzo.Width - celda * columnas) / 2,
                             (lienzo.Height - celda * filas) / 2);
        }

        private void Lienzo_MouseDown(object? sender, MouseEventArgs e)
        {
            if (terminado) return;
            int celda = TamanoCelda();
            var o = Origen(celda);
            if (e.X < o.X || e.Y < o.Y) return;

            int col = (e.X - o.X) / celda, fila = (e.Y - o.Y) / celda;
            if (!Dentro(fila, col) || abierta[fila, col]) return;

            if (e.Button == MouseButtons.Right)
            {
                bandera[fila, col] = !bandera[fila, col];
            }
            else if (e.Button == MouseButtons.Left && !bandera[fila, col])
            {
                if (!minasColocadas) ColocarMinas(fila, col);

                if (mina[fila, col])
                {
                    terminado = true;
                    explotadaF = fila;
                    explotadaC = col;
                }
                else
                {
                    Revelar(fila, col);
                    ComprobarVictoria();
                }
            }
            ActualizarInfo();
            lienzo.Invalidate();
        }

        // ---------- Dibujo ----------
        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int celda = TamanoCelda();
            var o = Origen(celda);
            bool mostrarMinas = terminado && !victoria;

            using (var fuente = new Font("Segoe UI", celda * 0.45f, FontStyle.Bold))
            using (var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int f = 0; f < filas; f++)
                    for (int c = 0; c < columnas; c++)
                    {
                        var r = new Rectangle(o.X + c * celda, o.Y + f * celda, celda, celda);
                        bool abrirVisual = abierta[f, c] || (mostrarMinas && mina[f, c]);

                        if (abrirVisual)
                        {
                            bool explotada = f == explotadaF && c == explotadaC;
                            using (var fondo = new SolidBrush(explotada ? Color.IndianRed : Color.Gainsboro))
                                g.FillRectangle(fondo, r);
                            g.DrawRectangle(Pens.DarkGray, r);

                            if (mina[f, c])
                                DibujarLogo(g, r, celda);
                            else if (vecinas[f, c] > 0)
                                using (var pincel = new SolidBrush(ColoresNumero[vecinas[f, c] - 1]))
                                    g.DrawString(vecinas[f, c].ToString(), fuente, pincel, r, formato);
                        }
                        else
                        {
                            // Celda cerrada con aspecto en relieve
                            g.FillRectangle(Brushes.Silver, r);
                            g.DrawLine(Pens.White, r.Left, r.Top, r.Right - 1, r.Top);
                            g.DrawLine(Pens.White, r.Left, r.Top, r.Left, r.Bottom - 1);
                            g.DrawLine(Pens.Gray, r.Left, r.Bottom - 1, r.Right - 1, r.Bottom - 1);
                            g.DrawLine(Pens.Gray, r.Right - 1, r.Top, r.Right - 1, r.Bottom - 1);

                            if (bandera[f, c]) DibujarBandera(g, r);
                        }
                    }
            }
        }

        private void DibujarLogo(Graphics g, Rectangle r, int celda)
        {
            var dest = new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
            if (logo != null)
            {
                g.DrawImage(logo, dest);
                return;
            }

            // Escudo con las siglas TESE si no se encontró el logo
            g.FillEllipse(Brushes.Navy, dest);
            using (var fuente = new Font("Segoe UI", Math.Max(5f, celda * 0.2f), FontStyle.Bold))
            using (var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("TESE", fuente, Brushes.White, dest, formato);
        }

        private void DibujarBandera(Graphics g, Rectangle r)
        {
            float x = r.X + r.Width * 0.45f;
            using (var asta = new Pen(Color.Black, 2))
                g.DrawLine(asta, x, r.Y + r.Height * 0.2f, x, r.Y + r.Height * 0.8f);
            g.FillPolygon(Brushes.Red, new[]
            {
                new PointF(x, r.Y + r.Height * 0.2f),
                new PointF(x + r.Width * 0.35f, r.Y + r.Height * 0.35f),
                new PointF(x, r.Y + r.Height * 0.5f)
            });
            g.FillRectangle(Brushes.Black, r.X + r.Width * 0.3f, r.Y + r.Height * 0.78f, r.Width * 0.4f, r.Height * 0.08f);
        }
    }
}