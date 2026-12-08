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
	// Fehlercodes von Datacolor (Konstanten DC_ERROR_* in Sensor_Library.dll, Klasse SpyderIF,
	// Verwendung im Original dcxmtr.dll nachvollzogen)
	const unsigned int ERR_OK = 0;
	const unsigned int DC_ERROR_NOT_INITIALIZED = 0x10001;     // Aufruf ohne erfolgreiches Startup
	const unsigned int DC_ERROR_INVALID_PARAMETER = 0x10002;   // NULL-Zeiger
	const unsigned int DC_ERROR_TRANSMISSION_ERROR = 0x10004;  // hier: spotread laesst sich nicht starten
	const unsigned int DC_ERROR_SHORT_READ = 0x10005;          // hier: Ausgabe ohne lesbares XYZ
	const unsigned int DC_ERROR_TIMEOUT = 0x10006;             // hier: keine Bereitmeldung von spotread
	const unsigned int DC_WARNING_ALREADY_INITIALIZED = 0x20001; // zweites Startup (Original liefert dabei 1)

	bool startup(unsigned short usbPid);
	bool getXYZ(int* pX, int* pY, int* pZ);
	bool isStarted();
	void setError(unsigned int err, unsigned char systemError = 0);
	void shutdown();
	unsigned int lastError(unsigned char* systemError = nullptr);
	void killChild();   // nur fuer DllMain: Kindprozess beenden, ohne Join
}
