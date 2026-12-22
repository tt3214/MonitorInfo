using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MonitorInfo.Core;
using MonitorInfo.Sys;
using WUH.Shared;

namespace MonitorInfo.UI
{
    public sealed class MainForm : UtilityForm
    {
        private const int WindowWidth = 580;

        private readonly StatusPanel _status;
        private readonly Panel _scroll;
        private readonly TableLayoutPanel _table;
        private readonly CheckBox _hide;
        private readonly Button _copy, _save, _refresh;
        private Snapshot _snapshot;
        private int _loadId;

        public MainForm() : base("Monitor Information", "Every connected display: name, size, resolution and scaling.", WindowWidth)
        {
            _status = NewStatusPanel();
            _status.Margin = new Padding(0, 0, 0, S(10));
            Root.Controls.Add(_status);

            _scroll = new Panel
            {
                Size = new Size(ContentWidth, S(400)),
                AutoScroll = true,
                BackColor = Theme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, S(10)),
            };
            _table = new TableLayoutPanel
            {
                ColumnCount = 2,
                AutoSize = true,
                BackColor = Theme.Surface,
                Padding = new Padding(S(14), S(6), S(6), S(10)),
                Location = new Point(0, 0),
            };
            _scroll.Controls.Add(_table);
            Root.Controls.Add(_scroll);

            _hide = Option("Hide serial numbers (on screen, in the copy and in saved reports)");
            _hide.Checked = true;
            _hide.Margin = new Padding(0, 0, 0, S(10));
            _hide.CheckedChanged += (s, e) => Render();
            Root.Controls.Add(_hide);

            _copy = PrimaryButton("Copy all", 104);
            _save = SecondaryButton("Save report…", 116);
            _refresh = SecondaryButton("Refresh", 92);
            var close = SecondaryButton("Close", 80);
            _copy.Click += (s, e) => CopyAll();
            _save.Click += (s, e) => SaveReport();
            _refresh.Click += async (s, e) => await LoadAsync();
            close.Click += (s, e) => Close();
            Root.Controls.Add(ButtonRow(close, _refresh, _save, _copy));
            Root.Controls.Add(FooterLabel("Version " + Version + "  ·  Read-only. Nothing is changed, and nothing is sent anywhere. " +
                "Some monitors do not report every detail."));
            CancelButton = close;
            _copy.Enabled = _save.Enabled = false;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Theme.IsDark)
            {
                try { SetWindowTheme(_scroll.Handle, "DarkMode_Explorer", null); } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
            }
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            var id = ++_loadId;
            _refresh.Enabled = _copy.Enabled = _save.Enabled = false;
            _status.Show(StatusKind.Progress, "Reading the connected displays…");
            _status.Visible = true;
            Snapshot snap;
            if (Environment.GetEnvironmentVariable("WUH_SAMPLE") != null)
            {
                await Task.Delay(300);
                snap = Samples.Example();
            }
            else
            {
                snap = await Task.Run(() => Gatherer.Gather());
            }
            if (IsDisposed || id != _loadId) return;
            _snapshot = snap;
            var sample = Environment.GetEnvironmentVariable("WUH_SAMPLE");
            if (sample == "shown") _hide.Checked = false; // screenshots only
            Render();
            if (sample == "bottom") _scroll.AutoScrollPosition = new Point(0, 100000);
            if (snap.Failed.Count > 0)
                _status.Show(StatusKind.Warning, "Some details could not be read.", "Not available: " + string.Join(", ", snap.Failed) + ".");
            else
                _status.Visible = false;
            _refresh.Enabled = _copy.Enabled = _save.Enabled = true;
        }

        private List<Section> Sections() => Report.Build(_snapshot, _hide.Checked);

        private void Render()
        {
            if (_snapshot == null) return;
            var sections = Sections();
            var labelWidth = S(130);
            var scrollbar = SystemInformation.VerticalScrollBarWidth;
            var tableWidth = ContentWidth - S(4) - scrollbar;
            _scroll.SuspendLayout();
            _table.SuspendLayout();
            _table.Controls.Clear();
            _table.RowStyles.Clear();
            _table.ColumnStyles.Clear();
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, labelWidth));
            _table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, tableWidth - labelWidth - S(20)));
            var heading = new Font("Segoe UI Semibold", 10.5f);
            var first = true;
            var row = 0;
            foreach (var sec in sections)
            {
                var h = new Label
                {
                    Text = sec.Title, Font = heading, AutoSize = true, ForeColor = Theme.Primary, UseMnemonic = false,
                    Margin = new Padding(0, first ? S(4) : S(14), 0, S(2)),
                };
                first = false;
                _table.Controls.Add(h, 0, row);
                _table.SetColumnSpan(h, 2);
                row++;
                foreach (var r in sec.Rows)
                {
                    _table.Controls.Add(new Label { Text = r.Label, AutoSize = true, ForeColor = Theme.MutedText, Margin = new Padding(0, S(2), 0, S(2)), UseMnemonic = false }, 0, row);
                    _table.Controls.Add(new Label
                    {
                        Text = r.Value, AutoSize = true, ForeColor = r.Value == Format.NotAvailable ? Theme.MutedText : Theme.Text,
                        Margin = new Padding(0, S(2), 0, S(2)), MaximumSize = new Size(tableWidth - labelWidth - S(20), 0), UseMnemonic = false,
                    }, 1, row);
                    row++;
                }
            }
            _table.ResumeLayout();
            _scroll.ResumeLayout();
            _scroll.AutoScrollPosition = new Point(0, 0);
        }

        private string ReportText() => Report.ToText(Sections(), DateTime.Now, _hide.Checked);

        private void CopyAll()
        {
            try
            {
                Clipboard.SetText(ReportText());
                _status.Show(StatusKind.Success, "Copied to the clipboard.", _hide.Checked ? "Serial numbers are hidden in the copy." : "The copy includes serial numbers.");
                _status.Visible = true;
            }
            catch (ExternalException)
            {
                _status.Show(StatusKind.Error, "Could not copy.", "Another program is using the clipboard. Try again.");
                _status.Visible = true;
            }
        }

        private void SaveReport()
        {
            using (var dlg = new SaveFileDialog
            {
                Title = "Save report",
                Filter = "Text file (*.txt)|*.txt",
                FileName = "monitor-info.txt",
                DefaultExt = "txt",
                OverwritePrompt = true,
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, ReportText(), new UTF8Encoding(true));
                    _status.Show(StatusKind.Success, "Report saved.", dlg.FileName);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    _status.Show(StatusKind.Error, "The report could not be saved.", "Choose a different folder and try again.");
                }
                _status.Visible = true;
            }
        }
    }
}
