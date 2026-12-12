// dcxmtr.cpp: SpyderX-Schnittstelle (DCX_*) bzw. mit FS_DC24 Spyder-PRO-Schnittstelle (DC24_*)
// fuer JVC Autocal 14 v2.0
//
// Autocal 14 v2.0 zeigt nur noch "Spyder" an und probiert nacheinander SpyderX (dcxmtr.dll,
// PID 2560), SpyderX2 (dcx2mtr.dll, PID 2570) und Spyder PRO (dc24mtr.dll, PID 2571).
// Weiter geht es nur mit dem Spyder PRO; ein verbundener SpyderX endet mit "Can not detect
// the sensor". Fuer Autocal wird diese Datei deshalb mit -DFS_DC24 als dc24mtr.dll gebaut.
// Beide Schnittstellen sind gleich bis auf die Seriennummer (9 bzw. 8 Zeichen inkl. Null).
//
// Autocal 14 (.NET 4.6.2, Sensor_Library.dll, Klasse SpyderIF) importiert diese
// Funktionen mit CallingConvention.Winapi, also __stdcall auf x86. Die Original-DLL
// von Datacolor endet z. B. bei DCX_GetXYZ mit "ret 0Ch". Die Exportnamen muessen
// undekoriert sein (Build mit -Wl,--kill-at).
//
// Gebaut als eigene dcxmtr.dll bzw. dc24mtr.dll mit FS_NO_DC_EXPORT: nur die sieben DCX_*
// bzw. DC24_* (plus DC24_HasHighBrightness) werden exportiert.

#include "pch.h"
#include "dccmtr.h"
#include "fslog.h"
#include <stdint.h>

#ifdef FS_DC24
#define FS_FN(n) DC24_##n
#define FS_NAME "DC24"
#define FS_SN_LEN 8              // SpyderPROIF: ByValTStr, SizeConst=8
#define FS_SERIAL "FAKE024"      // hoechstens FS_SN_LEN-1 Zeichen
#define FS_VENDOR_SIZE 12
#else
#define FS_FN(n) DCX_##n
#define FS_NAME "DCX"
#define FS_SN_LEN 9              // SpyderIF: ByValTStr, SizeConst=9
#define FS_SERIAL "FAKE0001"
#define FS_VENDOR_SIZE 14
#endif

#pragma pack(push, 8)
typedef struct {              // C#: Sequential, Pack=8, CharSet=Ansi
	uint16_t DLLVersion;
	uint16_t HardwareVersion;
	char     SerialNumber[FS_SN_LEN];
} DC_VendorData_S;
#pragma pack(pop)
static_assert(sizeof(DC_VendorData_S) == FS_VENDOR_SIZE, "DC_VendorData_S hat die falsche Groesse");
static_assert(sizeof(FS_SERIAL) <= FS_SN_LEN, "Seriennummer zu lang");

#define DCX_API extern "C" __declspec(dllexport)

// Fehlerverhalten wie im Original dcxmtr.dll (Datacolor), siehe dccmtr.h

DCX_API uint8_t __stdcall FS_FN(Startup)(DC_VendorData_S* pVendorData, uint16_t usbPid)
{
	fs_log(FS_NAME "_Startup(pVendorData=%p, usbPid=%u)", (void*)pVendorData, usbPid);
	if (!pVendorData) {
		fs::setError(fs::DC_ERROR_INVALID_PARAMETER, 1);   // Original setzt systemError = 1
		fs_log(FS_NAME "_Startup -> 0 (pVendorData NULL)");
		return 0;
	}
	bool ok = fs::startup(usbPid);
	if (ok) {
		pVendorData->DLLVersion = 0x0100;
		pVendorData->HardwareVersion = 0x0100;
		memset(pVendorData->SerialNumber, 0, sizeof(pVendorData->SerialNumber));
		memcpy(pVendorData->SerialNumber, FS_SERIAL, sizeof(FS_SERIAL) - 1);
	}
	fs_log(FS_NAME "_Startup -> %d (Fehler 0x%X)", ok, fs::lastError());
	return ok ? 1 : 0;
}

DCX_API uint8_t __stdcall FS_FN(Authorize)(const char* keycode)
{
	// KeyCode nicht ins Log schreiben (Lizenzschluessel von JVC/Datacolor)
	if (!fs::isStarted()) {
		fs::setError(fs::DC_ERROR_NOT_INITIALIZED);
		fs_log(FS_NAME "_Authorize -> 0 (nicht gestartet)");
		return 0;
	}
	fs::setError(fs::ERR_OK);
	fs_log(FS_NAME "_Authorize(keycode=%s) -> 1", keycode ? "<gesetzt>" : "NULL");
	return 1;
}

DCX_API uint8_t __stdcall FS_FN(UseCalibration)(uint64_t type)
{
	// Autocal deklariert ulong (8 Byte), das Original raeumt nur 4 Byte ab (ret 4).
	// Wir raeumen 8 Byte, passend zum Aufrufer. Bedeutung: 0 GENERAL, 1 STANDARD_LED,
	// 2 WIDE_LED, 3 GB_LED. Die Spektralkorrektur macht spotread (-X datei.ccss).
	if (!fs::isStarted()) {
		fs::setError(fs::DC_ERROR_NOT_INITIALIZED);
		fs_log(FS_NAME "_UseCalibration(type=%llu) -> 0 (nicht gestartet)", (unsigned long long)type);
		return 0;
	}
	fs_log(FS_NAME "_UseCalibration(type=%llu) -> 1", (unsigned long long)type);
	return 1;
}

DCX_API uint8_t __stdcall FS_FN(GetXYZ)(int32_t* pX, int32_t* pY, int32_t* pZ)
{
	if (!fs::isStarted()) {
		fs::setError(fs::DC_ERROR_NOT_INITIALIZED);
		fs_log(FS_NAME "_GetXYZ -> 0 (nicht gestartet)");
		return 0;
	}
	if (!pX || !pY || !pZ) {
		fs::setError(fs::DC_ERROR_INVALID_PARAMETER);
		fs_log(FS_NAME "_GetXYZ -> 0 (NULL-Zeiger)");
		return 0;
	}
	int x = 0, y = 0, z = 0;
	bool ok = fs::getXYZ(&x, &y, &z);
	if (ok) {
		*pX = x;
		*pY = y;
		*pZ = z;
	}
	fs_log(FS_NAME "_GetXYZ -> %d (%d %d %d, Fehler 0x%X)", ok, x, y, z, fs::lastError());
	return ok ? 1 : 0;
}

DCX_API void __stdcall FS_FN(Shutdown)(void)
{
	fs_log(FS_NAME "_Shutdown()");
	fs::shutdown();
}

DCX_API uint32_t __stdcall FS_FN(GetDetailedError)(uint8_t* systemError)
{
	uint8_t sys = 0;
	uint32_t err = fs::lastError(&sys);
	if (systemError)
		*systemError = sys;
	fs_log(FS_NAME "_GetDetailedError -> 0x%X (systemError %u)", err, sys);
	return err;
}

DCX_API uint8_t __stdcall FS_FN(ReadAmbientLightLevel)(uint16_t* pLux)
{
	if (!fs::isStarted()) {
		fs::setError(fs::DC_ERROR_NOT_INITIALIZED);
		fs_log(FS_NAME "_ReadAmbientLightLevel -> 0 (nicht gestartet)");
		return 0;
	}
	if (!pLux) {
		fs::setError(fs::DC_ERROR_INVALID_PARAMETER);
		fs_log(FS_NAME "_ReadAmbientLightLevel -> 0 (NULL-Zeiger)");
		return 0;
	}
	unsigned short lux = 0;
	bool ok = DC_ReadAmbientLightLevel(&lux);
	if (ok)
		*pLux = lux;
	fs_log(FS_NAME "_ReadAmbientLightLevel -> %d (lux=%u)", ok, lux);
	return ok ? 1 : 0;
}

#ifdef FS_DC24
// Das Original dc24mtr.dll exportiert zusaetzlich DC24_HasHighBrightness (ohne Parameter,
// "ret"). Autocal importiert sie nicht; der Vollstaendigkeit halber: kein High-Brightness-Modus.
DCX_API uint8_t __stdcall DC24_HasHighBrightness(void)
{
	fs_log("DC24_HasHighBrightness() -> 0");
	return 0;
}
#endif
