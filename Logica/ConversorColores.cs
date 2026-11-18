using System;
using System.Drawing;

namespace SistemaIntegralGraficacion.Logica
{
    public static class ConversorColores
    {
        // ---------- RGB <-> HEX ----------
        public static string RgbAHex(int r, int g, int b)
            => $"#{r:X2}{g:X2}{b:X2}";

        public static (int r, int g, int b) HexARgb(string hex)
        {
            hex = hex.Trim().TrimStart('#');
            if (hex.Length != 6)
                throw new FormatException("El HEX debe tener 6 dígitos, ej. #FF8800");
            return (Convert.ToInt32(hex.Substring(0, 2), 16),
                    Convert.ToInt32(hex.Substring(2, 2), 16),
                    Convert.ToInt32(hex.Substring(4, 2), 16));
        }

        // ---------- RGB <-> HSV ----------
        // H: 0-360, S y V: 0-100
        public static (double h, double s, double v) RgbAHsv(int r, int g, int b)
        {
            double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
            double max = Math.Max(rf, Math.Max(gf, bf));
            double min = Math.Min(rf, Math.Min(gf, bf));
            double delta = max - min;

            double h = CalcularMatiz(rf, gf, bf, max, delta);
            double s = max == 0 ? 0 : delta / max;
            return (h, s * 100, max * 100);
        }

        public static (int r, int g, int b) HsvARgb(double h, double s, double v)
        {
            s /= 100; v /= 100;
            double c = v * s;
            double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
            double m = v - c;
            return ComponerRgb(h, c, x, m);
        }

        // ---------- RGB <-> HSL ----------
        // H: 0-360, S y L: 0-100
        public static (double h, double s, double l) RgbAHsl(int r, int g, int b)
        {
            double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
            double max = Math.Max(rf, Math.Max(gf, bf));
            double min = Math.Min(rf, Math.Min(gf, bf));
            double delta = max - min;

            double h = CalcularMatiz(rf, gf, bf, max, delta);
            double l = (max + min) / 2;
            double s = delta == 0 ? 0 : delta / (1 - Math.Abs(2 * l - 1));
            return (h, s * 100, l * 100);
        }

        public static (int r, int g, int b) HslARgb(double h, double s, double l)
        {
            s /= 100; l /= 100;
            double c = (1 - Math.Abs(2 * l - 1)) * s;
            double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
            double m = l - c / 2;
            return ComponerRgb(h, c, x, m);
        }

        // ---------- Auxiliares ----------
        private static double CalcularMatiz(double r, double g, double b,
                                            double max, double delta)
        {
            if (delta == 0) return 0;
            double h;
            if (max == r) h = 60 * (((g - b) / delta) % 6);
            else if (max == g) h = 60 * (((b - r) / delta) + 2);
            else h = 60 * (((r - g) / delta) + 4);
            return h < 0 ? h + 360 : h;
        }

        private static (int, int, int) ComponerRgb(double h, double c, double x, double m)
        {
            double r, g, b;
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }

            return ((int)Math.Round((r + m) * 255),
                    (int)Math.Round((g + m) * 255),
                    (int)Math.Round((b + m) * 255));
        }
    }
}