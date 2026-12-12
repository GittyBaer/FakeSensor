// dllmain.cpp : Definiert den Einstiegspunkt für die DLL-Anwendung.
#include "pch.h"
#include "dccmtr.h"
#include "fslog.h"

BOOL APIENTRY DllMain( HMODULE hModule,
                       DWORD  ul_reason_for_call,
                       LPVOID lpReserved
                     )
{
    (void)hModule; (void)lpReserved;
    switch (ul_reason_for_call)
    {
    case DLL_PROCESS_ATTACH:
        // Belegt, dass und von wem die DLL geladen wurde (Weg 1, Autocal v2.0).
        // Nur Kernel32 und CRT-Dateifunktionen, kein Thread- oder Prozessstart.
        fs_logAttach();
        break;
    case DLL_THREAD_ATTACH:
    case DLL_THREAD_DETACH:
        break;
    case DLL_PROCESS_DETACH:
        // Beendet sich der Aufrufer ohne Shutdown, spotread nicht verwaisen lassen,
        // sonst bleibt der Sensor belegt. Nur TerminateProcess, kein Join (Loader-Lock).
        fs::killChild();
        break;
    }
    return TRUE;
}

