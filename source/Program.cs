using System;
using MonitorInfo.UI;
using WUH.Shared;

namespace MonitorInfo
{
    internal static class Program
    {
        [STAThread]
        private static void Main() => UtilityForm.RunApp("Monitor Information", () => new MainForm());
    }
}
