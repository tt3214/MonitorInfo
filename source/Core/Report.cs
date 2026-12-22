using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MonitorInfo.Core
{
    public sealed class Row
    {
        public string Label, Value;
        public bool Personal;
        public Row(string label, string value, bool personal = false) { Label = label; Value = value; Personal = personal; }
    }

    public sealed class Section
    {
        public string Title;
        public List<Row> Rows = new List<Row>();
        public Section(string title) { Title = title; }
        public Section Add(string label, string value, bool personal = false) { Rows.Add(new Row(label, value ?? Format.NotAvailable, personal)); return this; }
    }

    /// <summary>Turns a Snapshot into one section per display, and a text report.</summary>
    public static class Report
    {
        public const string Hidden = "Hidden";

        public static bool IsBuiltIn(MonitorItem m) => m.BuiltInOverride || Format.IsInternal(m.ConnectionCode);

        public static string FriendlyName(MonitorItem m)
        {
            var name = m.Edid?.ModelName;
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
            return IsBuiltIn(m) ? "Built-in display" : "Unnamed display";
        }

        public static List<Section> Build(Snapshot s, bool hideSerials)
        {
            var list = new List<Section>();
            var n = 0;
            foreach (var m in s.Monitors)
            {
                n++;
                var e = m.Edid;
                var title = "Display " + n + ": " + FriendlyName(m) + (IsBuiltIn(m) && !FriendlyName(m).StartsWith("Built-in", StringComparison.OrdinalIgnoreCase) ? " (Built-in)" : "") + (m.Primary ? " (Primary)" : "");
                var sec = new Section(title);
                sec.Add("Type", IsBuiltIn(m) ? "Built-in" : "External");
                sec.Add("Manufacturer", e == null ? null : (m.MakerName ?? e.ManufacturerId) + (m.MakerName != null ? " (" + e.ManufacturerId + ")" : ""));
                sec.Add("Product code", e == null ? null : e.ProductCode.ToString("X4"));
                var serial = e == null ? null : e.SerialText ?? (e.NumericSerial == null ? null : e.NumericSerial.Value.ToString());
                sec.Add("Serial number", serial, true);
                sec.Add("Made", Format.Made(e));
                sec.Add("EDID version", e == null ? null : e.Version + "." + e.Revision + (e.ChecksumOk ? "" : " (checksum mismatch)"));
                sec.Add("Physical size", e == null ? null : Format.Size(e.WidthCm, e.HeightCm, e.DiagonalInches));
                sec.Add("Native resolution", e?.NativeWidth == null ? null : Format.Mode(e.NativeWidth, e.NativeHeight, null));
                sec.Add("Current mode", Format.Mode(m.Width, m.Height, m.RefreshHz));
                sec.Add("Scaling", m.ScalePercent == null ? null : m.ScalePercent.Value + "%");
                sec.Add("Orientation", Format.Orientation(m.OrientationDegrees));
                sec.Add("Primary display", m.Primary ? "Yes" : "No");
                sec.Add("Position", Format.Position(m.X, m.Y));
                sec.Add("Connection", Format.Connection(m.ConnectionCode));
                list.Add(sec);
            }
            if (list.Count == 0) list.Add(new Section("Displays").Add("Connected displays", "None found"));

            if (hideSerials)
                foreach (var sec in list)
                    foreach (var r in sec.Rows)
                        if (r.Personal && r.Value != Format.NotAvailable) r.Value = Hidden;
            return list;
        }

        public static string ToText(List<Section> sections, DateTime now, bool hideSerials)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Monitor information");
            sb.AppendLine("Created: " + now.ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture));
            if (hideSerials) sb.AppendLine("Serial numbers are hidden.");
            foreach (var sec in sections)
            {
                sb.AppendLine();
                sb.AppendLine(sec.Title.ToUpperInvariant());
                var width = sec.Rows.Count == 0 ? 0 : sec.Rows.Max(r => r.Label.Length);
                foreach (var r in sec.Rows) sb.AppendLine((r.Label + ":").PadRight(width + 2) + r.Value);
            }
            return sb.ToString().TrimEnd() + Environment.NewLine;
        }
    }
}
