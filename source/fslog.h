#pragma once
// Gemeinsames Log und Pfadhilfen (autocal14-Patch)

#include <string>

// Verzeichnis dieser DLL bzw. der EXE, jeweils mit abschliessendem Backslash
std::string fs_moduleDir();
std::string fs_exeDir();

// Pfad der autocal.ini: zuerst neben der DLL, dann neben der EXE
std::string fs_iniPath();

// Logzeile beim Laden der DLL (DLL_PROCESS_ATTACH): DLL-Pfad, EXE, PID, LOCALAPPDATA
void fs_logAttach();

// Schreibt eine Zeile nach %LOCALAPPDATA%\FakeSensor\debug.log (immer, unabhaengig von debug=)
void fs_log(const char* format, ...)
#if defined(__GNUC__) || defined(__clang__)
    __attribute__((format(printf, 1, 2)))
#endif
    ;
