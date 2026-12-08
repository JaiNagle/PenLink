using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PenLink;

/// <summary>
/// Turns <see cref="PenSample"/>s into a real Windows pen using the Synthetic Pointer
/// Injection API (Windows 10 1809+). Every app that uses Windows Ink sees it as a pen with
/// pressure, tilt, hover, barrel button and eraser. Thread-safe.
/// </summary>
public sealed class PenInjector : IDisposable
{
    private readonly object _lock = new();
    private IntPtr _device;
    private bool _inRange, _inContact, _barrel;
    private Point _last;

    /// <summary>Pressure curve exponent: &lt;1 softer, &gt;1 firmer.</summary>
    public double PressureGamma { get; set; } = 1.0;

    /// <summary>Monitor rectangle, in physical pixels, that the pad maps to.</summary>
    public Rectangle Target { get; set; }

    public int LastError { get; private set; }

    public PenInjector()
    {
        _device = Native.CreateSyntheticPointerDevice(Native.PT_PEN, 1, Native.POINTER_FEEDBACK_INDIRECT);
        if (_device == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateSyntheticPointerDevice failed (needs Windows 10 1809 or later)");
    }

    public bool InContact { get { lock (_lock) return _inContact; } }
    public bool InRange { get { lock (_lock) return _inRange; } }

    public void Inject(in PenSample s)
    {
        lock (_lock)
        {
            var pt = Map(s.X, s.Y);
            uint pressure = MapPressure(s.Pressure);

            if (s.InContact)
            {
                if (!_inRange) Send(pt, Native.POINTER_FLAG_INRANGE | Native.POINTER_FLAG_UPDATE, 0, s, Native.POINTER_CHANGE_NONE);
                if (!_inContact)
                    Send(pt, Native.POINTER_FLAG_INRANGE | Native.POINTER_FLAG_INCONTACT | Native.POINTER_FLAG_DOWN | Native.POINTER_FLAG_FIRSTBUTTON,
                        pressure, s, Native.POINTER_CHANGE_FIRSTBUTTON_DOWN);
                else
                    Send(pt, Native.POINTER_FLAG_INRANGE | Native.POINTER_FLAG_INCONTACT | Native.POINTER_FLAG_UPDATE | Native.POINTER_FLAG_FIRSTBUTTON,
                        pressure, s, Native.POINTER_CHANGE_NONE);
                _inContact = _inRange = true;
            }
            else if (s.InRange)
            {
                if (_inContact)
                    Send(pt, Native.POINTER_FLAG_INRANGE | Native.POINTER_FLAG_UP, 0, s, Native.POINTER_CHANGE_FIRSTBUTTON_UP);
                else
                    Send(pt, Native.POINTER_FLAG_INRANGE | Native.POINTER_FLAG_UPDATE, 0, s, Native.POINTER_CHANGE_NONE);
                _inContact = false;
                _inRange = true;
            }
            else
            {
                LiftLocked(pt);
            }
            _barrel = s.Barrel;
            _last = pt;
        }
    }

    /// <summary>Takes the pen off the surface and out of range (used when the connection drops).</summary>
    public void Lift()
    {
        lock (_lock) LiftLocked(_last);
    }

    private void LiftLocked(Point pt)
    {
        var none = default(PenSample);
        if (_inContact) Send(pt, Native.POINTER_FLAG_UP, 0, none, Native.POINTER_CHANGE_FIRSTBUTTON_UP);
        else if (_inRange) Send(pt, Native.POINTER_FLAG_UPDATE, 0, none, Native.POINTER_CHANGE_NONE);
        _inContact = _inRange = false;
    }

    private Point Map(float x, float y)
    {
        var r = Target.IsEmpty ? Screen.PrimaryScreen!.Bounds : Target;
        x = Math.Clamp(x, 0f, 1f);
        y = Math.Clamp(y, 0f, 1f);
        return new Point(r.Left + (int)MathF.Round(x * (r.Width - 1)), r.Top + (int)MathF.Round(y * (r.Height - 1)));
    }

    private uint MapPressure(float p)
    {
        double v = Math.Pow(Math.Clamp(p, 0f, 1f), PressureGamma);
        return (uint)Math.Clamp(Math.Round(v * 1024), 1, 1024); // 0 is "no pressure" to Windows while in contact
    }

    private void Send(Point pt, uint flags, uint pressure, in PenSample s, int buttonChange)
    {
        uint penFlags = 0;
        if (s.Barrel) penFlags |= Native.PEN_FLAG_BARREL;
        if (s.Eraser) penFlags |= Native.PEN_FLAG_INVERTED | ((flags & Native.POINTER_FLAG_INCONTACT) != 0 ? Native.PEN_FLAG_ERASER : 0);

        var info = new Native.POINTER_TYPE_INFO
        {
            type = Native.PT_PEN,
            penInfo = new Native.POINTER_PEN_INFO
            {
                pointerInfo = new Native.POINTER_INFO
                {
                    pointerType = Native.PT_PEN,
                    pointerId = 0,
                    pointerFlags = flags,
                    ptPixelLocation = new Native.POINT { x = pt.X, y = pt.Y },
                    ButtonChangeType = buttonChange,
                },
                penFlags = penFlags,
                penMask = Native.PEN_MASK_PRESSURE | Native.PEN_MASK_ROTATION | Native.PEN_MASK_TILT_X | Native.PEN_MASK_TILT_Y,
                pressure = pressure,
                rotation = (uint)(s.Rotation % 360),
                tiltX = Math.Clamp((int)s.TiltX, -90, 90),
                tiltY = Math.Clamp((int)s.TiltY, -90, 90),
            },
        };

        if (!Native.InjectSyntheticPointerInput(_device, [info], 1))
        {
            LastError = Marshal.GetLastWin32Error();
            Debug.WriteLine($"InjectSyntheticPointerInput failed: {LastError}");
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_device == IntPtr.Zero) return;
            LiftLocked(_last);
            Native.DestroySyntheticPointerDevice(_device);
            _device = IntPtr.Zero;
        }
    }

    private static class Native
    {
        public const int PT_PEN = 3;
        public const int POINTER_FEEDBACK_INDIRECT = 2;

        public const uint POINTER_FLAG_INRANGE = 0x00000002;
        public const uint POINTER_FLAG_INCONTACT = 0x00000004;
        public const uint POINTER_FLAG_FIRSTBUTTON = 0x00000010;
        public const uint POINTER_FLAG_DOWN = 0x00010000;
        public const uint POINTER_FLAG_UPDATE = 0x00020000;
        public const uint POINTER_FLAG_UP = 0x00040000;

        public const int POINTER_CHANGE_NONE = 0;
        public const int POINTER_CHANGE_FIRSTBUTTON_DOWN = 1;
        public const int POINTER_CHANGE_FIRSTBUTTON_UP = 2;

        public const uint PEN_FLAG_BARREL = 0x1;
        public const uint PEN_FLAG_INVERTED = 0x2;
        public const uint PEN_FLAG_ERASER = 0x4;

        public const uint PEN_MASK_PRESSURE = 0x1;
        public const uint PEN_MASK_ROTATION = 0x2;
        public const uint PEN_MASK_TILT_X = 0x4;
        public const uint PEN_MASK_TILT_Y = 0x8;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINTER_INFO
        {
            public int pointerType;
            public uint pointerId;
            public uint frameId;
            public uint pointerFlags;
            public IntPtr sourceDevice;
            public IntPtr hwndTarget;
            public POINT ptPixelLocation;
            public POINT ptHimetricLocation;
            public POINT ptPixelLocationRaw;
            public POINT ptHimetricLocationRaw;
            public uint dwTime;
            public uint historyCount;
            public int InputData;
            public uint dwKeyStates;
            public ulong PerformanceCount;
            public int ButtonChangeType;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINTER_PEN_INFO
        {
            public POINTER_INFO pointerInfo;
            public uint penFlags;
            public uint penMask;
            public uint pressure;
            public uint rotation;
            public int tiltX;
            public int tiltY;
        }

        // The native union also holds POINTER_TOUCH_INFO (144 bytes), so the struct is 152 bytes on 64-bit.
        [StructLayout(LayoutKind.Explicit, Size = 152)]
        public struct POINTER_TYPE_INFO
        {
            [FieldOffset(0)] public int type;
            [FieldOffset(8)] public POINTER_PEN_INFO penInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CreateSyntheticPointerDevice(int pointerType, uint maxCount, int mode);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool InjectSyntheticPointerInput(IntPtr device, [In] POINTER_TYPE_INFO[] pointerInfo, uint count);

        [DllImport("user32.dll")]
        public static extern void DestroySyntheticPointerDevice(IntPtr device);
    }

    internal static int TypeInfoSize => Marshal.SizeOf<Native.POINTER_TYPE_INFO>();
    internal static int PenInfoSize => Marshal.SizeOf<Native.POINTER_PEN_INFO>();
}
