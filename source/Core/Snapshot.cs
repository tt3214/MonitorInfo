using System;
using System.Collections.Generic;

namespace MonitorInfo.Core
{
    public sealed class MonitorItem
    {
        public string DeviceName;           // \\.\DISPLAY1
        public EdidInfo Edid;               // null when the monitor's EDID could not be read
        public string MakerName;            // friendly maker, null when unknown
        public int? Width, Height;          // current mode, pixels
        public int? RefreshHz;
        public int? ScalePercent;
        public int? OrientationDegrees;     // 0, 90, 180, 270
        public bool Primary;
        public int? X, Y;
        public long? ConnectionCode;        // D3DKMDT_VIDEO_OUTPUT_TECHNOLOGY, null when not reported
        public bool BuiltInOverride;        // sample data
    }

    public sealed class Snapshot
    {
        public List<MonitorItem> Monitors = new List<MonitorItem>();
        public List<string> Failed = new List<string>();
    }
}
