using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Artale.Desktop
{
    internal sealed class RawKeyboard : IDisposable
    {
        public const int InputMessage = 0x00FF;
        public const int DeviceChangeMessage = 0x00FE;
        private const int DeviceRemoved = 2;
        private const uint InputData = 0x10000003;
        private const uint InputSink = 0x0100;
        private const uint DeviceNotify = 0x2000;
        private const uint Remove = 0x0001;
        private const ushort Break = 0x0001;
        private const ushort Extended = 0x0002;
        private const ushort ExtendedE1 = 0x0004;
        private const ushort KeyboardOverrun = 0x00FF;

        private readonly Dictionary<(IntPtr Device, int Scan), Keys> pressed = new Dictionary<(IntPtr, int), Keys>();

        public bool Enabled { get; private set; }

        [StructLayout(LayoutKind.Sequential)]
        private struct InputDevice
        {
            public ushort UsagePage, Usage;
            public uint Flags;
            public IntPtr Window;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct InputHeader
        {
            public uint Type, Size;
            public IntPtr Device, Parameter;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            public InputHeader Header;
            public ushort ScanCode, Flags, Reserved, VirtualKey;
            public uint Message, ExtraInformation;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterRawInputDevices(ref InputDevice device, uint count, uint size);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr input, uint command, out KeyboardInput data,
            ref uint size, uint headerSize);

        public void Listen(IntPtr window)
        {
            var device = new InputDevice { UsagePage = 1, Usage = 6, Flags = InputSink | DeviceNotify, Window = window };
            Enabled = RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf<InputDevice>());
        }

        public Keys ReadPress(IntPtr input)
        {
            uint size = (uint)Marshal.SizeOf<KeyboardInput>();
            uint received = GetRawInputData(input, InputData, out KeyboardInput data, ref size,
                (uint)Marshal.SizeOf<InputHeader>());
            if (received == uint.MaxValue || data.Header.Type != 1 || data.VirtualKey >= 255 ||
                data.ScanCode == KeyboardOverrun) return Keys.None;

            bool extended = (data.Flags & Extended) != 0;
            Keys key = Hotkeys.NormalizeDelete((Keys)data.VirtualKey, data.ScanCode, extended);
            switch (key)
            {
                case Keys.ShiftKey:
                    // Extended Shift events may accompany navigation keys on the numeric keypad.
                    if (extended) return Keys.None;
                    key = data.ScanCode == 0x36 ? Keys.RShiftKey : Keys.LShiftKey;
                    break;
                case Keys.ControlKey: key = extended ? Keys.RControlKey : Keys.LControlKey; break;
                case Keys.Menu: key = extended ? Keys.RMenu : Keys.LMenu; break;
            }
            // The dedicated Delete key and keypad Del can share a virtual key, even though they are separate keys.
            int scan = data.ScanCode != 0
                ? data.ScanCode | ((data.Flags & (Extended | ExtendedE1)) << 16)
                : 0x100000 | (int)key;
            var physicalKey = (data.Header.Device, scan);
            if ((data.Flags & Break) != 0)
            {
                pressed.Remove(physicalKey);
                return Keys.None;
            }
            if (pressed.ContainsKey(physicalKey)) return Keys.None;
            pressed.Add(physicalKey, key);
            if ((key != Keys.F12 && !Hotkeys.IsSupported(key)) || IsDown(Keys.LWin, Keys.RWin)) return Keys.None;

            if (IsDown(Keys.LShiftKey, Keys.RShiftKey)) key |= Keys.Shift;
            if (IsDown(Keys.LControlKey, Keys.RControlKey)) key |= Keys.Control;
            if (IsDown(Keys.LMenu, Keys.RMenu)) key |= Keys.Alt;
            return key;
        }

        public void DeviceChanged(IntPtr change, IntPtr device)
        {
            if (change.ToInt64() != DeviceRemoved) return;
            foreach (var key in pressed.Keys.Where(key => key.Device == device).ToArray()) pressed.Remove(key);
        }

        private bool IsDown(Keys left, Keys right) => pressed.Values.Any(key => key == left || key == right);

        public void Dispose()
        {
            if (!Enabled) return;
            var device = new InputDevice { UsagePage = 1, Usage = 6, Flags = Remove };
            RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf<InputDevice>());
            Enabled = false;
            pressed.Clear();
        }
    }
}
