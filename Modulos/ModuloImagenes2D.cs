using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SistemaIntegralGraficacion.Logica;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloImagenes2D : UserControl
    {
        private const int N = 800; // tamaño de los fractales (N x N píxeles)

        private Bitmap? original;  // última imagen cargada o fractal generado (para Restaurar)
        private Bitmap? baseImg;   // imagen con las operaciones geométricas aplicadas
        private Bitmap? vista;     // baseImg con los ajustes de color (lo que se ve)

        private readonly LienzoDoble lienzo = new LienzoDoble();
        private readonly Label lblEstado = new Label();
        private TrackBar tbBrillo = null!, tbContraste = null!, tbTransparencia = null!, tbTono = null!;
        private CheckBox chkGrises = null!;
        private NumericUpDown nudEscala = null!, nudAngulo = null!, nudNivel = null!;

        private Point selIni, selFin;
        private bool seleccionando, haySeleccion;

        public ModuloImagenes2D()
        {
            ConstruirInterfaz();
            Estado("Abre una imagen o genera un fractal.");
            Disposed += (s, e) => { original?.Dispose(); baseImg?.Dispose(); vista?.Dispose(); };
        }

        // =================== INTERFAZ (por código) ===================
        private void ConstruirInterfaz()
        {
            lienzo.Dock = DockStyle.Fill;
            lienzo.BackColor = Color.FromArgb(235, 235, 235);
            lienzo.Paint += Lienzo_Paint;
            lienzo.MouseDown += Lienzo_MouseDown;
            lienzo.MouseMove += Lienzo_MouseMove;
            lienzo.MouseUp += Lienzo_MouseUp;

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(4)
            };

            // Fila 1: archivo
            Boton(barra, "Abrir imagen", Abrir);
            Boton(barra, "Guardar", Guardar);
            barra.SetFlowBreak(Boton(barra, "Restaurar", Restaurar), true);

            // Fila 2: operaciones geométricas
            Boton(barra, "Voltear horizontal", () => Geometria(b => b.RotateFlip(RotateFlipType.RotateNoneFlipX)));
            Boton(barra, "Voltear vertical", () => Geometria(b => b.RotateFlip(RotateFlipType.RotateNoneFlipY)));
            Boton(barra, "Rotar 90° ↻", () => Geometria(b => b.RotateFlip(RotateFlipType.Rotate90FlipNone)));
            Boton(barra, "Rotar 90° ↺", () => Geometria(b => b.RotateFlip(RotateFlipType.Rotate270FlipNone)));
            nudAngulo = Numero(barra, "Ángulo:", -360, 360, 45);
            Boton(barra, "Rotar ángulo", RotarLibre);
            nudEscala = Numero(barra, "Escala %:", 10, 400, 50);
            Boton(barra, "Redimensionar", Redimensionar);
            barra.SetFlowBreak(Boton(barra, "Recortar selección", Recortar), true);

            // Fila 3: ajustes de color
            tbBrillo = Slider(barra, "Brillo", -100, 100, 0);
            tbContraste = Slider(barra, "Contraste", -100, 100, 0);
            tbTransparencia = Slider(barra, "Opacidad", 0, 100, 100);
            tbTono = Slider(barra, "Tono (°)", 0, 360, 0);
            chkGrises = new CheckBox { Text = "Escala de grises", AutoSize = true, Margin = new Padding(8, 6, 0, 0) };
            chkGrises.CheckedChanged += (s, e) => ActualizarVista();
            barra.Controls.Add(chkGrises);
            barra.SetFlowBreak(Boton(barra, "Fijar ajustes", FijarAjustes), true);

            // Fila 4: fractales
            nudNivel = Numero(barra, "Nivel:", 1, 7, 4);
            Boton(barra, "Mandelbrot", () => Fractal("Mandelbrot"));
            Boton(barra, "Copo de Koch", () => Fractal("Koch"));
            Boton(barra, "Triángulo de Sierpinski", () => Fractal("Sierpinski"));
            Boton(barra, "Esponja de Menger (2D)", () => Fractal("Menger"));
            Boton(barra, "Árbol fractal", () => Fractal("Arbol"));
            Boton(barra, "Helecho de Barnsley", () => Fractal("Helecho"));

            lblEstado.Dock = DockStyle.Top;
            lblEstado.Height = 24;
            lblEstado.TextAlign = ContentAlignment.MiddleLeft;
            lblEstado.Padding = new Padding(6, 0, 0, 0);

            Controls.Add(lienzo);
            Controls.Add(lblEstado);
            Controls.Add(barra);
        }

        private Button Boton(Control padre, string texto, Action accion)
        {
            var b = new Button { Text = texto, AutoSize = true };
            b.Click += (s, e) => accion();
            padre.Controls.Add(b);
            return b;
        }

        private TrackBar Slider(Control padre, string texto, int min, int max, int valor)
        {
            padre.Controls.Add(new Label { Text = texto, AutoSize = true, Margin = new Padding(8, 8, 0, 0) });
            var tb = new TrackBar
            {
                Minimum = min,
                Maximum = max,
                Value = valor,
                Width = 110,
                Height = 28,
                AutoSize = false,
                TickStyle = TickStyle.None
            };
            tb.Scroll += (s, e) => ActualizarVista();
            padre.Controls.Add(tb);
            return tb;
        }

        private NumericUpDown Numero(Control padre, string texto, int min, int max, int valor)
        {
            padre.Controls.Add(new Label { Text = texto, AutoSize = true, Margin = new Padding(8, 8, 0, 0) });
            var n = new NumericUpDown { Minimum = min, Maximum = max, Value = valor, Width = 60 };
            padre.Controls.Add(n);
            return n;
        }

        private void Estado(string texto)
        {
            lblEstado.Text = texto;
        }

        // =================== ARCHIVO ===================
        private void Abrir()
        {
            using (var dlg = new OpenFileDialog { Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Todos|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    using (var tmp = new Bitmap(dlg.FileName))
                    {
                        var copia = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(copia))
                            g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
                        Cargar(copia);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo abrir la imagen: " + ex.Message);
                }
            }
        }

        private void Guardar()
        {
            if (vista == null) { Estado("No hay nada que guardar."); return; }
            using (var dlg = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp", FileName = "imagen.png" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var formato = dlg.FilterIndex == 2 ? ImageFormat.Jpeg
                            : dlg.FilterIndex == 3 ? ImageFormat.Bmp : ImageFormat.Png;
                vista.Save(dlg.FileName, formato);
                Estado("Imagen guardada.");
            }
        }

        private void Cargar(Bitmap bmp)
        {
            original?.Dispose();
            original = bmp;
            Restaurar();
        }

        private void Restaurar()
        {
            if (original == null) return;
            baseImg?.Dispose();
            baseImg = new Bitmap(original);
            ReiniciarAjustes();
            haySeleccion = false;
            ActualizarVista();
        }

        private void ReiniciarAjustes()
        {
            tbBrillo.Value = 0;
            tbContraste.Value = 0;
            tbTransparencia.Value = 100;
            tbTono.Value = 0;
            chkGrises.Checked = false;
        }

        // =================== OPERACIONES GEOMÉTRICAS ===================
        private void Geometria(Action<Bitmap> op)
        {
            if (baseImg == null) { Estado("Primero abre una imagen o genera un fractal."); return; }
            op(baseImg);
            haySeleccion = false;
            ActualizarVista();
        }

        private void ReemplazarBase(Bitmap nuevo)
        {
            baseImg?.Dispose();
            baseImg = nuevo;
            haySeleccion = false;
            ActualizarVista();
        }

        private void RotarLibre()
        {
            if (baseImg == null) return;
            double a = (double)nudAngulo.Value * Math.PI / 180;
            double c = Math.Abs(Math.Cos(a)), s = Math.Abs(Math.Sin(a));
            int w = (int)Math.Ceiling(baseImg.Width * c + baseImg.Height * s);
            int h = (int)Math.Ceiling(baseImg.Width * s + baseImg.Height * c);

            var nuevo = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(nuevo))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TranslateTransform(w / 2f, h / 2f);
                g.RotateTransform((float)nudAngulo.Value);
                g.TranslateTransform(-baseImg.Width / 2f, -baseImg.Height / 2f);
                g.DrawImage(baseImg, 0, 0, baseImg.Width, baseImg.Height);
            }
            ReemplazarBase(nuevo);
        }

        private void Redimensionar()
        {
            if (baseImg == null) return;
            float f = (float)nudEscala.Value / 100f;
            int w = Math.Max(1, (int)(baseImg.Width * f));
            int h = Math.Max(1, (int)(baseImg.Height * f));
            if ((long)w * h > 40_000_000) { Estado("La imagen resultante sería demasiado grande."); return; }

            var nuevo = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(nuevo))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(baseImg, 0, 0, w, h);
            }
            ReemplazarBase(nuevo);
        }

        private void Recortar()
        {
            if (baseImg == null || !haySeleccion)
            {
                Estado("Arrastra el mouse sobre la imagen para elegir el área a recortar.");
                return;
            }
            var r = SeleccionEnImagen();
            if (r.Width < 2 || r.Height < 2) { Estado("El área seleccionada es muy pequeña."); return; }
            ReemplazarBase(baseImg.Clone(r, PixelFormat.Format32bppArgb));
        }

        // =================== AJUSTES DE COLOR (matrices de color) ===================
        private void ActualizarVista()
        {
            if (baseImg == null) return;
            vista?.Dispose();
            vista = AplicarColor(baseImg);
            Estado($"Imagen de {baseImg.Width} × {baseImg.Height} px");
            lienzo.Invalidate();
        }

        private void FijarAjustes()
        {
            if (vista == null) return;
            baseImg?.Dispose();
            baseImg = new Bitmap(vista);
            ReiniciarAjustes();
            ActualizarVista();
        }

        private Bitmap AplicarColor(Bitmap src)
        {
            float[][] m = Identidad();

            if (chkGrises.Checked) m = Mult(m, MatrizGrises());
            if (tbTono.Value != 0) m = Mult(m, MatrizTono(tbTono.Value));

            // Contraste (factor f) y brillo (desplazamiento) en una sola matriz
            float f = 1f + tbContraste.Value / 100f;
            float b = tbBrillo.Value / 100f;
            float t = 0.5f * (1f - f) + b;
            var mc = Identidad();
            mc[0][0] = mc[1][1] = mc[2][2] = f;
            mc[4][0] = mc[4][1] = mc[4][2] = t;
            m = Mult(m, mc);

            // Transparencia (canal alfa)
            var ma = Identidad();
            ma[3][3] = tbTransparencia.Value / 100f;
            m = Mult(m, ma);

            var res = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(res))
            using (var attr = new ImageAttributes())
            {
                attr.SetColorMatrix(new ColorMatrix(m));
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height),
                            0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attr);
            }
            return res;
        }

        private static float[][] Identidad()
        {
            var m = new float[5][];
            for (int i = 0; i < 5; i++) { m[i] = new float[5]; m[i][i] = 1f; }
            return m;
        }

        private static float[][] Mult(float[][] a, float[][] b)
        {
            var r = new float[5][];
            for (int i = 0; i < 5; i++)
            {
                r[i] = new float[5];
                for (int j = 0; j < 5; j++)
                    for (int k = 0; k < 5; k++)
                        r[i][j] += a[i][k] * b[k][j];
            }
            return r;
        }

        private static float[][] MatrizGrises()
        {
            float[] lum = { 0.299f, 0.587f, 0.114f }; // luminancia de cada canal
            var m = Identidad();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    m[i][j] = lum[i];
            return m;
        }

        // Rotación del tono alrededor del eje de grises
        private static float[][] MatrizTono(int grados)
        {
            double a = grados * Math.PI / 180, cs = Math.Cos(a), sn = Math.Sin(a);
            const double lr = 0.213, lg = 0.715, lb = 0.072;
            double[,] h =
            {
                { lr + cs * (1 - lr) + sn * (-lr), lg + cs * (-lg) + sn * (-lg),    lb + cs * (-lb) + sn * (1 - lb) },
                { lr + cs * (-lr) + sn * 0.143,    lg + cs * (1 - lg) + sn * 0.140, lb + cs * (-lb) + sn * (-0.283) },
                { lr + cs * (-lr) + sn * (-(1 - lr)), lg + cs * (-lg) + sn * lg,    lb + cs * (1 - lb) + sn * lb }
            };
            var m = Identidad();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    m[i][j] = (float)h[j, i];
            return m;
        }

        // =================== DIBUJO Y SELECCIÓN ===================
        private RectangleF RectImagen()
        {
            if (vista == null) return RectangleF.Empty;
            float esc = Math.Min((float)lienzo.Width / vista.Width, (float)lienzo.Height / vista.Height);
            float w = vista.Width * esc, h = vista.Height * esc;
            return new RectangleF((lienzo.Width - w) / 2f, (lienzo.Height - h) / 2f, w, h);
        }

        private Rectangle SeleccionEnImagen()
        {
            var rc = RectImagen();
            float esc = rc.Width / vista!.Width;
            int anchoImg = baseImg!.Width, altoImg = baseImg.Height;

            int x1 = Math.Clamp((int)((Math.Min(selIni.X, selFin.X) - rc.X) / esc), 0, anchoImg);
            int y1 = Math.Clamp((int)((Math.Min(selIni.Y, selFin.Y) - rc.Y) / esc), 0, altoImg);
            int x2 = Math.Clamp((int)((Math.Max(selIni.X, selFin.X) - rc.X) / esc), 0, anchoImg);
            int y2 = Math.Clamp((int)((Math.Max(selIni.Y, selFin.Y) - rc.Y) / esc), 0, altoImg);
            return Rectangle.FromLTRB(x1, y1, x2, y2);
        }

        private void Lienzo_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            if (vista == null)
            {
                g.DrawString("Abre una imagen o genera un fractal.", Font, Brushes.Gray, 12, 12);
                return;
            }

            var rc = RectImagen();
            // Tablero de ajedrez detrás: permite ver la transparencia
            using (var tablero = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.LightGray, Color.White))
                g.FillRectangle(tablero, rc);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(vista, rc);

            if (seleccionando || haySeleccion)
            {
                var r = Rectangle.FromLTRB(Math.Min(selIni.X, selFin.X), Math.Min(selIni.Y, selFin.Y),
                                           Math.Max(selIni.X, selFin.X), Math.Max(selIni.Y, selFin.Y));
                using (var pen = new Pen(Color.Red, 2) { DashStyle = DashStyle.Dash })
                    g.DrawRectangle(pen, r);
            }
        }

        private void Lienzo_MouseDown(object? sender, MouseEventArgs e)
        {
            if (vista == null) return;
            seleccionando = true;
            haySeleccion = false;
            selIni = selFin = e.Location;
        }

        private void Lienzo_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!seleccionando) return;
            selFin = e.Location;
            lienzo.Invalidate();
        }

        private void Lienzo_MouseUp(object? sender, MouseEventArgs e)
        {
            if (!seleccionando) return;
            seleccionando = false;
            selFin = e.Location;
            haySeleccion = Math.Abs(selFin.X - selIni.X) > 3 && Math.Abs(selFin.Y - selIni.Y) > 3;
            lienzo.Invalidate();
            if (haySeleccion) Estado("Área seleccionada. Pulsa «Recortar selección».");
        }

        // =================== FRACTALES ===================
        private void Fractal(string tipo)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                int n = (int)nudNivel.Value;
                Bitmap bmp;
                switch (tipo)
                {
                    case "Mandelbrot": bmp = Mandelbrot(n * 40); break;
                    case "Koch": bmp = NuevoBitmap(Color.White, g => Koch(g, Math.Min(n, 6))); break;
                    case "Sierpinski": bmp = NuevoBitmap(Color.White, g => Sierpinski(g, Math.Min(n, 8))); break;
                    case "Menger": bmp = NuevoBitmap(Color.White, g => Menger(g, Math.Min(n, 5))); break;
                    case "Arbol": bmp = NuevoBitmap(Color.White, g => Arbol(g, n)); break;
                    default: bmp = NuevoBitmap(Color.Black, g => Helecho(g, n * 30000)); break;
                }
                Cargar(bmp);
                Estado($"Fractal: {tipo} (nivel {n}). Puedes aplicarle las operaciones de imagen.");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private static Bitmap NuevoBitmap(Color fondo, Action<Graphics> dibujar)
        {
            var bmp = new Bitmap(N, N, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(fondo);
                dibujar(g);
            }
            return bmp;
        }

        // ---- Conjunto de Mandelbrot: z = z² + c ----
        private static Bitmap Mandelbrot(int maxIter)
        {
            var bmp = new Bitmap(N, N, PixelFormat.Format32bppArgb);
            int[] px = new int[N * N];
            int negro = unchecked((int)0xFF000000);

            for (int j = 0; j < N; j++)
            {
                double ci = -1.5 + 3.0 * j / (N - 1);
                for (int i = 0; i < N; i++)
                {
                    double cr = -2.2 + 3.2 * i / (N - 1);
                    double zr = 0, zi = 0;
                    int it = 0;
                    while (it < maxIter && zr * zr + zi * zi <= 4.0)
                    {
                        double t = zr * zr - zi * zi + cr;
                        zi = 2 * zr * zi + ci;
                        zr = t;
                        it++;
                    }

                    if (it == maxIter)
                        px[j * N + i] = negro;
                    else
                    {
                        double tono = 360.0 * Math.Pow(it / (double)maxIter, 0.4);
                        var (r, g, b) = ConversorColores.HsvARgb(tono, 100, 100);
                        px[j * N + i] = negro | (r << 16) | (g << 8) | b;
                    }
                }
            }

            var datos = bmp.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(px, 0, datos.Scan0, px.Length);
            bmp.UnlockBits(datos);
            return bmp;
        }

        // ---- Copo de nieve de Koch ----
        private static void Koch(Graphics g, int nivel)
        {
            float cx = N / 2f, cy = N / 2f + 40, radio = N * 0.40f;
            var v = new PointF[3];
            for (int k = 0; k < 3; k++)
            {
                double a = (-90 + 120 * k) * Math.PI / 180;
                v[k] = new PointF(cx + (float)(radio * Math.Cos(a)), cy + (float)(radio * Math.Sin(a)));
            }

            var puntos = new List<PointF>();
            for (int k = 0; k < 3; k++)
                KochLado(puntos, v[k], v[(k + 1) % 3], nivel);

            using (var relleno = new SolidBrush(Color.FromArgb(200, 120, 190, 255)))
                g.FillPolygon(relleno, puntos.ToArray());
            g.DrawPolygon(Pens.Navy, puntos.ToArray());
        }

        private static void KochLado(List<PointF> pts, PointF a, PointF b, int n)
        {
            if (n == 0) { pts.Add(a); return; }

            float dx = (b.X - a.X) / 3f, dy = (b.Y - a.Y) / 3f;
            var p1 = new PointF(a.X + dx, a.Y + dy);
            var p2 = new PointF(a.X + 2 * dx, a.Y + 2 * dy);

            // El pico se obtiene girando -60° el tercio central
            double ang = -Math.PI / 3;
            var pico = new PointF(p1.X + (float)(dx * Math.Cos(ang) - dy * Math.Sin(ang)),
                                  p1.Y + (float)(dx * Math.Sin(ang) + dy * Math.Cos(ang)));

            KochLado(pts, a, p1, n - 1);
            KochLado(pts, p1, pico, n - 1);
            KochLado(pts, pico, p2, n - 1);
            KochLado(pts, p2, b, n - 1);
        }

        // ---- Triángulo de Sierpinski ----
        private static void Sierpinski(Graphics g, int nivel)
        {
            var a = new PointF(N / 2f, 40);
            var b = new PointF(40, N - 60);
            var c = new PointF(N - 40, N - 60);
            using (var pincel = new SolidBrush(Color.FromArgb(30, 60, 160)))
                SierpinskiRec(g, pincel, a, b, c, nivel);
        }

        private static void SierpinskiRec(Graphics g, Brush pincel, PointF a, PointF b, PointF c, int n)
        {
            if (n == 0) { g.FillPolygon(pincel, new[] { a, b, c }); return; }
            var ab = Medio(a, b); var bc = Medio(b, c); var ca = Medio(c, a);
            SierpinskiRec(g, pincel, a, ab, ca, n - 1);
            SierpinskiRec(g, pincel, ab, b, bc, n - 1);
            SierpinskiRec(g, pincel, ca, bc, c, n - 1);
        }

        private static PointF Medio(PointF p, PointF q)
        {
            return new PointF((p.X + q.X) / 2f, (p.Y + q.Y) / 2f);
        }

        // ---- Esponja de Menger (vista 2D: la cara es la alfombra de Sierpinski) ----
        private static void Menger(Graphics g, int nivel)
        {
            g.SmoothingMode = SmoothingMode.None;
            using (var pincel = new SolidBrush(Color.FromArgb(150, 90, 30)))
                MengerRec(g, pincel, 20, 20, N - 40, nivel);
        }

        private static void MengerRec(Graphics g, Brush pincel, float x, float y, float lado, int n)
        {
            if (n == 0) { g.FillRectangle(pincel, x, y, lado, lado); return; }
            float t = lado / 3f;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (!(i == 1 && j == 1)) // se quita el cuadro central
                        MengerRec(g, pincel, x + i * t, y + j * t, t, n - 1);
        }

        // ---- Fractal de la naturaleza 1: árbol recursivo ----
        private static void Arbol(Graphics g, int nivel)
        {
            ArbolRec(g, N / 2f, N - 30, N * 0.22f, Math.PI / 2, Math.Min(nivel + 5, 12));
        }

        private static void ArbolRec(Graphics g, float x, float y, float largo, double ang, int prof)
        {
            if (prof == 0) return;
            float x2 = x + (float)(largo * Math.Cos(ang));
            float y2 = y - (float)(largo * Math.Sin(ang));

            Color color = prof > 4 ? Color.SaddleBrown : Color.ForestGreen;
            using (var pen = new Pen(color, Math.Max(1f, prof * 0.9f)))
                g.DrawLine(pen, x, y, x2, y2);

            double giro = 25 * Math.PI / 180;
            ArbolRec(g, x2, y2, largo * 0.75f, ang + giro, prof - 1);
            ArbolRec(g, x2, y2, largo * 0.75f, ang - giro, prof - 1);
        }

        // ---- Fractal de la naturaleza 2: helecho de Barnsley (IFS) ----
        private static void Helecho(Graphics g, int puntos)
        {
            g.SmoothingMode = SmoothingMode.None;
            var azar = new Random(1);
            double x = 0, y = 0;
            float escala = (N - 60) / 10f;

            using (var pincel = new SolidBrush(Color.LimeGreen))
            {
                for (int i = 0; i < puntos; i++)
                {
                    double r = azar.NextDouble(), nx, ny;
                    if (r < 0.01) { nx = 0; ny = 0.16 * y; }
                    else if (r < 0.86) { nx = 0.85 * x + 0.04 * y; ny = -0.04 * x + 0.85 * y + 1.6; }
                    else if (r < 0.93) { nx = 0.20 * x - 0.26 * y; ny = 0.23 * x + 0.22 * y + 1.6; }
                    else { nx = -0.15 * x + 0.28 * y; ny = 0.26 * x + 0.24 * y + 0.44; }
                    x = nx; y = ny;

                    if (i > 20)
                        g.FillRectangle(pincel, (float)(N / 2f + x * escala), (float)(N - 30 - y * escala), 1.5f, 1.5f);
                }
            }
        }
    }
}