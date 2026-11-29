// MD102 Control - reads the mouse battery level that Windows already gets over
// Bluetooth (the same number shown in Settings > Bluetooth & devices).
// It only works over Bluetooth: the 2.4 GHz USB dongle doesn't report battery.

using System;
using System.Runtime.InteropServices;
using System.Text;

namespace MD102Control
{
    internal sealed class BatteryStatus
    {
        public bool Checked;
        public bool DeviceFound;
        public string DeviceName = "";
        public int Percent = -1;
        public DateTime When = DateTime.MinValue;
    }

    internal static class Battery
    {
        // DEVPKEY_Bluetooth_Battery (what Windows Settings uses)
        static readonly Native.DEVPROPKEY BatteryKey = new Native.DEVPROPKEY(new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), 2);
        static readonly Native.DEVPROPKEY FriendlyNameKey = new Native.DEVPROPKEY(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
        static readonly Native.DEVPROPKEY NameKey = new Native.DEVPROPKEY(new Guid("b725f130-47ef-101a-a5f1-02608c9eebac"), 10);
        static readonly IntPtr InvalidHandle = new IntPtr(-1);

        public static BatteryStatus Read(string match)
        {
            BatteryStatus result = new BatteryStatus();
            result.Checked = true;
            result.When = DateTime.Now;
            if (string.IsNullOrEmpty(match)) match = "MD102";
            // Fast path: only Bluetooth LE devices (where the MD102's battery lives).
            Scan("BTHLE", match, result);
            if (result.Percent < 0) Scan(null, match, result);
            return result;
        }

        static void Scan(string enumerator, string match, BatteryStatus result)
        {
            IntPtr set = Native.SetupDiGetClassDevs(IntPtr.Zero, enumerator, IntPtr.Zero, Native.DIGCF_PRESENT | Native.DIGCF_ALLCLASSES);
            if (set == InvalidHandle || set == IntPtr.Zero) return;
            try
            {
                Native.SP_DEVINFO_DATA data = new Native.SP_DEVINFO_DATA();
                data.cbSize = (uint)Marshal.SizeOf(typeof(Native.SP_DEVINFO_DATA));
                for (uint i = 0; Native.SetupDiEnumDeviceInfo(set, i, ref data); i++)
                {
                    string name = GetString(set, ref data, FriendlyNameKey);
                    if (string.IsNullOrEmpty(name)) name = GetString(set, ref data, NameKey);
                    if (string.IsNullOrEmpty(name) || name.IndexOf(match, StringComparison.OrdinalIgnoreCase) < 0) continue;

                    if (!result.DeviceFound)
                    {
                        result.DeviceFound = true;
                        result.DeviceName = name;
                    }

                    int percent = GetByte(set, ref data, BatteryKey);
                    if (percent >= 0 && percent <= 100)
                    {
                        result.Percent = percent;
                        result.DeviceName = name;
                        break;
                    }
                }
            }
            catch
            {
            }
            finally
            {
                Native.SetupDiDestroyDeviceInfoList(set);
            }
        }

        static byte[] GetRaw(IntPtr set, ref Native.SP_DEVINFO_DATA data, Native.DEVPROPKEY key)
        {
            uint type;
            uint required;
            byte[] buffer = new byte[512];
            if (!Native.SetupDiGetDeviceProperty(set, ref data, ref key, out type, buffer, (uint)buffer.Length, out required, 0))
            {
                if (required <= buffer.Length || required > 65536) return null;
                buffer = new byte[required];
                if (!Native.SetupDiGetDeviceProperty(set, ref data, ref key, out type, buffer, (uint)buffer.Length, out required, 0)) return null;
            }
            byte[] result = new byte[required];
            Array.Copy(buffer, result, (int)required);
            return result;
        }

        static string GetString(IntPtr set, ref Native.SP_DEVINFO_DATA data, Native.DEVPROPKEY key)
        {
            byte[] raw = GetRaw(set, ref data, key);
            if (raw == null || raw.Length < 2) return null;
            return Encoding.Unicode.GetString(raw).TrimEnd('\0');
        }

        static int GetByte(IntPtr set, ref Native.SP_DEVINFO_DATA data, Native.DEVPROPKEY key)
        {
            byte[] raw = GetRaw(set, ref data, key);
            if (raw == null || raw.Length < 1) return -1;
            return raw[0];
        }
    }
}
