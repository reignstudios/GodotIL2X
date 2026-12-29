# GodotIL2X

Notes for agents working in this repository. Keep this file current: when a decision or a build step changes, change it here in the same commit.

## Goal

A GDExtension that lets a standard Godot 4.8 editor (the build without C#) use C# classes as node types. Two runtimes are both fully supported, for running a game and for exporting it:

- **.NET 10**, hosted inside Godot's process through `hostfxr`.
- **IL2X**, the owner's C# to native compiler (its own repository, not part of this one), which compiles the same C# into a native library that needs no .NET.

Which runtime a game uses is a choice of the project. Another runtime, such as the older Mono, may be added later, so nothing may assume there are only two.

## Decisions

- **Node types only.** A C# class that derives from a Godot class is registered as a node type (an extension class). There is no script layer: a `.cs` file is ordinary code and is never attached to a node.
- **Our own bindings**, written by our own generator from Godot's `extension_api.json`. Public names follow Godot's built-in C# (`Node3D`, `_Process`, `RotateY`, `[Export]`). godot-dotnet is a reference to read, not a dependency.
- **The generator starts small.** It writes only the classes the test scene needs and their base classes until both runtimes work, then the whole API.
- **The native library is plain C**: no C++, no godot-cpp, only Godot's `gdextension_interface.h`. It is the bootloader, the same file for every game. Each runtime sits behind one small interface in it (start, get the entry method, stop).
- **Two native files in an export**: the bootloader and the game library.
- **One entry method for every runtime**: `godot_il2x_init`, with the signature of a GDExtension initialization function. It is generated into the game assembly together with `Main`, because IL2X exports only methods of the assembly that has `Main`. After that call Godot and C# call each other directly through function pointers.
- **Publishing is a command first.** A hook in Godot's export dialog comes later.
- **IL2X targets used here: C and LLVM only.** First `msvc` with PortableGC, then `clang` and `--compiler llvm`. The Java target, asm.js, NaCl and PNaCl play no part.
- **Platforms, in this order:** Windows x64, then macOS and Linux (with GCC there), then WASM. Nothing else.

## Rules for the C#

One set of bindings serves every runtime, so the bindings and all generated code keep to what an ahead-of-time compiler supports:

- No reflection for registration, no `Reflection.Emit`, no expression trees, no assembly loading. Registration code is written by the source generator. The loader used under .NET is the one exception and is never compiled by IL2X.
- Godot and C# call each other only through `delegate* unmanaged[Cdecl]` function pointers and `[UnmanagedCallersOnly]` static methods with blittable types. No P/Invoke, no delegates marshalled to native code.
- Every method Godot can call catches all exceptions and reports them through Godot's error output. Under IL2X an exception that escapes to native code ends the process.
- An address is passed to Godot only while the object is pinned. Do not assume the collector moves objects, and do not assume it does not.
- A wrapper of a Godot object has `Dispose` and a finalizer that only queues the release. The main thread empties the queue once a frame. Never call Godot from the finalizer thread.
- Godot's main thread is not the runtime's main thread under IL2X. Record Godot's main thread at init and never ask the runtime.
- Keep to a small set of base class library types. IL2X has its own core library, which is not complete, and it has no stack traces.
- Every IL2X build of the bindings and the test game uses `--strict`, so a place IL2X cannot compile is a build error and not a `NotSupportedException` at run time.

## IL2X stays general

IL2X has nothing to do with Godot. Nothing Godot-specific goes into it, and its repository is never changed from here. When something is missing in IL2X, stop and propose it to the owner as a general IL2X feature, in plain words with an example, before working around it.

## Git and workflow

- Commit locally on the branch `dev`. Never push, never open a pull request, never create or switch branches, never rebase, amend, reset or otherwise rewrite history. The owner pushes.
- Small steps, one commit each, and a short plain report after each step.
- Never commit generated output, logs, caches or temporary files. Keep in git what Godot needs: `*.import`, `*.uid`, `export_presets.cfg`.
- No fixed machine paths in committed files. The locations of Godot, `il2x` and other tools come from arguments or environment variables.
- Do not kill processes you did not start, and do not install software.
- Ask the owner before adding an option or changing a decision above.

## The self-test

`self_test.gd` on the root of `main.tscn` stays in GDScript on purpose: it is a neutral observer, so the same check works for every C# runtime. Run:

```text
<godot console executable> --headless --path <this folder> --fixed-fps 60 -- --selftest
```

It must print exactly `SELFTEST frame=60 rotation_y=0.983334` and exit with code 0, on every runtime. (The value is 59/60 because `Main` is processed before its child `Box`.)

## Layout

- `project.godot`, `main.tscn`, `self_test.gd`: the test project.
- `GodotIL2X.csproj` and the game's `.cs` files in the root: the game assembly.
- `addons/godot_il2x/`: the extension. `native/` (C source and its build script), `managed/` (bindings, source generators, loader), `tools/` (the bindings generator, which the build of the bindings runs), `bin/` (built files, ignored by git), and the `.gdextension` file.

## Building

All commands run from the root of this repository, in PowerShell. `<godot>` is the Godot 4.8 console executable.

1. **Native library** (`addons/godot_il2x/bin/godot_il2x.dll`), with the newest Visual Studio that has the C++ x64 tools:

   ```text
   addons/godot_il2x/native/build.ps1 -Godot <godot>
   ```

   The first run dumps `gdextension_interface.h` and `extension_api.json` from that editor into `addons/godot_il2x/native/godot_api/` (ignored by git). Later runs need no `-Godot`; `-RedumpApi` dumps again after a Godot update. The environment variable `GODOT` works in place of `-Godot`.

2. **C# projects** (the game, and with it the loader, which goes to `addons/godot_il2x/bin/`):

   ```text
   dotnet build
   ```

   The game's assembly goes to `.godot/godot_il2x/bin/<configuration>/`. The build also writes `addons/godot_il2x/bin/godot_il2x_game.cfg`, which tells the native library where the assembly of the last build is.

   The same build writes the engine classes of the bindings. It builds the bindings generator (`addons/godot_il2x/tools/GodotIL2X.BindingsGenerator`) and runs it on the `extension_api.json` that step 1 dumped, so step 1 comes first. The generated C# goes to `addons/godot_il2x/managed/GodotIL2X.Bindings/obj/Generated/`; it is never checked in, and it is written again only when the API file, the generator or the class list changes. `skipped.txt` in that folder lists every member that was left out and why.

   Which classes are written is the property `GodotBindingClasses` of the bindings project: names separated by `;` (base classes come with them), or `all`. The default is `MeshInstance3D`, which is what the test scene needs. To try the whole API: `dotnet build addons/godot_il2x/managed/GodotIL2X.Bindings -p:GodotBindingClasses=all`, and a plain `dotnet build` afterwards goes back to the default.

3. **Let Godot find the extension** once after a fresh checkout (this writes `.godot/`):

   ```text
   <godot> --headless --path . --import
   ```

The native library reads `addons/godot_il2x/godot_il2x.cfg` (`runtime = dotnet` or `runtime = il2x`); the environment variable `GODOT_IL2X_RUNTIME` overrides it. When the runtime or the game's C# code is missing, Godot prints an error and keeps running without the C# classes.

## Building for IL2X

`<il2x>` is the IL2X compiler (`il2x.exe`). The game is a program built as a library: IL2X keeps `Main`, and the native library runs it on a thread of its own (see `ExtensionMain.ProgramMain`).

```text
<il2x> publish GodotIL2X.csproj --output-type library --compiler msvc --strict -o .godot/godot_il2x/il2x/msvc
```

The collector is PortableGC, IL2X's default. The game library is `.godot/godot_il2x/il2x/msvc/c/bin/msvc/GodotIL2X.dll`; it exports `IL2X_Main`, `IL2X_Shutdown` and `godot_il2x_init`. The command builds the C# project in `Release` first, so `godot_il2x_game.cfg` then names the `Release` assembly for the .NET runtime.

The runtime `il2x` of the native library loads the game library from `addons/godot_il2x/bin/godot_il2x_game.dll`, a fixed name next to the native library, so copy the published library there under that name. (The setting `il2x_library`, a path relative to the native library, names another place.) It starts one thread that stays inside `IL2X_Main`, waits until `Main` reports that it runs, and calls `IL2X_Shutdown` after Godot's last deinitialize call. Nothing of .NET is loaded on this path.

Run the game on IL2X without changing the settings file:

```text
$env:GODOT_IL2X_RUNTIME = 'il2x'
<godot> --headless --path . --fixed-fps 60 -- --selftest
```

When the IL2X program ends, PortableGC writes one line of its own to the error output (`PortableGC: collections=... retain high-water=...`). That is IL2X, not an error.

## An exported game

Godot's own export (the preset `Windows Desktop` in `export_presets.cfg`, into the git-ignored `export/` folder) writes the executable and its `.pck`, and copies the native library `godot_il2x.dll` next to the executable, because the `.gdextension` file names it. The files of the C# runtime are added next to the executable afterwards. There is no project folder in an exported game, so everything is found next to the native library:

- **IL2X:** the game library `godot_il2x_game.dll`. Its presence is what tells the native library to use IL2X: with no `runtime` setting, a game library of IL2X next to it means `il2x`. No settings file is shipped. The folder holds four files, nothing of .NET, and runs on a PC without .NET.

```text
<godot> --headless --path . --export-release "Windows Desktop" export/il2x/GodotIL2X.exe
Copy-Item addons/godot_il2x/bin/godot_il2x_game.dll export/il2x/
export/il2x/GodotIL2X.exe --headless --fixed-fps 60 -- --selftest
```

A settings file `godot_il2x.cfg` next to the executable is read when it is there (`runtime = ...`, and the settings of that runtime), and it wins over what the files say. The settings file of the project (`addons/godot_il2x/godot_il2x.cfg`) is not part of an export: the native library reads the file one folder up only when the `.gdextension` file is there too.
