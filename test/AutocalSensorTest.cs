// AutocalSensorTest: prueft eine dcxmtr.dll (SpyderX, DCX_*) oder dc24mtr.dll (Spyder PRO, DC24_*)
// so, wie JVC Autocal 14 v2.0 sie aufruft (Sensor_Library.dll, Klassen SpyderIF / SpyderPROIF:
// CallingConvention.Winapi = stdcall, byte-Rueckgaben, ref int, ulong).
//
// Aufruf: AutocalSensorTest.exe <pfad\dcxmtr.dll|dc24mtr.dll> [schleifen=1000]
//   Die Schnittstelle wird an den Exporten erkannt (DC24_Startup vorhanden = Spyder PRO, PID 2571).
//   Teil 1 (Stack-Probe): misst per stackprobe.dll, ob jede Funktion den Stack wie stdcall raeumt.
//   Teil 2 (P/Invoke):    Ablauf wie Autocal, GetXYZ in einer Schleife. Die Funktionen kommen per
//                         GetProcAddress aus genau der angegebenen DLL (stdcall-Delegates), damit
//                         nicht versehentlich eine gleichnamige DLL neben dem Testprogramm geladen wird.
// Exitcode 0 = bestanden.
using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential, Pack = 8, CharSet = CharSet.Ansi)]
public struct DC_VendorData_S       // SpyderIF (dcxmtr.dll)
{
    public ushort DLLVersion;
    public ushort HardwareVersion;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 9)]
    public string SerialNumber;
}

[StructLayout(LayoutKind.Sequential, Pack = 8, CharSet = CharSet.Ansi)]
public struct DC24_VendorData_S     // SpyderPROIF (dc24mtr.dll)
{
    public ushort DLLVersion;
    public ushort HardwareVersion;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 8)]
    public string SerialNumber;
}

static class Api
{
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate byte StartupFn(IntPtr pVendorData, ushort USB_PID);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate byte AuthorizeFn(IntPtr keycode);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate byte UseCalibrationFn(ulong type);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate byte GetXYZFn(ref int X, ref int Y, ref int Z);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate void ShutdownFn();
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate uint GetDetailedErrorFn(ref byte systemError);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] public delegate byte ReadAmbientLightLevelFn(ref ushort lux);

    public static StartupFn Startup;
    public static AuthorizeFn Authorize;
    public static UseCalibrationFn UseCalibration;
    public static GetXYZFn GetXYZ;
    public static ShutdownFn Shutdown;
    public static GetDetailedErrorFn GetDetailedError;
    public static ReadAmbientLightLevelFn ReadAmbientLightLevel;

    static T Get<T>(IntPtr mod, string name) where T : class
    {
        IntPtr fn = Native.GetProcAddress(mod, name);
        if (fn == IntPtr.Zero) throw new Exception(name + " nicht exportiert");
        return (T)(object)Marshal.GetDelegateForFunctionPointer(fn, typeof(T));
    }

    public static void Bind(IntPtr mod, string p)
    {
        Startup = Get<StartupFn>(mod, p + "_Startup");
        Authorize = Get<AuthorizeFn>(mod, p + "_Authorize");
        UseCalibration = Get<UseCalibrationFn>(mod, p + "_UseCalibration");
        GetXYZ = Get<GetXYZFn>(mod, p + "_GetXYZ");
        Shutdown = Get<ShutdownFn>(mod, p + "_Shutdown");
        GetDetailedError = Get<GetDetailedErrorFn>(mod, p + "_GetDetailedError");
        ReadAmbientLightLevel = Get<ReadAmbientLightLevelFn>(mod, p + "_ReadAmbientLightLevel");
    }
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
    static string P = "DCX";          // Exportpraefix
    static ushort Pid = 2560;         // DCX_PID_SPYDERX bzw. DCX_PID_SPYDERPRO = 2571
    static Type VendorType = typeof(DC_VendorData_S);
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
            Console.WriteLine("Aufruf: AutocalSensorTest.exe <pfad\\dcxmtr.dll|dc24mtr.dll> [schleifen]");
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
        if (Native.GetProcAddress(mod, "DC24_Startup") != IntPtr.Zero)
        {
            P = "DC24"; Pid = 2571; VendorType = typeof(DC24_VendorData_S);
        }
        Console.WriteLine("Schnittstelle: " + P + "_*, PID " + Pid + ", Herstellerdaten " + Marshal.SizeOf(VendorType) + " Byte");
        Api.Bind(mod, P);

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
        IntPtr vendor = Marshal.AllocHGlobal(Marshal.SizeOf(VendorType));
        IntPtr key = Marshal.StringToHGlobalAnsi("0123456789ABCDEF");
        IntPtr xyz = Marshal.AllocHGlobal(12);
        IntPtr misc = Marshal.AllocHGlobal(8);
        try
        {
            uint r = Probe(mod, P + "_Startup", 2, (uint)vendor.ToInt32(), Pid, 0);
            Check((r & 0xFF) == 1, P + "_Startup liefert 1");
            Probe(mod, P + "_Authorize", 1, (uint)key.ToInt32(), 0, 0);
            Probe(mod, P + "_UseCalibration", 2, 0, 0, 0);   // ulong = 2 DWORDs
            r = Probe(mod, P + "_GetXYZ", 3, (uint)xyz.ToInt32(), (uint)xyz.ToInt32() + 4, (uint)xyz.ToInt32() + 8);
            Check((r & 0xFF) == 1 && Marshal.ReadInt32(xyz, 4) > 0, P + "_GetXYZ liefert Messwert, Y=" + Marshal.ReadInt32(xyz, 4));
            Probe(mod, P + "_ReadAmbientLightLevel", 1, (uint)misc.ToInt32(), 0, 0);
            Probe(mod, P + "_GetDetailedError", 1, (uint)misc.ToInt32(), 0, 0);
            Probe(mod, P + "_Shutdown", 0, 0, 0, 0);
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

        IntPtr pVendor = Marshal.AllocHGlobal(Marshal.SizeOf(VendorType));
        IntPtr pKey = Marshal.StringToHGlobalAnsi("0123456789ABCDEF");
        try
        {
            Check(Api.Startup(pVendor, Pid) == 1, P + "_Startup");
            if (P == "DC24")
            {
                var v = (DC24_VendorData_S)Marshal.PtrToStructure(pVendor, typeof(DC24_VendorData_S));
                Console.WriteLine("    Vendor: DLL 0x{0:X4}, HW 0x{1:X4}, SN \"{2}\"", v.DLLVersion, v.HardwareVersion, v.SerialNumber);
            }
            else
            {
                var v = (DC_VendorData_S)Marshal.PtrToStructure(pVendor, typeof(DC_VendorData_S));
                Console.WriteLine("    Vendor: DLL 0x{0:X4}, HW 0x{1:X4}, SN \"{2}\"", v.DLLVersion, v.HardwareVersion, v.SerialNumber);
            }
            Check(Api.Startup(pVendor, Pid) == 1, P + "_Startup erneut (Wiederverwendung)");
            byte se0 = 0xFF;
            uint w = Api.GetDetailedError(ref se0);
            Check(w == 0x20001, "Warnung nach zweitem Startup = 0x" + w.ToString("X") + " (erwartet 0x20001 ALREADY_INITIALIZED)");
            Check(Api.Authorize(pKey) == 1, P + "_Authorize");
            Check(Api.UseCalibration(0) == 1, P + "_UseCalibration(0)");

            int ok = 0, lastY = -1, x = 0, y = 0, z = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < loops; i++)
            {
                if (Api.GetXYZ(ref x, ref y, ref z) == 1 && y > 0 && y != lastY) ok++;
                lastY = y;
            }
            sw.Stop();
            Check(ok == loops, string.Format("{0}/{1} GetXYZ gueltig, zuletzt {2} {3} {4} ({5:F1} ms/Messung)",
                ok, loops, x, y, z, sw.Elapsed.TotalMilliseconds / Math.Max(loops, 1)));

            ushort lux = 0;
            Check(Api.ReadAmbientLightLevel(ref lux) == 1, P + "_ReadAmbientLightLevel, lux=" + lux);
            byte sysErr = 0xFF;
            uint err = Api.GetDetailedError(ref sysErr);
            Check(err == 0 && sysErr == 0, P + "_GetDetailedError = " + err + ", systemError = " + sysErr);
            Api.Shutdown();
            Check(true, P + "_Shutdown");
            Check(Api.GetXYZ(ref x, ref y, ref z) == 0, "GetXYZ nach Shutdown liefert 0");
            err = Api.GetDetailedError(ref sysErr);
            Check(err == 0x10001, "GetDetailedError nach Fehlmessung = 0x" + err.ToString("X") + " (erwartet 0x10001 NOT_INITIALIZED)");
        }
        finally
        {
            Marshal.FreeHGlobal(pVendor); Marshal.FreeHGlobal(pKey);
        }
        Check(canary == 0x1122334455667788L, "Stack-Kanarienwert unveraendert");
    }
}
