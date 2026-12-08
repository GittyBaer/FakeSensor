// fake-spotread: ahmt die Ausgaben von ArgyllCMS spotread nach, damit sich
// dcxmtr.dll ohne Sensor testen laesst.
//   Leertaste/andere Taste -> eine "Messung" (Werte steigen pro Messung)
//   q, Q, ESC oder EOF     -> Ende
// Option -black: liefert Y = 0 (fuer den zeroFix-Test)
#include <stdio.h>
#include <string.h>

static const char* prompt =
	"\nPlace instrument on spot to be measured,\n"
	"and hit [A-Z] to read white and setup FWA compensation (keyed to letter)\n"
	"[a-z] to read and make FWA compensated reading from keyed reference\n"
	"'r' to set reference, 's' to save spectrum,\n"
	"'h' to toggle high res., 'k' to do a calibration\n"
	"Hit ESC or Q to exit, any other key to take a reading: ";

int main(int argc, char** argv)
{
	bool black = false;
	for (int i = 1; i < argc; i++)
		if (strcmp(argv[i], "-black") == 0)
			black = true;

	setvbuf(stdout, NULL, _IONBF, 0);
	printf("Fake spotread (Testplatzhalter)\n");
	printf("%s", prompt);

	int n = 0;
	for (;;) {
		int c = getchar();
		if (c == EOF || c == 'q' || c == 'Q' || c == 27)
			break;
		n++;
		double y = black ? 0.0 : 100.0 + n * 0.001;
		printf("\n Result is XYZ: %f %f %f, D50 Lab: 100.000000 0.000000 0.000000\n",
			95.047 + n * 0.001, y, 108.883 + n * 0.001);
		printf("%s", prompt);
	}
	printf("\n");
	return 0;
}
