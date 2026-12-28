using System;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

class Pair
{
    [StructLayout(LayoutKind.Sequential)]
    struct Query
    {
        public int size, auth, known, unknown, connected, inquiry;
        public byte timeout;
        public IntPtr radio;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct Device
    {
        public int size;
        public ulong addr;
        public uint type;
        public int connected, known, auth;
        public long seen1, seen2, used1, used2;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
        public string name;
    }

    [DllImport("bthprops.cpl", SetLastError = true)]
    static extern IntPtr BluetoothFindFirstDevice(ref Query q, ref Device d);
    [DllImport("bthprops.cpl", SetLastError = true)]
    static extern bool BluetoothFindNextDevice(IntPtr h, ref Device d);
    [DllImport("bthprops.cpl")]
    static extern bool BluetoothFindDeviceClose(IntPtr h);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct Radio
    {
        public int size;
        public ulong address;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
        public string name;
        public uint type;
        public ushort version, maker;
    }

    [DllImport("bthprops.cpl", SetLastError = true)]
    static extern IntPtr BluetoothFindFirstRadio(ref int size, out IntPtr radio);
    [DllImport("bthprops.cpl")]
    static extern bool BluetoothFindRadioClose(IntPtr h);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("bthprops.cpl")]
    static extern int BluetoothGetRadioInfo(IntPtr h, ref Radio r);
    [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int BluetoothAuthenticateDevice(IntPtr window, IntPtr radio, ref Device d, string key, uint len);
    [DllImport("bthprops.cpl")]
    static extern int BluetoothSetServiceState(IntPtr radio, ref Device d, ref Guid service, uint flags);
    [DllImport("bthprops.cpl")]
    static extern int BluetoothGetDeviceInfo(IntPtr radio, ref Device d);
    [DllImport("bthprops.cpl")]
    static extern bool BluetoothFindNextRadio(IntPtr f, out IntPtr radio);
    static void Walk(Func<IntPtr, Radio, bool> use)
    {
        int size = 4;
        IntPtr h;
        var f = BluetoothFindFirstRadio(ref size, out h);
        if (f == IntPtr.Zero)
            return;
        try
        {
            do
            {
                try
                {
                    var r = new Radio
                    {
                        size = Marshal.SizeOf(typeof(Radio))
                    };
                    if (BluetoothGetRadioInfo(h, ref r) == 0 && use(h, r))
                        return;
                }
                finally
                {
                    CloseHandle(h);
                }
            }
            while (BluetoothFindNextRadio(f, out h));
        }
        finally
        {
            BluetoothFindRadioClose(f);
        }
    }

    public static List<Radio> Radios()
    {
        var all = new List<Radio>();
        Walk((h, r) =>
        {
            all.Add(r);
            return false;
        });
        return all;
    }

    public static List<Device> Find(ulong adapter, bool scan, CancellationToken token)
    {
        var list = new List<Device>();
        bool found = false;
        Walk((h, r) =>
        {
            if (r.address != adapter)
                return false;
            found = true;
            var q = new Query
            {
                size = Marshal.SizeOf(typeof(Query)),
                auth = 1,
                known = 1,
                unknown = 1,
                connected = 1,
                inquiry = scan ? 1 : 0,
                timeout = 3,
                radio = h
            };
            var d = new Device
            {
                size = Marshal.SizeOf(typeof(Device))
            };
            IntPtr it = BluetoothFindFirstDevice(ref q, ref d);
            if (it == IntPtr.Zero)
            {
                int code = Marshal.GetLastWin32Error();
                if (code != 259)
                    throw new System.ComponentModel.Win32Exception(code);
                return true;
            }

            try
            {
                do
                {
                    token.ThrowIfCancellationRequested();
                    if (d.name == "Nintendo RVL-CNT-01-TR" || d.name == "Nintendo RVL-CNT-01")
                        list.Add(d);
                }
                while (BluetoothFindNextDevice(it, ref d));
            }
            finally
            {
                BluetoothFindDeviceClose(it);
            }

            return true;
        });
        if (!found)
            throw new System.ComponentModel.Win32Exception(1167);
        return list;
    }

    public static void Connect(ulong adapter, Device device, CancellationToken token)
    {
        if (device.name != "Nintendo RVL-CNT-01-TR")
            throw new NotSupportedException();
        bool found = false;
        Walk((h, r) =>
        {
            if (r.address != adapter)
                return false;
            found = true;
            token.ThrowIfCancellationRequested();
            if (device.auth == 0)
            {
                var key = new char[6];
                for (int i = 0; i < 6; i++)
                    key[i] = (char)(r.address >> (i * 8) & 255);
                int code;
                try
                {
                    code = BluetoothAuthenticateDevice(IntPtr.Zero, h, ref device, new string (key), 6);
                }
                finally
                {
                    Array.Clear(key, 0, 6);
                }

                if (code != 0)
                    throw new System.ComponentModel.Win32Exception(code);
            }

            token.ThrowIfCancellationRequested();
            if (Remote.PathName(device.addr.ToString("X12")) == null)
            {
                var hid = new Guid("00001124-0000-1000-8000-00805f9b34fb");
                int code = BluetoothSetServiceState(h, ref device, ref hid, 1);
                if (code != 0 && code != 87 && code != 1060)
                    throw new System.ComponentModel.Win32Exception(code);
            }

            return true;
        });
        if (!found)
            throw new System.ComponentModel.Win32Exception(1167);
    }
}
