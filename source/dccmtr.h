#pragma once

// DC_API: Beim Bau von dcxmtr.dll (FS_NO_DC_EXPORT) werden die DC_*-Funktionen
// nicht exportiert, die DLL bietet dann nur die stdcall-Hülle DCX_* an.
#ifdef FS_NO_DC_EXPORT
#define DC_API
#else
#define DC_API __declspec(dllexport)
#endif

extern "C" {
	DC_API bool DC_Startup(int* pVendor, unsigned short usb);
	DC_API bool DC_Authorize(int* key, int includeDatacolor);
	DC_API bool DC_UseCalibration(unsigned long type);
	DC_API bool DC_GetXYZ(unsigned short frames, int* pX, int* pY, int* pZ);
	DC_API void DC_Shutdown();
	DC_API unsigned int DC_GetDetailedError(char* error);
	DC_API bool DC_ReadAmbientLightLevel(unsigned short* pLux);
	DC_API bool DC_WriteAmbientLightControlRegVal(char val);
	DC_API bool DC_SetLED(char mode, unsigned short rate);
}

// Interne Logik, von DC_* und DCX_* gemeinsam genutzt (autocal14-Patch)
namespace fs {
	// Fehlercodes (eigene Werte, Datacolor-Codes sind bis auf WRONG_USBPID unbekannt)
	const unsigned int ERR_OK = 0;
	const unsigned int ERR_NOT_STARTED = 0x10001;   // Messung ohne laufendes spotread
	const unsigned int ERR_START_FAILED = 0x10002;  // spotread nicht gestartet / keine Bereitmeldung
	const unsigned int ERR_MEASURE_FAILED = 0x10003; // keine bzw. unlesbare Messung

	bool startup(unsigned short usbPid);
	bool getXYZ(int* pX, int* pY, int* pZ);
	void shutdown();
	unsigned int lastError();
	void killChild();   // nur fuer DllMain: Kindprozess beenden, ohne Join
}
