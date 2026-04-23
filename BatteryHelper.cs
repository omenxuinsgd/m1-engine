using System.Runtime.InteropServices;

namespace M_One_IO
{
    public class BatteryHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte Reserved1;
            public int BatteryLifeTime;
            public int BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll")]
        static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);

        public static BatteryInfo GetBattery()
        {
            if (!GetSystemPowerStatus(out SYSTEM_POWER_STATUS s))
                return null;

            return new BatteryInfo
            {
                Percent = s.BatteryLifePercent == 255 ? -1 : s.BatteryLifePercent,
                PluggedIn = s.ACLineStatus == 1,
                BatteryFlag = s.BatteryFlag
            };
        }
    }

    public class BatteryInfo
    {
        public int Percent { get; set; }   // -1 = unknown
        public bool PluggedIn { get; set; }
        public byte BatteryFlag { get; set; }
    }
}