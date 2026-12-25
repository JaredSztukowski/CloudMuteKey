using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal sealed class Receiver
{
    private const uint Hid = 2, DeviceInfo = 0x2000000b, RawInput = 0x10000003;
    private const ushort Page = 0x01c0, Usage = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct Device { public IntPtr Handle; public uint Type; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Registration
    {
        public ushort Page, Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential, Size = 32)]
    private struct Info
    {
        public uint Size, Type, Vendor, Product, Version;
        public ushort Page, Usage;
    }

    [DllImport("user32.dll")]
    private static extern uint GetRawInputDeviceList(
        [Out] Device[] devices, ref uint count, uint size);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfo(
        IntPtr handle, uint command, ref Info info, ref uint size);

    [DllImport("user32.dll")]
    private static extern bool RegisterRawInputDevices(
        Registration[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(
        IntPtr input, uint command, [Out] byte[] data, ref uint size, uint header);

    private readonly Dictionary<IntPtr, bool?> states = new Dictionary<IntPtr, bool?>();
    private IntPtr registered;
    internal event Action<bool> Changed;

    internal string Scan(IntPtr window)
    {
        uint count = 0, size = (uint)Marshal.SizeOf(typeof(Device));
        if (GetRawInputDeviceList(null, ref count, size) == uint.MaxValue)
            return "Retrying receiver scan...";
        var devices = new Device[count];
        uint read = GetRawInputDeviceList(devices, ref count, size);
        if (read == uint.MaxValue || read > devices.Length) return "Retrying receiver scan...";

        var found = new HashSet<IntPtr>();
        for (int i = 0; i < read; i++)
        {
            Device device = devices[i];
            if (device.Type != Hid) continue;
            uint length = 32;
            var info = new Info { Size = length };
            if (GetRawInputDeviceInfo(device.Handle, DeviceInfo, ref info, ref length) == uint.MaxValue)
                continue;
            if (info.Vendor == 0x03f0 && info.Product == 0x02cc &&
                info.Page == Page && info.Usage == Usage)
                found.Add(device.Handle);
        }
        foreach (var old in new List<IntPtr>(states.Keys))
            if (!found.Contains(old)) states.Remove(old);
        foreach (var handle in found)
            if (!states.ContainsKey(handle)) states.Add(handle, null);

        if (found.Count == 0) return "Waiting for the USB receiver...";
        if (registered != window)
        {
            // RIDEV_INPUTSINK keeps the headset working while minimized.
            var device = new Registration { Page = Page, Usage = Usage, Flags = 0x100, Target = window };
            if (!RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf(typeof(Registration))))
                return "Could not register the receiver. Retrying...";
            registered = window;
        }
        return "USB receiver connected";
    }

    internal static bool? Decode(byte[] data, int offset, int length)
    {
        if (data == null || length < 6 || offset < 0 || offset > data.Length - length ||
            data[offset] != 0x0d || data[offset + 1] != 2 || data[offset + 2] != 3 ||
            data[offset + 3] != 0 || data[offset + 4] != 3 || data[offset + 5] > 1)
            return null;
        return data[offset + 5] == 1;
    }

    internal void Receive(IntPtr input)
    {
        const int header = 24; // RAWINPUTHEADER on x64
        uint length = 0;
        if (GetRawInputData(input, RawInput, null, ref length, header) != 0) return;
        if (length < header + 8 || length > 65536) return;
        var data = new byte[length];
        if (GetRawInputData(input, RawInput, data, ref length, header) != data.Length) return;
        if (BitConverter.ToUInt32(data, 0) != Hid || BitConverter.ToUInt32(data, 4) != length) return;
        var handle = new IntPtr(BitConverter.ToInt64(data, 8));
        if (!states.ContainsKey(handle)) return;
        int size = BitConverter.ToInt32(data, header);
        int count = BitConverter.ToInt32(data, header + 4);
        if (size < 6 || count <= 0 || count > (data.Length - header - 8) / size) return;
        for (int i = 0; i < count; i++)
        {
            bool? state = Decode(data, header + 8 + i * size, size);
            if (!state.HasValue || states[handle] == state) continue;
            states[handle] = state;
            if (Changed != null) Changed(state.Value);
        }
    }
}
