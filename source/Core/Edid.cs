using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MonitorInfo.Core
{
    /// <summary>What a monitor reports about itself in its EDID block. All fields are null when not reported.</summary>
    public sealed class EdidInfo
    {
        public bool ChecksumOk;
        public int Version, Revision;
        public string ManufacturerId;      // three letters, for example "DEL"
        public int ProductCode;
        public long? NumericSerial;        // 32-bit number in the header, null when 0
        public string SerialText;          // serial number descriptor
        public string ModelName;           // monitor name descriptor
        public int? Week;                  // 1..54, null when not given
        public int? Year;
        public bool YearIsModelYear;
        public bool? IsDigital;
        public double? WidthCm, HeightCm;
        public int? NativeWidth, NativeHeight;

        public double? DiagonalInches =>
            WidthCm == null || HeightCm == null ? (double?)null
            : Math.Sqrt(WidthCm.Value * WidthCm.Value + HeightCm.Value * HeightCm.Value) / 2.54;
    }

    /// <summary>Pure EDID decoder (VESA E-EDID 1.3/1.4 base block). No Windows calls.</summary>
    public static class Edid
    {
        public static EdidInfo Decode(byte[] b)
        {
            if (b == null || b.Length < 128) return null;
            var header = new byte[] { 0, 255, 255, 255, 255, 255, 255, 0 };
            for (var i = 0; i < 8; i++) if (b[i] != header[i]) return null;

            var e = new EdidInfo();
            var sum = 0;
            for (var i = 0; i < 128; i++) sum += b[i];
            e.ChecksumOk = sum % 256 == 0;

            var m = (b[8] << 8) | b[9];
            var id = new[] { (m >> 10) & 31, (m >> 5) & 31, m & 31 };
            var sb = new StringBuilder();
            foreach (var c in id) sb.Append(c >= 1 && c <= 26 ? (char)('A' + c - 1) : '?');
            e.ManufacturerId = sb.ToString();
            e.ProductCode = b[10] | (b[11] << 8);
            var serial = (long)b[12] | ((long)b[13] << 8) | ((long)b[14] << 16) | ((long)b[15] << 24);
            e.NumericSerial = serial == 0 ? (long?)null : serial;

            if (b[16] == 0xFF) { e.YearIsModelYear = true; e.Year = 1990 + b[17]; }
            else { if (b[16] >= 1 && b[16] <= 54) e.Week = b[16]; if (b[17] > 0) e.Year = 1990 + b[17]; }
            e.Version = b[18]; e.Revision = b[19];
            e.IsDigital = (b[20] & 0x80) != 0;
            if (b[21] > 0 && b[22] > 0) { e.WidthCm = b[21]; e.HeightCm = b[22]; }

            for (var off = 54; off <= 108; off += 18)
            {
                if (b[off] != 0 || b[off + 1] != 0)
                {
                    if (e.NativeWidth != null) continue;
                    var w = b[off + 2] | ((b[off + 4] & 0xF0) << 4);
                    var h = b[off + 5] | ((b[off + 7] & 0xF0) << 4);
                    if (w > 0 && h > 0) { e.NativeWidth = w; e.NativeHeight = h; }
                    var wmm = b[off + 12] | ((b[off + 14] & 0xF0) << 4);
                    var hmm = b[off + 13] | ((b[off + 14] & 0x0F) << 8);
                    if (wmm > 0 && hmm > 0) { e.WidthCm = wmm / 10.0; e.HeightCm = hmm / 10.0; } // more exact than whole cm
                }
                else if (b[off + 2] == 0)
                {
                    var tag = b[off + 3];
                    if (tag == 0xFC && e.ModelName == null) e.ModelName = Text(b, off + 5);
                    else if (tag == 0xFF && e.SerialText == null) e.SerialText = Text(b, off + 5);
                }
            }
            return e;
        }

        private static string Text(byte[] b, int start)
        {
            var sb = new StringBuilder();
            for (var i = start; i < start + 13; i++)
            {
                if (b[i] == 0x0A) break;
                if (b[i] >= 32 && b[i] < 127) sb.Append((char)b[i]);
            }
            var s = sb.ToString().Trim();
            return s.Length == 0 ? null : s;
        }

        private static readonly Dictionary<string, string> Makers = new Dictionary<string, string>
        {
            { "ACI", "ASUS" }, { "AUS", "ASUS" }, { "ACR", "Acer" }, { "AOC", "AOC" }, { "AUO", "AU Optronics" }, { "BNQ", "BenQ" },
            { "BOE", "BOE" }, { "CMN", "Chimei Innolux" }, { "CMO", "Chi Mei" }, { "DEL", "Dell" }, { "ENC", "Eizo" }, { "GSM", "LG" },
            { "HKC", "HKC" }, { "HPN", "HP" }, { "HWP", "HP" }, { "IVM", "Iiyama" }, { "LEN", "Lenovo" }, { "LGD", "LG Display" },
            { "LPL", "LG Philips" }, { "MSI", "MSI" }, { "NEC", "NEC" }, { "PHL", "Philips" }, { "SAM", "Samsung" }, { "SDC", "Samsung Display" },
            { "SHP", "Sharp" }, { "SNY", "Sony" }, { "TSB", "Toshiba" }, { "VSC", "ViewSonic" }, { "GBT", "Gigabyte" }, { "APP", "Apple" },
            { "MEI", "Panasonic" }, { "HSD", "HannStar" }, { "IVO", "InfoVision" }, { "CSO", "CSOT" }, { "TCL", "TCL" }, { "XMI", "Xiaomi" },
            { "MSF", "Microsoft" }, { "EIZ", "Eizo" }, { "FUS", "Fujitsu Siemens" }, { "NVD", "NVIDIA" }, { "RTK", "Realtek" },
        };

        /// <summary>Friendly maker name for a PNP ID, or null when unknown.</summary>
        public static string MakerName(string id) => id != null && Makers.TryGetValue(id, out var n) ? n : null;
    }
}
