using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MonitorInfo.Core;
using MonitorInfo.Sys;

namespace MonitorInfo.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();
        private static readonly DateTime Now = new DateTime(2026, 12, 21, 12, 0, 0);

        /// <summary>Builds a 128-byte EDID with a valid checksum.</summary>
        private static byte[] MakeEdid(string maker = "DEL", int product = 0x40F1, uint serial = 0x01020304, int week = 12, int year = 2024,
            int wcm = 60, int hcm = 34, int w = 2560, int h = 1440, string name = "Example 27Q", string serialText = "SN123456", bool timingFirst = true, bool fixChecksum = true)
        {
            var b = new byte[128];
            b[1] = b[2] = b[3] = b[4] = b[5] = b[6] = 0xFF;
            var m = ((maker[0] - 64) << 10) | ((maker[1] - 64) << 5) | (maker[2] - 64);
            b[8] = (byte)(m >> 8); b[9] = (byte)m;
            b[10] = (byte)product; b[11] = (byte)(product >> 8);
            b[12] = (byte)serial; b[13] = (byte)(serial >> 8); b[14] = (byte)(serial >> 16); b[15] = (byte)(serial >> 24);
            b[16] = (byte)week; b[17] = (byte)(year - 1990); b[18] = 1; b[19] = 4; b[20] = 0x80; b[21] = (byte)wcm; b[22] = (byte)hcm;
            var off = 54;
            if (timingFirst)
            {
                b[off] = 0x01; b[off + 1] = 0x1D; // pixel clock, non-zero
                b[off + 2] = (byte)(w & 0xFF); b[off + 4] = (byte)((w >> 8) << 4);
                b[off + 5] = (byte)(h & 0xFF); b[off + 7] = (byte)((h >> 8) << 4);
                off += 18;
            }
            Text(b, off, 0xFC, name); off += 18;
            Text(b, off, 0xFF, serialText);
            if (fixChecksum) { var sum = 0; for (var i = 0; i < 127; i++) sum += b[i]; b[127] = (byte)((256 - sum % 256) % 256); }
            return b;
        }

        private static void Text(byte[] b, int off, byte tag, string text)
        {
            b[off + 3] = tag;
            var bytes = Encoding.ASCII.GetBytes(text.Length < 13 ? text + "\n" : text);
            for (var i = 0; i < 13; i++) b[off + 5 + i] = i < bytes.Length ? bytes[i] : (byte)0x20;
        }

        private static MonitorItem Mon(EdidInfo e, long? conn = 5, bool primary = false) => new MonitorItem
        {
            DeviceName = @"\\.\DISPLAY1", Edid = e, MakerName = e == null ? null : Edid.MakerName(e.ManufacturerId), Width = 2560, Height = 1440, RefreshHz = 144,
            ScalePercent = 100, OrientationDegrees = 0, X = 0, Y = 0, ConnectionCode = conn, Primary = primary,
        };

        private static int Main(string[] args)
        {
            Run("EDID: valid block, checksum ok", () =>
            {
                var e = Edid.Decode(MakeEdid());
                Assert(e != null && e.ChecksumOk && e.Version == 1 && e.Revision == 4);
            });
            Run("EDID: bad checksum is reported, still decoded", () =>
            {
                var b = MakeEdid(); b[127] ^= 0x55;
                var e = Edid.Decode(b);
                Assert(e != null && !e.ChecksumOk && e.ManufacturerId == "DEL");
            });
            Run("EDID: bad header, null and short input give null", () =>
            {
                var b = MakeEdid(); b[0] = 1;
                Assert(Edid.Decode(b) == null && Edid.Decode(null) == null && Edid.Decode(new byte[64]) == null);
            });
            Run("EDID: manufacturer ID letters", () =>
            {
                Assert(Edid.Decode(MakeEdid("GSM")).ManufacturerId == "GSM");
                Assert(Edid.Decode(MakeEdid("AAA")).ManufacturerId == "AAA");
                Assert(Edid.Decode(MakeEdid("ZZZ")).ManufacturerId == "ZZZ");
                Assert(Edid.MakerName("DEL") == "Dell" && Edid.MakerName("GSM") == "LG" && Edid.MakerName("QQQ") == null);
            });
            Run("EDID: product code and numeric serial (little endian)", () =>
            {
                var e = Edid.Decode(MakeEdid(product: 0x40F1, serial: 0x01020304));
                Assert(e.ProductCode == 0x40F1 && e.NumericSerial == 0x01020304);
                Assert(Edid.Decode(MakeEdid(serial: 0)).NumericSerial == null);
            });
            Run("EDID: model name and serial descriptors", () =>
            {
                var e = Edid.Decode(MakeEdid(name: "Example 27Q", serialText: "SN123456"));
                Assert(e.ModelName == "Example 27Q" && e.SerialText == "SN123456", e.ModelName + "/" + e.SerialText);
                var none = Edid.Decode(MakeEdid(name: "", serialText: ""));
                Assert(none.ModelName == null && none.SerialText == null);
            });
            Run("EDID: a 13-character name without terminator", () =>
                Assert(Edid.Decode(MakeEdid(name: "ABCDEFGHIJKLM")).ModelName == "ABCDEFGHIJKLM"));
            Run("EDID: manufacture week and year, model year", () =>
            {
                var e = Edid.Decode(MakeEdid(week: 12, year: 2024));
                Assert(e.Week == 12 && e.Year == 2024 && !e.YearIsModelYear);
                Assert(Format.Made(e) == "Week 12 of 2024");
                var m = Edid.Decode(MakeEdid(week: 0xFF, year: 2022));
                Assert(m.YearIsModelYear && m.Year == 2022 && m.Week == null && Format.Made(m) == "Model year 2022");
                Assert(Format.Made(Edid.Decode(MakeEdid(week: 0, year: 2020))) == "2020");
            });
            Run("EDID: physical size and diagonal", () =>
            {
                var e = Edid.Decode(MakeEdid(wcm: 60, hcm: 34));
                Assert(e.WidthCm == 60 && e.HeightCm == 34);
                Assert(Math.Abs(e.DiagonalInches.Value - 27.15) < 0.05, e.DiagonalInches.ToString());
                Assert(Edid.Decode(MakeEdid(wcm: 0, hcm: 0)).DiagonalInches == null);
            });
            Run("EDID: native resolution from the first timing descriptor (4095 wide fits)", () =>
            {
                var e = Edid.Decode(MakeEdid(w: 2560, h: 1440));
                Assert(e.NativeWidth == 2560 && e.NativeHeight == 1440);
                var e2 = Edid.Decode(MakeEdid(w: 3840, h: 2160));
                Assert(e2.NativeWidth == 3840 && e2.NativeHeight == 2160);
                var e3 = Edid.Decode(MakeEdid(w: 1920, h: 1080));
                Assert(e3.NativeWidth == 1920 && e3.NativeHeight == 1080);
                var none = Edid.Decode(MakeEdid(timingFirst: false));
                Assert(none.NativeWidth == null && none.ModelName != null);
            });
            Run("Connection types map to names; internal ones are built-in", () =>
            {
                Assert(Format.Connection(5) == "HDMI" && Format.Connection(10) == "DisplayPort" && Format.Connection(4) == "DVI" && Format.Connection(0) == "VGA");
                Assert(Format.Connection(0x80000000L) == "Internal" && Format.Connection(null) == null && Format.Connection(999) == null);
                Assert(Format.IsInternal(6) && Format.IsInternal(11) && Format.IsInternal(0x80000000L) && !Format.IsInternal(5) && !Format.IsInternal(null));
            });
            Run("Orientation, mode and position text", () =>
            {
                Assert(Format.Orientation(0) == "Landscape" && Format.Orientation(90).StartsWith("Portrait") && Format.Orientation(7) == null);
                Assert(Format.Mode(1920, 1080, 60) == "1920 × 1080 at 60 Hz" && Format.Mode(1920, 1080, null) == "1920 × 1080" && Format.Mode(null, 1, 1) == null);
                Assert(Format.Position(-1920, 0) == "x -1920, y 0");
            });
            Run("Report: rows for an external display", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(Mon(Edid.Decode(MakeEdid()), 5, true));
                var sec = Report.Build(s, false).Single();
                Assert(sec.Title == "Display 1: Example 27Q (Primary)", sec.Title);
                string V(string l) => sec.Rows.Single(r => r.Label == l).Value;
                Assert(V("Type") == "External" && V("Manufacturer") == "Dell (DEL)" && V("Product code") == "40F1");
                Assert(V("Connection") == "HDMI" && V("Current mode") == "2560 × 1440 at 144 Hz" && V("Native resolution") == "2560 × 1440");
                Assert(V("Scaling") == "100%" && V("Primary display") == "Yes" && V("Serial number") == "SN123456");
                Assert(V("Physical size").Contains("27.2 inch"), V("Physical size"));
            });
            Run("Report: built-in panel is marked Built-in", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(Mon(Edid.Decode(MakeEdid(name: "")), 0x80000000L));
                var sec = Report.Build(s, false).Single();
                Assert(sec.Title == "Display 1: Built-in display", sec.Title);
                Assert(sec.Rows.Single(r => r.Label == "Type").Value == "Built-in");
            });
            Run("Report: missing EDID shows Not available, nothing throws", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(new MonitorItem());
                var sec = Report.Build(s, true).Single();
                Assert(sec.Title.StartsWith("Display 1: Unnamed display"));
                Assert(sec.Rows.Single(r => r.Label == "Serial number").Value == Format.NotAvailable);
                Assert(sec.Rows.Single(r => r.Label == "Manufacturer").Value == Format.NotAvailable);
                Assert(Report.ToText(Report.Build(new Snapshot(), true), Now, true).Contains("None found"));
            });
            Run("Report: unknown maker shows the three-letter ID", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(Mon(Edid.Decode(MakeEdid("QQQ"))));
                Assert(Report.Build(s, false).Single().Rows.Single(r => r.Label == "Manufacturer").Value == "QQQ");
            });
            Run("Hiding: serial text and number are gone, other rows unchanged", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(Mon(Edid.Decode(MakeEdid())));
                var shown = Report.Build(s, false).Single();
                var hidden = Report.Build(s, true).Single();
                Assert(hidden.Rows.Single(r => r.Label == "Serial number").Value == "Hidden");
                for (var i = 0; i < shown.Rows.Count; i++)
                    if (shown.Rows[i].Label != "Serial number") Assert(shown.Rows[i].Value == hidden.Rows[i].Value);
                var text = Report.ToText(Report.Build(s, true), Now, true);
                Assert(!text.Contains("SN123456") && text.Contains("Serial numbers are hidden"));
                var noText = new Snapshot(); noText.Monitors.Add(Mon(Edid.Decode(MakeEdid(serialText: ""))));
                Assert(Report.Build(noText, false).Single().Rows.Single(r => r.Label == "Serial number").Value == "16909060");
                Assert(!Report.ToText(Report.Build(noText, true), Now, true).Contains("16909060"));
            });
            Run("Report: several displays are numbered in order", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(Mon(Edid.Decode(MakeEdid()))); s.Monitors.Add(Mon(null));
                var l = Report.Build(s, true);
                Assert(l.Count == 2 && l[1].Title.StartsWith("Display 2:"));
            });
            Run("Text report layout", () =>
            {
                var s = new Snapshot(); s.Monitors.Add(Mon(Edid.Decode(MakeEdid())));
                var text = Report.ToText(Report.Build(s, false), Now, false);
                Assert(text.StartsWith("Monitor information") && text.Contains("Created: 21 Dec 2026, 12:00") && text.Contains("DISPLAY 1: EXAMPLE 27Q"));
                Assert(text.Contains("Connection:") && text.EndsWith(Environment.NewLine));
            });
            Run("Sample data is made up and complete", () =>
            {
                var s = Samples.Example();
                Assert(s.Monitors.Count == 2);
                var text = Report.ToText(Report.Build(s, false), Now, false);
                var up = text.ToUpperInvariant(); Assert(up.Contains("EXAMPLE 27Q") && up.Contains("BUILT-IN DISPLAY") &&  text.Contains("DisplayPort"));
                Assert(!text.Contains("Not available"), "sample has gaps");
            });

            if (args.Contains("--live"))
            {
                Run("Live: gathers this PC's displays (counts only)", () =>
                {
                    var sw = Stopwatch();
                    var s = Gatherer.Gather();
                    var withEdid = s.Monitors.Count(m => m.Edid != null);
                    var withConn = s.Monitors.Count(m => m.ConnectionCode != null);
                    var builtIn = s.Monitors.Count(Report.IsBuiltIn);
                    var primary = s.Monitors.Count(m => m.Primary);
                    var withMode = s.Monitors.Count(m => m.Width > 0 && m.RefreshHz > 0);
                    var withScale = s.Monitors.Count(m => m.ScalePercent > 0);
                    var checksum = s.Monitors.Count(m => m.Edid != null && m.Edid.ChecksumOk);
                    Console.WriteLine("       connection codes: " + string.Join(",", s.Monitors.Select(m => m.ConnectionCode?.ToString() ?? "none")));
                    Console.WriteLine($"       displays {s.Monitors.Count}, with EDID {withEdid} (checksum ok {checksum}), with connection type {withConn}, built-in {builtIn}, primary {primary}, with mode {withMode}, with scale {withScale}, failed groups {s.Failed.Count}, {sw.ElapsedMilliseconds} ms");
                    Assert(s.Monitors.Count >= 1 && primary == 1 && withMode == s.Monitors.Count);
                });
                Run("Live: hidden report has none of this PC's serial numbers", () =>
                {
                    var s = Gatherer.Gather();
                    var text = Report.ToText(Report.Build(s, true), DateTime.Now, true);
                    var secrets = s.Monitors.Where(m => m.Edid != null).SelectMany(m => new[] { m.Edid.SerialText, m.Edid.NumericSerial?.ToString() })
                        .Where(x => !string.IsNullOrEmpty(x) && x.Length > 3).ToList();
                    foreach (var secret in secrets) Assert(!text.Contains(secret), "a serial number is still in the report");
                    Console.WriteLine($"       serial values checked: {secrets.Count}");
                });
            }

            Console.WriteLine();
            Console.WriteLine($"{_passed} passed, {Failures.Count} failed");
            foreach (var f in Failures) Console.WriteLine("  FAIL " + f);
            return Failures.Count == 0 ? 0 : 1;
        }

        private static System.Diagnostics.Stopwatch Stopwatch() => System.Diagnostics.Stopwatch.StartNew();

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; Console.WriteLine("  ok   " + name); }
            catch (Exception ex) { Failures.Add(name + ": " + ex.Message); Console.WriteLine("  FAIL " + name + ": " + ex.Message); }
        }

        private static void Assert(bool condition, string detail = "") { if (!condition) throw new Exception("assertion failed " + detail); }
    }
}
