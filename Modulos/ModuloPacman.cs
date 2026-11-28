using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloPacman : UserControl
    {
        // ---------- Constantes ----------
        private const int S = 16;           // tamaño lógico de una celda (unidades)
        private const int V = 2;            // unidades que avanza cada paso
        private const int Cols = 19, Filas = 21;
        private const int TicksPoder = 440; // ≈ 7 segundos

        // Mapa: solo se define la mitad izquierda (10 columnas) y se refleja.
        // # muro | . libro | o libro dorado (poder) | P Alumno | G casa de profesores | D puerta
        private static readonly string[] Mitades =
        {
            "##########", // 0
            "#........#", // 1
            "#o##.###.#", // 2
            "#.........", // 3
            "#.##.#.###", // 4
            "#....#...#", // 5
            "####.###..", // 6
            "####.#....", // 7
            "####.#.##D", // 8
            ".......#GG", // 9  (fila del túnel)
            "####.#.###", // 10
            "####.#....", // 11
            "#.........", // 12
            "#.##.###.#", // 13
            "#........P", // 14
            "#o##.###.#", // 15
            "#.........", // 16
            "#.##.#.###", // 17
            "#....#...#", // 18
            "#.........", // 19
            "##########"  // 20
        };

        private enum Fase { Espera, Jugando, Pausa, Perdido, Ganado }
        private enum Est { Casa, Salida, Normal, Ojos }

        private class Fantasma
        {
            public string Nombre = "";
            public Color Color;
            public int Tipo;            // 0 persigue, 1 embosca, 2 impredecible, 3 tímido
            public int X, Y, Dx, Dy;    // posición en unidades lógicas y dirección
            public Est Estado;
            public bool Asustado;
            public int Espera;          // ticks antes de salir de la casa
        }

        private readonly (int dx, int dy)[] Dirs = { (0, -1), (-1, 0), (0, 1), (1, 0) };

        // ---------- Estado del juego ----------
        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        private readonly Label lblPuntos = new Label();
        private readonly Label lblLibros = new Label();
        private readonly Label lblEstado = new Label();
        private Button btnJugar = null!;
        private readonly Random azar = new Random();

        private char[,] mapa = new char[Filas, Cols];
        private int[,] distCasa = new int[Filas, Cols];    // distancias hacia el centro de la casa
        private int[,] distSalida = new int[Filas, Cols];  // distancias hacia la salida de la casa

        private int jx, jy, jdx, jdy;            // Alumno: posición y dirección
        private int deseadaX, deseadaY;          // dirección pedida con el teclado
        private int miraX = -1, miraY = 0;       // hacia dónde mira
        private float escalaJ = 1f;
        private int puntos, librosRestantes, poderTicks, combo, tick, anim;
        private Fase fase = Fase.Espera;
        private string atrapadoPor = "";
        private readonly List<Fantasma> profes = new List<Fantasma>();

        public ModuloPacman()
        {
            ConstruirInterfaz();
            Reiniciar();

            reloj.Interval = 16;
            reloj.Tick += (s, e) =>
            {
                if (!Visible) return;   // se detiene si estás en otra pestaña
                anim++;
                Actualizar();
                lienzo.Invalidate();
            };
            reloj.Start();

            Disposed += (s, e) => reloj.Dispose();
            VisibleChanged += (s, e) => { if (Visible) btnJugar.Focus(); };
        }

        // =================== INTERFAZ ===================
        private void ConstruirInterfaz()
        {
            lienzo.Dock = DockStyle.Fill;
            lienzo.BackColor = Color.Black;
            lienzo.Paint += Lienzo_Paint;

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            btnJugar = new Button { Text = "Iniciar", AutoSize = true };
            btnJugar.Click += (s, e) => AlternarJuego();

            var btnReiniciar = new Button { Text = "Reiniciar", AutoSize = true };
            btnReiniciar.Click += (s, e) => { Reiniciar(); btnJugar.Focus(); };

            foreach (var l in new[] { lblPuntos, lblLibros, lblEstado })
            {
                l.AutoSize = true;
                l.Margin = new Padding(14, 8, 3, 0);
                l.Font = new Font(Font, FontStyle.Bold);
            }

            barra.Controls.AddRange(new Control[] { btnJugar, btnReiniciar, lblPuntos, lblLibros, lblEstado });

            var leyenda = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(6, 2, 6, 0),
                Text = "Flechas o WASD para mover (P = pausa).  Profesores: Cálculo (rojo) te persigue · " +
                       "Álgebra (rosa) te embosca · Física (cian) es impredecible · Química (naranja) se acerca y se esconde.  " +
                       "Libro dorado = poder: el Alumno crece y los profesores se ponen azules."
            };

            Controls.Add(lienzo);
            Controls.Add(leyenda);
            Controls.Add(barra);
        }

        // =================== REINICIO ===================
        private static string Completa(string mitad)
        {
            var reves = mitad.Substring(0, 9).ToCharArray();
            Array.Reverse(reves);
            return mitad + new string(reves);
        }

        private static int Mod(int a, int b)
        {
            return ((a % b) + b) % b;
        }

        private void Reiniciar()
        {
            fase = Fase.Espera;
            btnJugar.Text = "Iniciar";
            puntos = 0; combo = 0; poderTicks = 0; tick = 0; escalaJ = 1f;
            librosRestantes = 0; atrapadoPor = "";

            for (int r = 0; r < Filas; r++)
            {
                string fila = Completa(Mitades[r]);
                for (int c = 0; c < Cols; c++)
                {
                    char ch = fila[c];
                    if (ch == 'P') { jx = c * S; jy = r * S; ch = ' '; }
                    else if (ch == 'G') ch = 'H';          // H = interior de la casa
                    else if (ch == '.' || ch == 'o') librosRestantes++;
                    mapa[r, c] = ch;
                }
            }

            jdx = jdy = 0; deseadaX = deseadaY = 0; miraX = -1; miraY = 0;

            distCasa = CalcularDistancias(9, 9);
            distSalida = CalcularDistancias(9, 7);

            profes.Clear();
            profes.Add(NuevoProfe("Prof. Cálculo", Color.Red, 0, 9, 7, -1, 0, Est.Normal, 0));
            profes.Add(NuevoProfe("Prof. Álgebra", Color.HotPink, 1, 9, 9, 0, -1, Est.Casa, 125));
            profes.Add(NuevoProfe("Prof. Física", Color.Cyan, 2, 8, 9, 1, 0, Est.Casa, 312));
            profes.Add(NuevoProfe("Prof. Química", Color.Orange, 3, 10, 9, -1, 0, Est.Casa, 500));

            ActualizarHud();
            lienzo.Invalidate();
        }

        private Fantasma NuevoProfe(string nombre, Color color, int tipo, int c, int r,
                                    int dx, int dy, Est estado, int espera)
        {
            return new Fantasma
            {
                Nombre = nombre,
                Color = color,
                Tipo = tipo,
                X = c * S,
                Y = r * S,
                Dx = dx,
                Dy = dy,
                Estado = estado,
                Espera = espera
            };
        }

        // Búsqueda en anchura: distancia (en celdas) de cada celda hasta el destino
        private int[,] CalcularDistancias(int tc, int tr)
        {
            var dist = new int[Filas, Cols];
            for (int r = 0; r < Filas; r++)
                for (int c = 0; c < Cols; c++)
                    dist[r, c] = int.MaxValue;

            var cola = new Queue<(int c, int r)>();
            dist[tr, tc] = 0;
            cola.Enqueue((tc, tr));

            while (cola.Count > 0)
            {
                var (c, r) = cola.Dequeue();
                foreach (var d in Dirs)
                {
                    int nr = r + d.dy;
                    if (nr < 0 || nr >= Filas) continue;
                    int nc = Mod(c + d.dx, Cols);
                    if (mapa[nr, nc] == '#' || dist[nr, nc] != int.MaxValue) continue;
                    dist[nr, nc] = dist[r, c] + 1;
                    cola.Enqueue((nc, nr));
                }
            }
            return dist;
        }

        private void AlternarJuego()
        {
            switch (fase)
            {
                case Fase.Espera:
                case Fase.Pausa:
                    fase = Fase.Jugando; btnJugar.Text = "Pausar"; break;
                case Fase.Jugando:
                    fase = Fase.Pausa; btnJugar.Text = "Reanudar"; break;
                default: // Perdido o Ganado
                    Reiniciar(); fase = Fase.Jugando; btnJugar.Text = "Pausar"; break;
            }
            btnJugar.Focus();
        }

        // Captura las flechas aunque un botón tenga el foco
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (Visible)
            {
                int ax = 0, ay = 0;
                bool direccion = true;
                switch (keyData)
                {
                    case Keys.Left: case Keys.A: ax = -1; break;
                    case Keys.Right: case Keys.D: ax = 1; break;
                    case Keys.Up: case Keys.W: ay = -1; break;
                    case Keys.Down: case Keys.S: ay = 1; break;
                    case Keys.P:
                        if (fase == Fase.Jugando || fase == Fase.Pausa) AlternarJuego();
                        return true;
                    default: direccion = false; break;
                }

                if (direccion)
                {
                    deseadaX = ax; deseadaY = ay;
                    if (fase == Fase.Espera) AlternarJuego();   // la primera flecha inicia la partida
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // =================== LÓGICA ===================
        private void Actualizar()
        {
            if (fase != Fase.Jugando) return;
            tick++;

            PasoJugador();

            if (poderTicks > 0)
            {
                poderTicks--;
                if (poderTicks == 0)
                    foreach (var f in profes) f.Asustado = false;
            }
            escalaJ += ((poderTicks > 0 ? 1.5f : 1f) - escalaJ) * 0.15f;

            foreach (var f in profes)
            {
                if (f.Estado == Est.Casa)
                {
                    if (--f.Espera <= 0) f.Estado = Est.Salida;
                    continue;
                }

                // Normales: un poco más lentos que el Alumno; asustados: la mitad; ojos: el doble
                int pasos = f.Estado == Est.Ojos ? 2
                          : f.Asustado ? (tick % 2 == 0 ? 1 : 0)
                          : (tick % 8 == 0 ? 0 : 1);
                for (int i = 0; i < pasos; i++) PasoFantasma(f);
            }

            Colisiones();

            if (fase == Fase.Jugando && librosRestantes == 0)
            {
                fase = Fase.Ganado;
                btnJugar.Text = "Jugar de nuevo";
            }
            ActualizarHud();
        }

        private bool LibreJugador(int c, int r)
        {
            if (r < 0 || r >= Filas) return false;
            char t = mapa[r, Mod(c, Cols)];
            return t != '#' && t != 'D' && t != 'H';
        }

        private bool LibreFantasma(int c, int r, Fantasma f)
        {
            if (r < 0 || r >= Filas) return false;
            char t = mapa[r, Mod(c, Cols)];
            if (t == '#') return false;
            // La casa solo se cruza al salir o al regresar convertido en ojos
            if (t == 'D' || t == 'H') return f.Estado == Est.Salida || f.Estado == Est.Ojos;
            return true;
        }

        private void PasoJugador()
        {
            if (jx % S == 0 && jy % S == 0)   // solo se decide en el centro de una celda
            {
                int c = Mod(jx / S, Cols), r = jy / S;

                if ((deseadaX != 0 || deseadaY != 0) && LibreJugador(c + deseadaX, r + deseadaY))
                {
                    jdx = deseadaX; jdy = deseadaY;
                }
                else if (!LibreJugador(c + jdx, r + jdy))
                {
                    jdx = 0; jdy = 0;
                }

                if (jdx != 0 || jdy != 0) { miraX = jdx; miraY = jdy; }
                ComerEn(c, r);
            }

            jx += jdx * V;
            jy += jdy * V;
            if (jx <= -S) jx += Cols * S;            // túnel
            else if (jx >= Cols * S) jx -= Cols * S;
        }

        private void ComerEn(int c, int r)
        {
            char t = mapa[r, c];
            if (t == '.')
            {
                mapa[r, c] = ' ';
                puntos += 10;
                librosRestantes--;
            }
            else if (t == 'o')
            {
                mapa[r, c] = ' ';
                puntos += 50;
                librosRestantes--;
                poderTicks = TicksPoder;
                combo = 0;
                foreach (var f in profes)
                {
                    if (f.Estado == Est.Ojos) continue;
                    f.Asustado = true;
                    if (f.Estado == Est.Normal) { f.Dx = -f.Dx; f.Dy = -f.Dy; } // dan la vuelta
                }
            }
        }

        private void PasoFantasma(Fantasma f)
        {
            if (f.X % S == 0 && f.Y % S == 0)
            {
                int c = Mod(f.X / S, Cols), r = f.Y / S;

                // Cambios de estado al llegar al centro de una celda
                if (f.Estado == Est.Ojos && c == 9 && r == 9)
                {
                    f.Estado = Est.Salida; f.Asustado = false; f.Dx = 0; f.Dy = 0;
                }
                else if (f.Estado == Est.Salida && c == 9 && r == 7)
                {
                    f.Estado = Est.Normal;
                }

                // Direcciones posibles (sin dar la vuelta, salvo callejón sin salida)
                var opc = new List<(int dx, int dy)>();
                foreach (var d in Dirs)
                {
                    if ((f.Dx != 0 || f.Dy != 0) && d.dx == -f.Dx && d.dy == -f.Dy) continue;
                    if (LibreFantasma(c + d.dx, r + d.dy, f)) opc.Add(d);
                }
                if (opc.Count == 0) opc.Add((-f.Dx, -f.Dy));

                var elegida = Elegir(f, opc, c, r);
                f.Dx = elegida.dx; f.Dy = elegida.dy;
            }

            f.X += f.Dx * V;
            f.Y += f.Dy * V;
            if (f.X <= -S) f.X += Cols * S;
            else if (f.X >= Cols * S) f.X -= Cols * S;
        }

        // Aquí vive la "personalidad" de cada profesor
        private (int dx, int dy) Elegir(Fantasma f, List<(int dx, int dy)> opc, int c, int r)
        {
            if (opc.Count == 1) return opc[0];

            // Ojos: regresan a la casa por el camino más corto. Salida: van a la puerta.
            if (f.Estado == Est.Ojos || f.Estado == Est.Salida)
            {
                var mapaDist = f.Estado == Est.Ojos ? distCasa : distSalida;
                var mejor = opc[0];
                int mejorD = int.MaxValue;
                foreach (var o in opc)
                {
                    int dd = mapaDist[r + o.dy, Mod(c + o.dx, Cols)];
                    if (dd < mejorD) { mejorD = dd; mejor = o; }
                }
                return mejor;
            }

            // Asustados: huyen sin rumbo (al azar)
            if (f.Asustado) return opc[azar.Next(opc.Count)];

            // Física (cian): impredecible, a veces decide al azar
            if (f.Tipo == 2 && azar.NextDouble() < 0.35) return opc[azar.Next(opc.Count)];

            int pc = Mod((jx + S / 2) / S, Cols);
            int pr = Math.Max(0, Math.Min(Filas - 1, (jy + S / 2) / S));
            int tx = pc, ty = pr;                       // Cálculo (rojo): persigue al Alumno

            if (f.Tipo == 1)                            // Álgebra (rosa): embosca 4 celdas adelante
            {
                tx = pc + 4 * miraX;
                ty = pr + 4 * miraY;
            }
            else if (f.Tipo == 3)                       // Química (naranja): tímido
            {
                int d2 = (pc - c) * (pc - c) + (pr - r) * (pr - r);
                if (d2 <= 64) { tx = 1; ty = 19; }      // si está cerca, se esconde en una esquina
            }

            var elegida = opc[0];
            int menor = int.MaxValue;
            foreach (var o in opc)
            {
                int nx = c + o.dx, ny = r + o.dy;
                int dd = (nx - tx) * (nx - tx) + (ny - ty) * (ny - ty);
                if (dd < menor) { menor = dd; elegida = o; }
            }
            return elegida;
        }

        private void Colisiones()
        {
            foreach (var f in profes)
            {
                if (f.Estado == Est.Casa || f.Estado == Est.Ojos) continue;
                if (Math.Abs(f.X - jx) < 12 && Math.Abs(f.Y - jy) < 12)
                {
                    if (f.Asustado)
                    {
                        f.Estado = Est.Ojos;
                        f.Asustado = false;
                        puntos += 200 * (1 << Math.Min(combo, 3));
                        combo++;
                    }
                    else
                    {
                        fase = Fase.Perdido;
                        atrapadoPor = f.Nombre;
                        btnJugar.Text = "Jugar de nuevo";
                        return;
                    }
                }
            }
        }

        private void ActualizarHud()
        {
            lblPuntos.Text = $"Puntos: {puntos}";
            lblLibros.Text = $"Libros restantes: {librosRestantes}";
            lblEstado.Text = poderTicks > 0 ? $"¡Poder! {(poderTicks + 61) / 62} s" : "";
        }

        // =================== DIBUJO ===================
        private bool EsMuro(int r, int c)
        {
            return r >= 0 && r < Filas && c >= 0 && c < Cols && mapa[r, c] == '#';
        }

        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = lienzo.Width, h = lienzo.Height;
            int cell = Math.Max(10, Math.Min((w - 10) / Cols, (h - 10) / Filas));
            float k = cell / (float)S;
            int ox = (w - cell * Cols) / 2, oy = (h - cell * Filas) / 2;

            g.SetClip(new Rectangle(ox, oy, cell * Cols, cell * Filas));
            DibujarLaberinto(g, cell, ox, oy);
            DibujarZonas(g, cell, ox, oy);
            DibujarLibros(g, cell, ox, oy);
            foreach (var f in profes) DibujarProfesor(g, f, k, ox, oy);
            DibujarAlumno(g, k, ox, oy);
            g.ResetClip();

            DibujarMensaje(g, w, h);
        }

        private void DibujarLaberinto(Graphics g, int cell, int ox, int oy)
        {
            using (var fondoMuro = new SolidBrush(Color.FromArgb(18, 24, 80)))
            using (var borde = new Pen(Color.FromArgb(70, 110, 255), Math.Max(2f, cell * 0.12f)))
            using (var puerta = new Pen(Color.HotPink, Math.Max(2f, cell * 0.15f)))
            {
                for (int r = 0; r < Filas; r++)
                    for (int c = 0; c < Cols; c++)
                    {
                        var rc = new Rectangle(ox + c * cell, oy + r * cell, cell, cell);
                        if (mapa[r, c] == '#')
                        {
                            g.FillRectangle(fondoMuro, rc);
                            if (!EsMuro(r - 1, c)) g.DrawLine(borde, rc.Left, rc.Top, rc.Right, rc.Top);
                            if (!EsMuro(r + 1, c)) g.DrawLine(borde, rc.Left, rc.Bottom, rc.Right, rc.Bottom);
                            if (!EsMuro(r, c - 1)) g.DrawLine(borde, rc.Left, rc.Top, rc.Left, rc.Bottom);
                            if (!EsMuro(r, c + 1)) g.DrawLine(borde, rc.Right, rc.Top, rc.Right, rc.Bottom);
                        }
                        else if (mapa[r, c] == 'D')
                        {
                            g.DrawLine(puerta, rc.Left, rc.Top + cell / 2, rc.Right, rc.Top + cell / 2);
                        }
                    }
            }
        }

        // Rótulos del campus sobre los bloques de muro
        private void DibujarZonas(Graphics g, int cell, int ox, int oy)
        {
            using (var fuente = new Font("Segoe UI", Math.Max(5f, cell * 0.30f), FontStyle.Bold))
            using (var pincel = new SolidBrush(Color.FromArgb(170, 170, 190, 255)))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                void Zona(string texto, int c0, int r0, int ancho, int alto)
                {
                    g.DrawString(texto, fuente, pincel,
                        new Rectangle(ox + c0 * cell, oy + r0 * cell, ancho * cell, alto * cell), fmt);
                }

                Zona("EDIFICIO A", 0, 6, 4, 3);
                Zona("BIBLIOTECA", 0, 10, 4, 2);
                Zona("EDIFICIO B", 15, 6, 4, 3);
                Zona("CAFETERÍA", 15, 10, 4, 2);
                Zona("SALA DE PROFES", 8, 9, 3, 1);
            }
        }

        private void DibujarLibros(Graphics g, int cell, int ox, int oy)
        {
            using (var tapa = new SolidBrush(Color.FromArgb(230, 140, 40)))
            using (var paginas = new SolidBrush(Color.WhiteSmoke))
            using (var oro = new SolidBrush(Color.Gold))
            using (var lomo = new Pen(Color.DarkGoldenrod, 2))
            {
                for (int r = 0; r < Filas; r++)
                    for (int c = 0; c < Cols; c++)
                    {
                        char t = mapa[r, c];
                        if (t != '.' && t != 'o') continue;
                        float cx = ox + (c + 0.5f) * cell, cy = oy + (r + 0.5f) * cell;

                        if (t == '.')
                        {
                            float bw = cell * 0.34f, bh = cell * 0.42f;
                            g.FillRectangle(tapa, cx - bw / 2, cy - bh / 2, bw, bh);
                            g.FillRectangle(paginas, cx - bw / 2 + bw * 0.25f, cy - bh / 2 + bh * 0.12f, bw * 0.68f, bh * 0.76f);
                        }
                        else
                        {
                            float pulso = 0.85f + 0.15f * (float)Math.Sin(anim * 0.15);
                            float bw = cell * 0.7f * pulso, bh = cell * 0.8f * pulso;
                            g.FillRectangle(oro, cx - bw / 2, cy - bh / 2, bw, bh);
                            g.DrawRectangle(lomo, cx - bw / 2, cy - bh / 2, bw, bh);
                            g.DrawLine(lomo, cx - bw / 2 + bw * 0.25f, cy - bh / 2, cx - bw / 2 + bw * 0.25f, cy + bh / 2);
                        }
                    }
            }
        }

        private void DibujarAlumno(Graphics g, float k, int ox, int oy)
        {
            float cx = ox + (jx + S / 2f) * k, cy = oy + (jy + S / 2f) * k;
            float tam = S * k * 0.85f * escalaJ;      // crece con el libro dorado
            float ang = (float)(Math.Atan2(miraY, miraX) * 180 / Math.PI);
            bool mueve = fase == Fase.Jugando && (jdx != 0 || jdy != 0);
            float boca = mueve ? 8 + 32 * Math.Abs((float)Math.Sin(anim * 0.35)) : 25;

            if (poderTicks > 0)
                using (var aura = new Pen(Color.FromArgb(160, Color.Gold), 3))
                    g.DrawEllipse(aura, cx - tam * 0.62f, cy - tam * 0.62f, tam * 1.24f, tam * 1.24f);

            using (var amarillo = new SolidBrush(Color.Gold))
                g.FillPie(amarillo, cx - tam / 2, cy - tam / 2, tam, tam, ang + boca, 360 - 2 * boca);
            g.FillEllipse(Brushes.Black, cx - tam * 0.05f, cy - tam * 0.32f, tam * 0.12f, tam * 0.12f);
        }

        private GraphicsPath CuerpoFantasma(float x, float y, float tam)
        {
            var path = new GraphicsPath();
            path.AddArc(x, y, tam, tam, 180, 180);                       // cabeza redonda
            path.AddLine(x + tam, y + tam / 2, x + tam, y + tam);        // costado derecho
            float diente = tam / 3f;
            for (int i = 0; i < 3; i++)                                  // falda con tres picos
            {
                float xr = x + tam - i * diente;
                path.AddLine(xr, y + tam, xr - diente / 2, y + tam - tam * 0.2f);
                path.AddLine(xr - diente / 2, y + tam - tam * 0.2f, xr - diente, y + tam);
            }
            path.CloseFigure();
            return path;
        }

        private void DibujarProfesor(Graphics g, Fantasma f, float k, int ox, int oy)
        {
            float tam = S * k * 0.9f;
            float cx = ox + (f.X + S / 2f) * k, cy = oy + (f.Y + S / 2f) * k;
            if (f.Estado == Est.Casa) cy += (float)Math.Sin(anim * 0.2 + f.Tipo) * k * 1.5f;
            float x = cx - tam / 2, y = cy - tam / 2;

            if (f.Estado != Est.Ojos)
            {
                Color col = f.Color;
                if (f.Asustado)
                {
                    bool parpadeo = poderTicks < 125 && (anim / 8) % 2 == 0;   // avisa que el poder termina
                    col = parpadeo ? Color.White : Color.RoyalBlue;
                }
                using (var cuerpo = CuerpoFantasma(x, y, tam))
                using (var pincel = new SolidBrush(col))
                    g.FillPath(pincel, cuerpo);

                // Birrete de graduación: es un profesor
                float bw = tam * 0.9f;
                g.FillRectangle(Brushes.Black, cx - bw * 0.28f, y + tam * 0.06f, bw * 0.56f, tam * 0.14f);
                g.FillPolygon(Brushes.Black, new[]
                {
                    new PointF(cx - bw / 2, y), new PointF(cx, y - tam * 0.18f),
                    new PointF(cx + bw / 2, y), new PointF(cx, y + tam * 0.14f)
                });
                using (var borla = new Pen(Color.Gold, Math.Max(1f, tam * 0.05f)))
                    g.DrawLine(borla, cx, y - tam * 0.02f, cx + bw * 0.45f, y + tam * 0.16f);
            }

            // Ojos
            float ow = tam * 0.24f;
            if (f.Asustado && f.Estado != Est.Ojos)
            {
                g.FillEllipse(Brushes.WhiteSmoke, x + tam * 0.3f - ow / 4, y + tam * 0.42f, ow / 2, ow / 2);
                g.FillEllipse(Brushes.WhiteSmoke, x + tam * 0.7f - ow / 4, y + tam * 0.42f, ow / 2, ow / 2);
            }
            else
            {
                float px = f.Dx * tam * 0.06f, py = f.Dy * tam * 0.06f;   // las pupilas miran hacia donde avanza
                foreach (float ex in new[] { 0.3f, 0.7f })
                {
                    g.FillEllipse(Brushes.White, x + tam * ex - ow / 2, y + tam * 0.4f - ow / 2, ow, ow * 1.15f);
                    g.FillEllipse(Brushes.Navy, x + tam * ex - ow / 4 + px, y + tam * 0.4f - ow / 4 + py, ow / 2, ow / 2);
                }
            }
        }

        private void DibujarMensaje(Graphics g, int w, int h)
        {
            string titulo = "", sub = "";
            Color color = Color.White;

            switch (fase)
            {
                case Fase.Espera:
                    titulo = "¡Recoge todos los libros!";
                    sub = "Pulsa Iniciar o mueve con las flechas";
                    color = Color.Gold; break;
                case Fase.Pausa:
                    titulo = "PAUSA"; sub = "Pulsa Reanudar o P";
                    color = Color.White; break;
                case Fase.Perdido:
                    titulo = "NO PROMOVIDO";
                    sub = $"Te atrapó {atrapadoPor}. Pulsa «Jugar de nuevo».";
                    color = Color.Red; break;
                case Fase.Ganado:
                    titulo = "¡PROMOVIDO!";
                    sub = $"Reuniste todos los libros. Puntos: {puntos}";
                    color = Color.LimeGreen; break;
            }
            if (titulo == "") return;

            using (var velo = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
                g.FillRectangle(velo, 0, h / 2 - 70, w, 140);

            using (var f1 = new Font("Segoe UI", Math.Max(18f, Math.Min(w / 14f, 56f)), FontStyle.Bold))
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