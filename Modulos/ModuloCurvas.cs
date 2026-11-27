using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SistemaIntegralGraficacion.Modulos
{
    public partial class ModuloCurvas : UserControl
    {
        private readonly List<PointF> puntos = new List<PointF>();

        public ModuloCurvas()
        {
            InitializeComponent();

            cmbCurva.Items.AddRange(new[]
            {
                "Bézier lineal (2 puntos)",
                "Bézier cuadrática (3 puntos)",
                "Bézier cúbica (4 puntos)",
                "Interpolación de Lagrange",
                "Interpolación de Newton",
                "Spline lineal",
                "Spline cuadrática",
                "Spline cúbica (natural)"
            });
            cmbCurva.SelectedIndex = 2;
            cmbCurva.SelectedIndexChanged += (s, e) => Reiniciar();

            picLienzo.MouseDown += picLienzo_MouseDown;
            picLienzo.Paint += picLienzo_Paint;
            ActualizarInfo();
        }

        // ---------- Utilidades de interfaz ----------
        private bool EsInterpolacion()
        {
            return cmbCurva.SelectedIndex >= 3;
        }

        // Cuántos puntos de control pide la curva elegida
        private int PuntosNecesarios()
        {
            return EsInterpolacion() ? 2 : cmbCurva.SelectedIndex + 2; // Bézier: 2, 3 o 4
        }

        private void Reiniciar()
        {
            puntos.Clear();
            ActualizarInfo();
            picLienzo.Invalidate();
        }

        private void ActualizarInfo()
        {
            if (EsInterpolacion())
                lblInfo.Text = $"Puntos: {puntos.Count} (mínimo 2, X distintas). Clic para agregar.";
            else
                lblInfo.Text = $"Puntos: {puntos.Count}/{PuntosNecesarios()}  (clic en el lienzo)";
        }

        // ---------- Eventos ----------
        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            Reiniciar();
        }

        // Eventos vacíos que el diseñador necesita (no borrar)
        private void cmbCurva_SelectedIndexChanged(object sender, EventArgs e)
        {
        }

        private void lblInfo_Click(object sender, EventArgs e)
        {
        }

        private void picLienzo_Click(object sender, EventArgs e)
        {
        }

        private void picLienzo_MouseDown(object sender, MouseEventArgs e)
        {
            if (EsInterpolacion())
            {
                // La X no puede repetirse, porque la curva es una función y = f(x)
                foreach (var p in puntos)
                {
                    if (Math.Abs(p.X - e.X) < 1)
                    {
                        lblInfo.Text = "Ya hay un punto con esa X. Haz clic en otra posición.";
                        return;
                    }
                }
            }
            else if (puntos.Count >= PuntosNecesarios())
            {
                puntos.Clear(); // al terminar una curva, el siguiente clic empieza otra
            }

            puntos.Add(new PointF(e.X, e.Y));
            ActualizarInfo();
            picLienzo.Invalidate();
        }

        private void picLienzo_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Puntos de control
            foreach (var p in puntos)
                g.FillEllipse(Brushes.Red, p.X - 4, p.Y - 4, 8, 8);

            if (EsInterpolacion())
            {
                if (puntos.Count >= 2)
                {
                    List<PointF> curva;
                    Color color;

                    switch (cmbCurva.SelectedIndex)
                    {
                        case 3:
                            curva = CalcularLagrange(puntos);
                            color = Color.Green;
                            break;
                        case 4:
                            curva = CalcularNewton(puntos);
                            color = Color.Green;
                            break;
                        case 5:
                            curva = CalcularSplineLineal(puntos);
                            color = Color.DarkOrange;
                            break;
                        case 6:
                            curva = CalcularSplineCuadratica(puntos);
                            color = Color.DarkOrange;
                            break;
                        default:
                            curva = CalcularSplineCubica(puntos);
                            color = Color.Purple;
                            break;
                    }

                    if (curva.Count > 1)
                        g.DrawLines(new Pen(color, 2), curva.ToArray());
                }
                return;
            }

            // Bézier: polígono de control y curva
            if (puntos.Count > 1)
                g.DrawLines(Pens.LightGray, puntos.ToArray());

            if (puntos.Count == PuntosNecesarios())
            {
                var curva = CalcularBezier(puntos, 100);
                g.DrawLines(new Pen(Color.Blue, 2), curva.ToArray());
            }
        }

        // ---------- Bézier (algoritmo de De Casteljau) ----------
        private List<PointF> CalcularBezier(List<PointF> control, int pasos)
        {
            var resultado = new List<PointF>();
            for (int i = 0; i <= pasos; i++)
            {
                float t = i / (float)pasos;
                resultado.Add(DeCasteljau(control, t));
            }
            return resultado;
        }

        private PointF DeCasteljau(List<PointF> control, float t)
        {
            var temp = new List<PointF>(control);
            while (temp.Count > 1)
            {
                var siguiente = new List<PointF>();
                for (int i = 0; i < temp.Count - 1; i++)
                {
                    float x = (1 - t) * temp[i].X + t * temp[i + 1].X;
                    float y = (1 - t) * temp[i].Y + t * temp[i + 1].Y;
                    siguiente.Add(new PointF(x, y));
                }
                temp = siguiente;
            }
            return temp[0];
        }

        // ---------- Interpolación de Lagrange ----------
        private List<PointF> CalcularLagrange(List<PointF> pts)
        {
            var resultado = new List<PointF>();
            float xMin = float.MaxValue, xMax = float.MinValue;
            foreach (var p in pts)
            {
                xMin = Math.Min(xMin, p.X);
                xMax = Math.Max(xMax, p.X);
            }

            for (float x = xMin; x <= xMax; x += 1f)
                resultado.Add(new PointF(x, EvaluarLagrange(pts, x)));

            return resultado;
        }

        private float EvaluarLagrange(List<PointF> pts, float x)
        {
            double suma = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                double termino = pts[i].Y;
                for (int j = 0; j < pts.Count; j++)
                {
                    if (j != i)
                        termino *= (x - pts[j].X) / (pts[i].X - pts[j].X);
                }
                suma += termino;
            }
            return (float)suma;
        }

        // ---------- Interpolación de Newton (diferencias divididas) ----------
        private List<PointF> CalcularNewton(List<PointF> pts)
        {
            int n = pts.Count;

            // Coeficientes: coef[0] = f[x0], coef[1] = f[x0,x1], ...
            double[] coef = new double[n];
            for (int i = 0; i < n; i++)
                coef[i] = pts[i].Y;

            for (int j = 1; j < n; j++)
            {
                for (int i = n - 1; i >= j; i--)
                    coef[i] = (coef[i] - coef[i - 1]) / (pts[i].X - pts[i - j].X);
            }

            float xMin = float.MaxValue, xMax = float.MinValue;
            foreach (var p in pts)
            {
                xMin = Math.Min(xMin, p.X);
                xMax = Math.Max(xMax, p.X);
            }

            var resultado = new List<PointF>();
            for (float x = xMin; x <= xMax; x += 1f)
            {
                // Evaluación anidada (forma de Horner para Newton)
                double valor = coef[n - 1];
                for (int i = n - 2; i >= 0; i--)
                    valor = valor * (x - pts[i].X) + coef[i];

                resultado.Add(new PointF(x, (float)valor));
            }
            return resultado;
        }

        // ---------- Splines ----------
        private List<PointF> Ordenar(List<PointF> pts)
        {
            var s = new List<PointF>(pts);
            s.Sort((a, b) => a.X.CompareTo(b.X));
            return s;
        }

        // Spline lineal: una recta entre cada par de puntos consecutivos
        private List<PointF> CalcularSplineLineal(List<PointF> pts)
        {
            return Ordenar(pts);
        }

        // Spline cuadrático: una parábola por tramo con pendiente continua.
        // En el primer tramo la pendiente inicial es la de la recta (primer tramo recto).
        private List<PointF> CalcularSplineCuadratica(List<PointF> pts)
        {
            var s = Ordenar(pts);
            int n = s.Count;

            // z[i] = pendiente de la curva en el punto i
            double[] z = new double[n];
            z[0] = (s[1].Y - s[0].Y) / (s[1].X - s[0].X);
            for (int i = 0; i < n - 1; i++)
            {
                double h = s[i + 1].X - s[i].X;
                z[i + 1] = 2 * (s[i + 1].Y - s[i].Y) / h - z[i];
            }

            var resultado = new List<PointF>();
            for (int i = 0; i < n - 1; i++)
            {
                double h = s[i + 1].X - s[i].X;
                for (float x = s[i].X; x < s[i + 1].X; x += 1f)
                {
                    double dx = x - s[i].X;
                    double y = s[i].Y + z[i] * dx + (z[i + 1] - z[i]) / (2 * h) * dx * dx;
                    resultado.Add(new PointF(x, (float)y));
                }
            }
            resultado.Add(s[n - 1]);
            return resultado;
        }

        // Spline cúbico natural: una cúbica por tramo, con S'' = 0 en los extremos.
        // Se resuelve un sistema tridiagonal para las segundas derivadas M[i].
        private List<PointF> CalcularSplineCubica(List<PointF> pts)
        {
            var s = Ordenar(pts);
            int n = s.Count;

            double[] h = new double[n - 1];
            for (int i = 0; i < n - 1; i++)
                h[i] = s[i + 1].X - s[i].X;

            double[] M = new double[n]; // M[0] = M[n-1] = 0 (natural)

            int m = n - 2; // incógnitas interiores
            if (m > 0)
            {
                double[] a = new double[m];
                double[] b = new double[m];
                double[] c = new double[m];
                double[] d = new double[m];

                for (int k = 0; k < m; k++)
                {
                    a[k] = h[k];
                    b[k] = 2 * (h[k] + h[k + 1]);
                    c[k] = h[k + 1];
                    d[k] = 6 * ((s[k + 2].Y - s[k + 1].Y) / h[k + 1]
                              - (s[k + 1].Y - s[k].Y) / h[k]);
                }

                // Algoritmo de Thomas (eliminación para matrices tridiagonales)
                for (int k = 1; k < m; k++)
                {
                    double w = a[k] / b[k - 1];
                    b[k] -= w * c[k - 1];
                    d[k] -= w * d[k - 1];
                }

                double[] sol = new double[m];
                sol[m - 1] = d[m - 1] / b[m - 1];
                for (int k = m - 2; k >= 0; k--)
                    sol[k] = (d[k] - c[k] * sol[k + 1]) / b[k];

                for (int k = 0; k < m; k++)
                    M[k + 1] = sol[k];
            }

            var resultado = new List<PointF>();
            for (int i = 0; i < n - 1; i++)
            {
                for (float x = s[i].X; x < s[i + 1].X; x += 1f)
                {
                    double izq = s[i + 1].X - x;
                    double der = x - s[i].X;
                    double y = M[i] * izq * izq * izq / (6 * h[i])
                             + M[i + 1] * der * der * der / (6 * h[i])
                             + (s[i].Y / h[i] - M[i] * h[i] / 6) * izq
                             + (s[i + 1].Y / h[i] - M[i + 1] * h[i] / 6) * der;
                    resultado.Add(new PointF(x, (float)y));
                }
            }
            resultado.Add(s[n - 1]);
            return resultado;
        }
    }
}