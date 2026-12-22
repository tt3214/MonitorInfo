namespace MonitorInfo.Core
{
    /// <summary>Made-up data for website screenshots (WUH_SAMPLE=1). No real monitor serial numbers or models.</summary>
    public static class Samples
    {
        public static Snapshot Example()
        {
            var s = new Snapshot();
            s.Monitors.Add(new MonitorItem
            {
                DeviceName = @"\\.\DISPLAY1", MakerName = "Example Panels", BuiltInOverride = true, Primary = true,
                Width = 1920, Height = 1200, RefreshHz = 60, ScalePercent = 150, OrientationDegrees = 0, X = 0, Y = 0, ConnectionCode = 0x80000000L,
                Edid = new EdidInfo
                {
                    ChecksumOk = true, Version = 1, Revision = 4, ManufacturerId = "EXP", ProductCode = 0x04D2, NumericSerial = 123456789,
                    SerialText = "EX0000001", ModelName = "Built-in display", Week = 12, Year = 2025, IsDigital = true,
                    WidthCm = 28.7, HeightCm = 17.9, NativeWidth = 1920, NativeHeight = 1200,
                },
            });
            s.Monitors.Add(new MonitorItem
            {
                DeviceName = @"\\.\DISPLAY2", MakerName = "Example Displays", Primary = false,
                Width = 2560, Height = 1440, RefreshHz = 144, ScalePercent = 100, OrientationDegrees = 0, X = 1920, Y = 0, ConnectionCode = 10,
                Edid = new EdidInfo
                {
                    ChecksumOk = true, Version = 1, Revision = 4, ManufacturerId = "EXD", ProductCode = 0x27A1, NumericSerial = 987654321,
                    SerialText = "EX27Q000042", ModelName = "Example 27Q", Week = 34, Year = 2024, IsDigital = true,
                    WidthCm = 59.7, HeightCm = 33.6, NativeWidth = 2560, NativeHeight = 1440,
                },
            });
            return s;
        }
    }
}
