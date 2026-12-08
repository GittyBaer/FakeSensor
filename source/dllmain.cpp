// dllmain.cpp : Definiert den Einstiegspunkt für die DLL-Anwendung.
#include "pch.h"
#include "dccmtr.h"

BOOL APIENTRY DllMain( HMODULE hModule,
                       DWORD  ul_reason_for_call,
                       LPVOID lpReserved
                     )
{
    (void)hModule; (void)lpReserved;
    switch (ul_reason_for_call)
    {
    case DLL_PROCESS_ATTACH:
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

