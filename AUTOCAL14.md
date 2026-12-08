# Branch autocal14: FakeSensor für JVC Autocal 14 v2.0

Autocal 14 v2.0 (.NET 4.6.2, 32 Bit) ruft die SpyderX-Schnittstelle `dcxmtr.dll` mit **stdcall** auf. FakeSensor v0.1.4 ist cdecl gebaut, dadurch verschiebt jeder Aufruf den Stack. Dieser Branch baut eine eigene `dcxmtr.dll` mit korrekter Schnittstelle.

## Änderungen gegenüber v0.1.4

- `source/dcxmtr.cpp`: neue Hülle, alle sieben `DCX_*` als `__stdcall` mit den Signaturen aus `Sensor_Library.dll` (`DCX_UseCalibration(uint64_t)`, `DCX_Authorize(const char*)`, `DC_VendorData_S` mit Pack 8). Exporte undekoriert (`-Wl,--kill-at`), mit `FS_NO_DC_EXPORT` werden die `DC_*` nicht exportiert.
- Herstellerdaten werden befüllt (`DLLVersion 0x0100`, `HardwareVersion 0x0100`, Seriennummer `FAKE0001`).
- Startup nur einmal: Läuft spotread schon, wird der Prozess wiederverwendet. Ein beendeter Prozess wird neu gestartet.
- Shutdown: `q` senden, bis 3 s auf das Prozessende warten, erst dann hart beenden. Beim Entladen der DLL wird ein verbliebener spotread beendet.
- Fehlercodes: `GetDetailedError` liefert den letzten Fehler (`0x10001` nicht gestartet, `0x10002` Start fehlgeschlagen, `0x10003` Messung fehlgeschlagen; eigene Werte).
- `autocal.ini` wird zuerst neben der DLL gesucht, dann neben der EXE.
- Log immer nach `%LOCALAPPDATA%\FakeSensor\debug.log` (eine Zeile pro Aufruf; `debug=1` ergänzt die spotread-Ausgaben). Der KeyCode wird nicht protokolliert.
- `environment=` ergänzt die Umgebung des Aufrufers (mehrere Einträge mit `;`), statt sie zu ersetzen.
- XYZ wird × 1000 **gerundet** statt abgeschnitten. `ReadAmbientLightLevel` liefert Y in cd/m² (gerundet, begrenzt auf 65535) statt Y × 1000 (lief in `ushort` über).
- `CreateProcess`-Fehler werden immer protokolliert.

Der Upstream-Build (CMake/MSVC, `FakeSensor.dll` mit cdecl-`DC_*`) ist angepasst, aber ungetestet.

## Bauen (llvm-mingw, ohne Admin)

```powershell
.\build-mingw.ps1            # erwartet C:\Tools\llvm-mingw
```

Ausgabe in `build-mingw\`: `dcxmtr.dll`, `fake-spotread.exe` (spotread-Platzhalter), `stackprobe.dll`, `AutocalSensorTest.exe`. Das Skript prüft, dass genau die sieben `DCX_*` exportiert werden und nur System-DLLs importiert sind.

## Testen ohne Sensor

`autocal.ini` neben die zu testende `dcxmtr.dll` legen, `command=` auf `build-mingw\fake-spotread.exe` (mit `-black` für Y = 0). Dann:

```powershell
.\build-mingw\AutocalSensorTest.exe <ordner>\dcxmtr.dll 2000
```

Teil 1 misst mit `stackprobe.dll`, wie viele Bytes jede Funktion vom Stack räumt (stdcall: 4 × Parameter-DWORDs). Teil 2 läuft wie Autocal über P/Invoke. Exitcode 0 = bestanden.
