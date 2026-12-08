/* stackprobe.dll: ruft eine Funktion mit drei gepushten DWORDs auf und misst,
 * wie viele Bytes der Aufgerufene vom Stack raeumt.
 *   Rueckgabe = Bytes, die nach dem Aufruf noch auf dem Stack liegen.
 *   stdcall mit n DWORD-Parametern: 12 - 4*n.  cdecl: immer 12.
 * ESP wird danach in jedem Fall wiederhergestellt, der Test selbst bleibt stabil.
 * Nur x86 (i686). */
#include <stdint.h>

__declspec(dllexport) int __stdcall Probe3(void* fn, uint32_t a1, uint32_t a2, uint32_t a3, uint32_t* ret)
{
	uint32_t r = a3, before, after;
	__asm__ volatile(
		"movl %%esp, %%esi\n\t"
		"pushl %%eax\n\t"      /* a3 */
		"pushl %%edx\n\t"      /* a2 */
		"pushl %%ecx\n\t"      /* a1 = erster Parameter */
		"call *%%ebx\n\t"
		"movl %%esp, %%edi\n\t"
		"movl %%esi, %%esp\n\t"
		: "+a"(r), "+c"(a1), "+d"(a2), "=S"(before), "=D"(after)
		: "b"(fn)
		: "memory", "cc");
	if (ret)
		*ret = r;
	return (int)(before - after);
}
