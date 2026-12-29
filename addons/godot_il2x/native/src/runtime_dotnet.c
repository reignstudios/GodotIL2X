/* The runtime "dotnet": .NET 10, hosted inside Godot's process.
 * Not hosted yet; this is the empty shape of a runtime. */
#include "godot_il2x.h"

static bool dotnet_start(void) {
	return true;
}

static GDExtensionInitializationFunction dotnet_get_entry(void) {
	return NULL;
}

static void dotnet_stop(void) {
}

const gdil2x_runtime gdil2x_runtime_dotnet = {
	"dotnet",
	dotnet_start,
	dotnet_get_entry,
	dotnet_stop,
};
