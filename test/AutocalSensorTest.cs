// AutocalSensorTest: prueft eine dcxmtr.dll so, wie JVC Autocal 14 v2.0 sie aufruft.
// Die DllImport-Deklarationen entsprechen woertlich Sensor_Library.dll, Klasse SpyderIF
// (CallingConvention.Winapi = stdcall, byte-Rueckgaben, ref int, ulong).
//
// Aufruf: AutocalSensorTest.exe <pfad\dcxmtr.dll> [schleifen=1000]
//   Teil 1 (Stack-Probe): misst per stackprobe.dll, ob jede Funktion den Stack wie stdcall raeumt.
//   Teil 2 (P/Invoke):    Ablauf wie Autocal, GetXYZ in einer Schleife.
// Exitcode 0 = bestanden.
using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential, Pack = 8, CharSet = CharSet.Ansi)]
public struct DC_VendorData_S
{
    public ushort DLLVersion;
    public ushort HardwareVersion;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 9)]
    public string SerialNumber;
}

static class SpyderIF
{
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern byte DCX_Startup(IntPtr pVendorData, ushort USB_PID);
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern byte DCX_Authorize(IntPtr keycode);
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern byte DCX_UseCalibration(ulong type);
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern byte DCX_GetXYZ(ref int X, ref int Y, ref int Z);
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern void DCX_Shutdown();
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern uint DCX_GetDetailedError(ref byte systemError);
    [DllImport("dcxmtr.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern byte DCX_ReadAmbientLightLevel(ref ushort lux);
}

static class Native
{
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern IntPtr LoadLibrary(string path);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
    public static extern IntPtr GetProcAddress(IntPtr module, string name);
    [DllImport("stackprobe.dll", CallingConvention = CallingConvention.Winapi)]
    public static extern int Probe3(IntPtr fn, uint a1, uint a2, uint a3, out uint ret);
}

static class Program
{
    const ushort DCX_PID_SPYDERX = 2560;
    static int failures = 0;

    static void Check(bool ok, string what)
    {
        Console.WriteLine("  [{0}] {1}", ok ? "OK  " : "FAIL", what);
        if (!ok) failures++;
    }

    static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Aufruf: AutocalSensorTest.exe <pfad\\dcxmtr.dll> [schleifen]");
            return 2;
        }
        int loops = args.Length > 1 ? int.Parse(args[1]) : 1000;
        string dll = System.IO.Path.GetFullPath(args[0]);
        Console.WriteLine("DLL: " + dll);
        IntPtr mod = Native.LoadLibrary(dll);
        if (mod == IntPtr.Zero)
        {
            Console.WriteLine("LoadLibrary fehlgeschlagen: " + Marshal.GetLastWin32Error());
            return 2;
        }

        try
        {
            ProbePart(mod);
            PInvokePart(loops);
        }
        catch (Exception ex)
        {
            Console.WriteLine("  [FAIL] Ausnahme: " + ex.GetType().Name + ": " + ex.Message);
            failures++;
        }
        Console.WriteLine(failures == 0 ? "ERGEBNIS: BESTANDEN" : "ERGEBNIS: " + failures + " FEHLER");
        return failures == 0 ? 0 : 1;
    }

    static uint Probe(IntPtr mod, string name, int nargs, uint a1, uint a2, uint a3)
    {
        IntPtr fn = Native.GetProcAddress(mod, name);
        if (fn == IntPtr.Zero) { Check(false, name + " nicht exportiert"); return 0; }
        uint ret;
        int left = Native.Probe3(fn, a1, a2, a3, out ret);
        int expected = 12 - 4 * nargs;
        Check(left == expected, string.Format("{0}: raeumt {1} Byte (erwartet {2}, stdcall)", name, 12 - left, 4 * nargs));
        return ret;
    }

    static void ProbePart(IntPtr mod)
    {
        Console.WriteLine("Teil 1: Stack-Probe (Aufrufkonvention)");
        IntPtr vendor = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(DC_VendorData_S)));
        IntPtr key = Marshal.StringToHGlobalAnsi("0123456789ABCDEF");
        IntPtr xyz = Marshal.AllocHGlobal(12);
        IntPtr misc = Marshal.AllocHGlobal(8);
        try
        {
            uint r = Probe(mod, "DCX_Startup", 2, (uint)vendor.ToInt32(), DCX_PID_SPYDERX, 0);
            Check((r & 0xFF) == 1, "DCX_Startup liefert 1");
            Probe(mod, "DCX_Authorize", 1, (uint)key.ToInt32(), 0, 0);
            Probe(mod, "DCX_UseCalibration", 2, 0, 0, 0);   // ulong = 2 DWORDs
            r = Probe(mod, "DCX_GetXYZ", 3, (uint)xyz.ToInt32(), (uint)xyz.ToInt32() + 4, (uint)xyz.ToInt32() + 8);
            Check((r & 0xFF) == 1 && Marshal.ReadInt32(xyz, 4) > 0, "DCX_GetXYZ liefert Messwert, Y=" + Marshal.ReadInt32(xyz, 4));
            Probe(mod, "DCX_ReadAmbientLightLevel", 1, (uint)misc.ToInt32(), 0, 0);
            Probe(mod, "DCX_GetDetailedError", 1, (uint)misc.ToInt32(), 0, 0);
            Probe(mod, "DCX_Shutdown", 0, 0, 0, 0);
        }
        finally
        {
            Marshal.FreeHGlobal(vendor); Marshal.FreeHGlobal(key);
            Marshal.FreeHGlobal(xyz); Marshal.FreeHGlobal(misc);
        }
    }

    static void PInvokePart(int loops)
    {
        Console.WriteLine("Teil 2: P/Invoke wie Autocal (" + loops + " Messungen)");
        long canary = 0x1122334455667788L;

        IntPtr pVendor = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(DC_VendorData_S)));
        IntPtr pKey = Marshal.StringToHGlobalAnsi("0123456789ABCDEF");
        try
        {
            Check(SpyderIF.DCX_Startup(pVendor, DCX_PID_SPYDERX) == 1, "DCX_Startup");
            var v = (DC_VendorData_S)Marshal.PtrToStructure(pVendor, typeof(DC_VendorData_S));
            Console.WriteLine("    Vendor: DLL 0x{0:X4}, HW 0x{1:X4}, SN \"{2}\"", v.DLLVersion, v.HardwareVersion, v.SerialNumber);
            Check(SpyderIF.DCX_Startup(pVendor, DCX_PID_SPYDERX) == 1, "DCX_Startup erneut (Wiederverwendung)");
            byte se0 = 0xFF;
            uint w = SpyderIF.DCX_GetDetailedError(ref se0);
            Check(w == 0x20001, "Warnung nach zweitem Startup = 0x" + w.ToString("X") + " (erwartet 0x20001 ALREADY_INITIALIZED)");
            Check(SpyderIF.DCX_Authorize(pKey) == 1, "DCX_Authorize");
            Check(SpyderIF.DCX_UseCalibration(0) == 1, "DCX_UseCalibration(0)");

            int ok = 0, lastY = -1, x = 0, y = 0, z = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < loops; i++)
            {
                if (SpyderIF.DCX_GetXYZ(ref x, ref y, ref z) == 1 && y > 0 && y != lastY) ok++;
                lastY = y;
            }
            sw.Stop();
            Check(ok == loops, string.Format("{0}/{1} GetXYZ gueltig, zuletzt {2} {3} {4} ({5:F1} ms/Messung)",
                ok, loops, x, y, z, sw.Elapsed.TotalMilliseconds / Math.Max(loops, 1)));

            ushort lux = 0;
            Check(SpyderIF.DCX_ReadAmbientLightLevel(ref lux) == 1, "DCX_ReadAmbientLightLevel, lux=" + lux);
            byte sysErr = 0xFF;
            uint err = SpyderIF.DCX_GetDetailedError(ref sysErr);
            Check(err == 0 && sysErr == 0, "DCX_GetDetailedError = " + err + ", systemError = " + sysErr);
            SpyderIF.DCX_Shutdown();
            Check(true, "DCX_Shutdown");
            Check(SpyderIF.DCX_GetXYZ(ref x, ref y, ref z) == 0, "GetXYZ nach Shutdown liefert 0");
            err = SpyderIF.DCX_GetDetailedError(ref sysErr);
            Check(err == 0x10001, "GetDetailedError nach Fehlmessung = 0x" + err.ToString("X") + " (erwartet 0x10001 NOT_INITIALIZED)");
        }
        finally
        {
            Marshal.FreeHGlobal(pVendor); Marshal.FreeHGlobal(pKey);
        }
        Check(canary == 0x1122334455667788L, "Stack-Kanarienwert unveraendert");
    }
}
