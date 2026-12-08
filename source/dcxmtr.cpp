// dcxmtr.cpp: SpyderX-Schnittstelle (DCX_*) fuer JVC Autocal 14 v2.0
//
// Autocal 14 (.NET 4.6.2, Sensor_Library.dll, Klasse SpyderIF) importiert diese
// Funktionen mit CallingConvention.Winapi, also __stdcall auf x86. Die Original-DLL
// von Datacolor endet z. B. bei DCX_GetXYZ mit "ret 0Ch". Die Exportnamen muessen
// undekoriert sein (Build mit -Wl,--kill-at).
//
// Gebaut als eigene dcxmtr.dll mit FS_NO_DC_EXPORT: nur die sieben DCX_* werden exportiert.

#include "pch.h"
#include "dccmtr.h"
#include "fslog.h"
#include <stdint.h>

#pragma pack(push, 8)
typedef struct {              // C#: Sequential, Pack=8, CharSet=Ansi
	uint16_t DLLVersion;
	uint16_t HardwareVersion;
	char     SerialNumber[9]; // ByValTStr, SizeConst=9
} DC_VendorData_S;
#pragma pack(pop)
static_assert(sizeof(DC_VendorData_S) == 14, "DC_VendorData_S muss 14 Byte gross sein");

#define DCX_API extern "C" __declspec(dllexport)

DCX_API uint8_t __stdcall DCX_Startup(DC_VendorData_S* pVendorData, uint16_t usbPid)
{
	fs_log("DCX_Startup(pVendorData=%p, usbPid=%u)", (void*)pVendorData, usbPid);
	bool ok = fs::startup(usbPid);
	if (ok && pVendorData) {
		pVendorData->DLLVersion = 0x0100;
		pVendorData->HardwareVersion = 0x0100;
		memset(pVendorData->SerialNumber, 0, sizeof(pVendorData->SerialNumber));
		memcpy(pVendorData->SerialNumber, "FAKE0001", 8);
	}
	fs_log("DCX_Startup -> %d", ok);
	return ok ? 1 : 0;
}

DCX_API uint8_t __stdcall DCX_Authorize(const char* keycode)
{
	// KeyCode nicht ins Log schreiben (Lizenzschluessel von JVC/Datacolor)
	fs_log("DCX_Authorize(keycode=%s) -> 1", keycode ? "<gesetzt>" : "NULL");
	return 1;
}

DCX_API uint8_t __stdcall DCX_UseCalibration(uint64_t type)
{
	// 0 GENERAL, 1 STANDARD_LED, 2 WIDE_LED, 3 GB_LED. Die Spektralkorrektur
	// passiert in spotread (-X datei.ccss), der Wert wird nur protokolliert.
	fs_log("DCX_UseCalibration(type=%llu) -> 1", (unsigned long long)type);
	return 1;
}

DCX_API uint8_t __stdcall DCX_GetXYZ(int32_t* pX, int32_t* pY, int32_t* pZ)
{
	int x = 0, y = 0, z = 0;
	bool ok = fs::getXYZ(&x, &y, &z);
	if (ok) {
		if (pX) *pX = x;
		if (pY) *pY = y;
		if (pZ) *pZ = z;
	}
	fs_log("DCX_GetXYZ -> %d (%d %d %d)", ok, x, y, z);
	return ok ? 1 : 0;
}

DCX_API void __stdcall DCX_Shutdown(void)
{
	fs_log("DCX_Shutdown()");
	fs::shutdown();
}

DCX_API uint32_t __stdcall DCX_GetDetailedError(uint8_t* systemError)
{
	if (systemError)
		*systemError = 0;
	uint32_t err = fs::lastError();
	fs_log("DCX_GetDetailedError -> %u", err);
	return err;
}

DCX_API uint8_t __stdcall DCX_ReadAmbientLightLevel(uint16_t* pLux)
{
	unsigned short lux = 0;
	bool ok = DC_ReadAmbientLightLevel(&lux);
	if (ok && pLux)
		*pLux = lux;
	fs_log("DCX_ReadAmbientLightLevel -> %d (lux=%u)", ok, lux);
	return ok ? 1 : 0;
}
