using System;
using System.Globalization;

namespace MonitorInfo.Core
{
    public static class Format
    {
        public const string NotAvailable = "Not available";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static bool IsInternal(long? code) =>
            code != null && (code == 6 || code == 11 || code == 13 || code == 0x80000000L || code == -2147483648L);

        public static string Connection(long? code)
        {
            if (code == null) return null;
            switch (code.Value)
            {
                case 0: return "VGA";
                case 1: case 2: case 3: case 14: return "Analog video";
                case 4: return "DVI";
                case 5: return "HDMI";
                case 6: return "Internal (LVDS)";
                case 9: return "SDI";
                case 10: return "DisplayPort";
                case 11: return "Internal (embedded DisplayPort)";
                case 12: return "UDI";
                case 13: return "Internal (embedded UDI)";
                case 15: return "Wireless (Miracast)";
                case 16: return "Wired indirect display";
                case 0x80000000L: case -2147483648L: return "Internal";
                default: return null;
            }
        }

        public static string Orientation(int? degrees)
        {
            switch (degrees)
            {
                case 0: return "Landscape";
                case 90: return "Portrait (rotated 90°)";
                case 180: return "Landscape (flipped)";
                case 270: return "Portrait (rotated 270°)";
                default: return null;
            }
        }

        public static string Size(double? w, double? h, double? inches)
        {
            if (w == null || h == null || inches == null) return null;
            return w.Value.ToString("0.#", Inv) + " × " + h.Value.ToString("0.#", Inv) + " cm, " + inches.Value.ToString("0.0", Inv) + " inch diagonal";
        }

        public static string Made(EdidInfo e)
        {
            if (e == null || e.Year == null) return null;
            if (e.YearIsModelYear) return "Model year " + e.Year.Value;
            return e.Week != null ? "Week " + e.Week.Value + " of " + e.Year.Value : e.Year.Value.ToString(Inv);
        }

        public static string Mode(int? w, int? h, int? hz)
        {
            if (w == null || h == null) return null;
            return w.Value + " × " + h.Value + (hz != null && hz.Value > 1 ? " at " + hz.Value + " Hz" : "");
        }

        public static string Position(int? x, int? y) => x == null || y == null ? null : "x " + x.Value + ", y " + y.Value;
    }
}
