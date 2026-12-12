# Branch autocal14: FakeSensor für JVC Autocal 14 v2.0

Autocal 14 v2.0 (.NET 4.6.2, 32 Bit) ruft die SpyderX-Schnittstelle `dcxmtr.dll` mit **stdcall** auf. FakeSensor v0.1.4 ist cdecl gebaut, dadurch verschiebt jeder Aufruf den Stack. Dieser Branch baut eine eigene `dcxmtr.dll` mit korrekter Schnittstelle.

## Änderungen gegenüber v0.1.4

- `source/dcxmtr.cpp`: neue Hülle, alle sieben `DCX_*` als `__stdcall` mit den Signaturen aus `Sensor_Library.dll` (`DCX_UseCalibration(uint64_t)`, `DCX_Authorize(const char*)`, `DC_VendorData_S` mit Pack 8). Exporte undekoriert (`-Wl,--kill-at`), mit `FS_NO_DC_EXPORT` werden die `DC_*` nicht exportiert.
- Herstellerdaten werden befüllt (`DLLVersion 0x0100`, `HardwareVersion 0x0100`, Seriennummer `FAKE0001`).
- Startup nur einmal: Läuft spotread schon, wird der Prozess wiederverwendet. Ein beendeter Prozess wird neu gestartet.
- Shutdown: `q` senden, bis 3 s auf das Prozessende warten, erst dann hart beenden. Beim Entladen der DLL wird ein verbliebener spotread beendet.
- Fehlercodes von Datacolor (Namen aus `Sensor_Library.dll`, Verhalten aus der Original-`dcxmtr.dll` nachvollzogen):

  | Code | Name | Wann |
  |---|---|---|
  | `0x10001` | `DC_ERROR_NOT_INITIALIZED` | Aufruf ohne laufendes spotread (wie das Original auch bei Authorize, UseCalibration) |
  | `0x10002` | `DC_ERROR_INVALID_PARAMETER` | NULL-Zeiger (bei Startup zusätzlich systemError = 1, wie das Original) |
  | `0x10004` | `DC_ERROR_TRANSMISSION_ERROR` | spotread lässt sich nicht starten (Pfad falsch, kein `command`) |
  | `0x10005` | `DC_ERROR_SHORT_READ` | Ausgabe ohne lesbares XYZ |
  | `0x10006` | `DC_ERROR_TIMEOUT` | keine Bereitmeldung von spotread |
  | `0x20001` | `DC_WARNING_ALREADY_INITIALIZED` | zweites Startup; Rückgabe trotzdem 1, wie im Original |

  Die Zuordnung von 0x10004 bis 0x10006 zu spotread-Fehlern ist eigene Wahl, die Bedeutung der Namen passt sinngemäß.
- `autocal.ini` wird zuerst neben der DLL gesucht, dann neben der EXE.
- Log immer nach `%LOCALAPPDATA%\FakeSensor\debug.log` (eine Zeile pro Aufruf; `debug=1` ergänzt die spotread-Ausgaben). Der KeyCode wird nicht protokolliert.
- `environment=` ergänzt die Umgebung des Aufrufers (mehrere Einträge mit `;`), statt sie zu ersetzen.
- XYZ wird × 1000 **gerundet**. Das Original schneidet ab (`cvttsd2si`, Faktor 1000.0), der Unterschied ist höchstens 0,001 cd/m², hilft aber beim Schwarzwert. `ReadAmbientLightLevel` liefert Y in cd/m² (gerundet, begrenzt auf 65535) statt Y × 1000 (lief in `ushort` über).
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

## dc24mtr.dll (Spyder PRO), seit 2026-12-12

Autocal 14 v2.0 zeigt nur noch "Spyder" an und probiert nacheinander SpyderX (`dcxmtr.dll`, PID 2560),
SpyderX2 (`dcx2mtr.dll`, PID 2570) und Spyder PRO (`dc24mtr.dll`, PID 2571). Weiter geht es nur mit dem
Spyder PRO; ein verbundener SpyderX endet mit "Can not detect the sensor". Fuer Autocal v2.0 wird deshalb
`dc24mtr.dll` eingesetzt, `dcxmtr.dll` bleibt das Original von Datacolor/JVC.

- Gleiche Quelle (`source/dcxmtr.cpp`), gebaut mit `-DFS_DC24`: Exporte `DC24_*` plus
  `DC24_HasHighBrightness` (liefert 0, von Autocal nicht importiert), Herstellerdaten 12 Byte
  (`SerialNumber` ByValTStr SizeConst=8, hier "FAKE024").
- Beim Laden schreibt die DLL eine Zeile mit DLL-Pfad, EXE, PID und `LOCALAPPDATA` ins Log.
  Logort: `%LOCALAPPDATA%\FakeSensor\debug.log`, sonst `%TEMP%\FakeSensor`, sonst `%PUBLIC%\FakeSensor`.
- Hinweis: Programme in einem MSIX-Paket (z. B. die Claude-Desktop-App und ihre Kindprozesse) sehen
  `%LOCALAPPDATA%` umgeleitet. Das Log, das Autocal schreibt, ist dort nicht sichtbar.
- `test/AutocalSensorTest.exe <dll>` erkennt die Schnittstelle an den Exporten und bindet die Funktionen
  per GetProcAddress aus genau dieser DLL.
- Getestet am 2026-12-12: Platzhalter und EODIS3 bestanden; in Autocal 14 v2.0 erkannt, Dauermessung
  ueber den EODIS3 ohne Fehler.
