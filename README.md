# GodotIL2X

C# for the standard Godot 4.8 editor (the build without C#), as a GDExtension.

You write classes in C# that derive from Godot's classes. Godot sees each one as a class of its own, like `Node3D` or `Timer`: you add it to a scene, set its properties in the inspector, connect its signals, and call it from GDScript. A class in a file of its own name is a script as well: C# is in the Language list of the editor's "Attach Node Script" window, and `Enemy.cs` can be attached to a node.

The same C# runs in four ways, and you choose one in a menu of the editor:

- **.NET**, loaded into Godot's process. .NET has to be installed on the PC that runs the game.
- **.NET Self-Contained**, the same with .NET itself in the game's folder. Nothing has to be installed, and an exported game is about 80 MB larger.
- **.NET AOT**, .NET's own ahead-of-time compiler (Native AOT). It turns the C# into a native library that brings its small runtime with it. No .NET has to be installed on the PC that runs the game, and an exported game is four files.
- **IL2X**, a compiler that turns the C# into C or LLVM IR and that into a native library. Nothing of .NET is loaded, and an exported game is four files.

.NET is **.NET 10 or .NET 11**, as you choose for the project.

This repository is the extension (`addons/godot_il2x/`) and a test project around it: a box car to drive and the test scenes. It runs on **Windows and Linux**, on x64 and on ARM64, **and on macOS**, on Apple silicon and on Intel.

## What you need

On every system:

- **Godot 4.8**, the standard build. Below, `<godot>` is the path of its program: on Windows the console executable (`Godot_v4.8-stable_win64_console.exe`), on Linux `Godot_v4.8-stable_linux.x86_64`, on macOS `/Applications/Godot.app/Contents/MacOS/Godot`.
- **The .NET 10 SDK or the .NET 11 SDK.** It builds the C# on every runtime. The .NET 11 SDK builds for both versions; see "The .NET version" for what else each one needs.
- **For the runtime IL2X:** the IL2X compiler, built on that system: `dotnet build IL2X.CLI -c Release` in the folder of IL2X.
  **Tell the editor once where it is:** choose "Set the IL2X Path..." in the GodotIL2X menu and pick the folder of IL2X, or the program in it: `IL2X.CLI/bin/Release/net10.0/il2x.exe` (`il2x`, without an ending, on Linux and macOS).
  Below, `<il2x>` is that folder or program; the commands for a terminal take it as `-IL2X <il2x>`, or from the environment variable `IL2X`.
- **To export a game:** Godot's export templates (Editor > Manage Export Templates) and an export preset, as for any Godot project.

And a C compiler. It builds the small native library once, .NET AOT links with it, and IL2X compiles with it:

| | What to install | Compilers of IL2X |
| --- | --- | --- |
| Windows | Visual Studio with the workload "Desktop development with C++" (on ARM64 with its ARM64 build tools); for `clang` and `llvm` also its component "C++ Clang tools for Windows" | `msvc` (the default), `clang`, `llvm` |
| Linux | GCC with its C++ library, or Clang (both for all entries of the menu; `llvm` needs Clang 15 or newer on the PATH) | `gcc` (the default), `clang`, `llvm` |
| macOS | Apple's command line tools (`xcode-select --install`) or Xcode | `llvm` (the default), `clang` |

**The commands below are written for Windows** and run in PowerShell, from the folder of your project. On Linux and macOS each script has the same name with `.sh` and takes the same options: `addons/godot_il2x/native/build.sh -Godot <godot>`. If Windows does not let a script run, start it as `powershell -ExecutionPolicy Bypass -File <script> <arguments>`. (The scripts only start `addons/godot_il2x/tools/godot_il2x.cs`, a C# file that the .NET SDK runs; `-Help` lists the options.)

Instead of passing `-Godot <godot>` and `-IL2X <il2x>` each time you can set the environment variables `GODOT` and `IL2X`.

## Put it into your project

1. **Copy the folder `addons/godot_il2x`** of a fresh checkout of this repository into the `addons` folder of your Godot project.

2. **Write the C# project** into the root of your Godot project, next to `project.godot`. Its name is the name of your game's assembly, for example `MyGame.csproj`:

   ```xml
   <Project>

     <Import Project="addons/godot_il2x/managed/GodotIL2X.Game.props" />

     <PropertyGroup>
       <!-- The .NET version: net10.0 or net11.0. The editor's GodotIL2X menu changes it, too. -->
       <TargetFramework>net10.0</TargetFramework>
       <Nullable>enable</Nullable>
     </PropertyGroup>

     <Import Project="addons/godot_il2x/managed/GodotIL2X.Game.targets" />

   </Project>
   ```

   It compiles every `.cs` file of your project. There is one C# project per Godot project.

3. **Build the native library**, once (and again after an update of the addon or of Godot):

   ```powershell
   addons/godot_il2x/native/build.ps1 -Godot <godot>
   ```

   It also reads the description of Godot's classes out of your Godot, from which the next step writes the C# classes. The library is for the system and the processor it is built on, so each computer builds its own.

4. **Build the C#:**

   ```powershell
   dotnet build
   ```

   The first build also writes and compiles all of Godot's classes (about a thousand), which takes ten seconds on a fast PC and longer on others. Later builds compile only your code.

5. **Open the project in Godot**, or let Godot read it without a window:

   ```powershell
   <godot> --headless --path . --import
   ```

These commands are for the first time. **From then on the editor builds**: pressing Play builds first, and Project > Tools > "C#: Build" builds without playing (see "Build and run"). The part of the addon that does this is C# itself, which is why the first build is a command.

If you use git, ignore what is built: `.godot/`, `bin/`, `obj/`, `/export/` and `/addons/godot_il2x/native/godot_api/`.

## A first class

Save this as `Spinner.cs`, anywhere in your project:

```csharp
using Godot;

/// <summary>Turns around its Y axis.</summary>
public partial class Spinner : Node3D
{
    /// <summary>How fast it turns, in turns per second.</summary>
    [Export(PropertyHint.Range, "0,5,0.1")]
    public float TurnsPerSecond { get; set; } = 0.5f;

    /// <summary>Emitted each time a whole turn is done.</summary>
    [Signal]
    public delegate void TurnedEventHandler(int turns);

    private float _angle;
    private int _turns;

    public override void _Ready()
    {
        GD.Print("Spinner is ready. The C# runtime is ", CSharpRuntime.Name, ".");
    }

    public override void _Process(double delta)
    {
        float step = (float)delta * TurnsPerSecond * Mathf.Tau;
        RotateY(step);
        _angle += step;
        if (_angle >= Mathf.Tau)
        {
            _angle -= Mathf.Tau;
            _turns++;
            EmitSignalTurned(_turns);
        }
    }

    /// <summary>Starts counting the turns again.</summary>
    [Export]
    public void ResetTurns()
    {
        _turns = 0;
    }
}
```

Build: in the editor choose Project > Tools > "C#: Build" (or run `dotnet build` in a terminal and click into the editor's window again). `Spinner` is now in the "Create New Node" dialog, below `Node3D`. Add one to a scene: the inspector shows "Turns Per Second" with a slider, the Node dock shows the signal `turned`, and the editor's help (F1, search for "Spinner") shows what the doc comments say.

To GDScript it is a class like any other:

```gdscript
var spinner := Spinner.new()
spinner.turns_per_second = 2.0
spinner.turned.connect(func(turns): print("turn ", turns))
spinner.reset_turns()
add_child(spinner)
```

A scene file names the class as its node type, exactly as for a class of the engine:

```text
[gd_scene format=3]

[node name="Main" type="Spinner"]
```

## A script

The same class works as a script, the way Godot's own C# and GDScript are used. **A `.cs` file is a script when it holds the class it is named after**: `Spinner.cs` above is one, because it declares `Spinner`.

To make one in the editor: select a node, say a `CharacterBody3D`, press the "Attach Script" button of the scene dock, choose **C#** as the language and press Create. Godot writes the file, named after its class:

```csharp
using Godot;

public partial class Enemy : CharacterBody3D
{
    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
    }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
    {
    }
}
```

The C# project picks the file up by itself. **Until the next build the script does nothing**: the editor says once that the class is not built, and the node keeps the values you give it. Build (Project > Tools > "C#: Build", or just press Play): the game runs the script, and the editor shows its exported properties in the inspector at once.

A scene file has the node with its class of the engine and the script:

```text
[ext_resource type="Script" path="res://Enemy.cs" id="1"]

[node name="Enemy" type="CharacterBody3D"]
script = ExtResource("1")
```

Everything in "The rules" below holds for a script as for a class, because a script is a class. What differs:

- **To Godot the node stays a `CharacterBody3D`**: `get_class()` says so, and GDScript's `node is Enemy`, a variable typed `Enemy` and an exported property of the type `Enemy` do not take it. In C# `node is Enemy` and `GetNode<Enemy>(...)` work. Use the class as a node type ("Create New Node" > `Enemy`) where Godot has to know the type.
- **A script can be attached to an object of a class of the engine only**, and of the class its C# class derives from. An object that is of a C# class already (a node of the type `Enemy`, or a node with another C# script) does not take one: derive the class instead.
- **`SetScript` in C# replaces the C# object**: after `body.SetScript(script)` the variable `body` stands for nothing. Take the id before and ask Godot again: `var enemy = (Enemy)GodotObject.InstanceFromId(id);`. (Godot's own C# has the same rule.)
- **A file with several classes, or with another name than its class, is plain code** and not a script. So is everything below `addons/godot_il2x/`.
- **Properties a script makes while it runs** (`_GetPropertyList`, `_Get`, `_Set`) are known to the editor only when the class has `[Tool]`, as with GDScript. Without it the editor does not show them, and a value written into a scene file by hand is dropped when the editor saves the scene, and by an export. (A node of the node type keeps them without `[Tool]`.)
- Godot writes a file `Enemy.cs.uid` next to a script, as for GDScript. Keep it in git.

Opening a script from the editor follows Editor Settings > Text Editor > External: with an external editor set there, Godot starts it. Otherwise Godot's own script editor shows the file, with colors for C#, and checks nothing: the build does.

## Build and run

### In the editor

- **Play (F5) builds first.** The editor saves, builds the C# project, and starts the game with the new code. While it builds the editor waits (a few seconds).
- **A build that fails stops Play.** The errors are listed in the panel "C# Build" at the bottom of the editor, with file, line and column, and printed in the Output panel. A double click on one opens the file at that line (in the external editor of Editor Settings > Text Editor > External, if one is set).
- **Project > Tools > "C#: Build"** builds without playing.
- **A build made elsewhere** (`dotnet build` in a terminal, a build in your code editor) is taken when the editor's window gets the focus again.
- **A build never waits for a program to close.** You can build while the editor is open and while a game still runs: both run copies of the files a build writes (kept in `.godot/godot_il2x/run/`), so a game that runs goes on with the code it started with.

**After a build the editor loads the new C# code by itself, without a restart.** A script or class you just wrote is there: it can be attached or added, the inspector shows its exported properties, and the help has its doc comments. For what was open already:

- **Nodes and resources keep their values.** A property that is still there with the same type keeps what you set; a new one has its default value; one that is gone, or has another type now, is dropped.
- **A `[Tool]` class runs its new code.** Its objects are made again: the constructor runs and the exported values are put back, but `_Ready` is not called again, and fields that are not exported start fresh.
- **A plugin written in C#** is taken out (`_ExitTree`) and put in again (`_EnterTree`).
- **Two changes need a restart of the editor**, and Godot says so in the Output panel: a class that derives from another class of Godot than before, and `[Tool]` put on a class or taken off it.

### Which runtime

**The menu "GodotIL2X" at the top of the editor, next to the play buttons, chooses what the game is played on**, and its button shows the choice: `GodotIL2X: .NET (10)`.

| Entry | What it does | First build of a change |
| --- | --- | --- |
| .NET | runs the C# on the .NET that is installed, inside Godot | a second or two |
| .NET Self-Contained | the same, on a .NET that comes with the game | two seconds; the very first gets .NET as a package (about 40 MB) |
| .NET AOT | compiles it to a native library with .NET's own compiler | several seconds |
| IL2X (MSVC), IL2X (GCC), IL2X (Clang) | compiles it to C with IL2X, and that with this compiler | twenty seconds and more |
| IL2X (LLVM) | compiles it to LLVM IR with IL2X | twenty seconds and more |

- **The menu shows what your system has**: MSVC only on Windows, GCC only on Linux.
- **The next Play uses it.** Nothing has to be restarted.
- **Each entry keeps what it built.** Going back to one compiles nothing as long as the code is the same.
- **An entry that cannot be built on this PC is gray** and says what is missing.
- **"Build"** builds for the chosen entry without playing.
- **Which IL2X is used** and where it was found stands at the end of the menu, or what is wrong with it: no path set, not found, not built yet, or in need of an update.
- **"Set the IL2X Path..."** says where it is: pick the folder of IL2X or the program in it. It is kept in the editor's settings (Editor Settings > Godot Il2x > Il2x Compiler Path), not in your project. The environment variable `IL2X` wins over it, and without both an `il2x` on the PATH is used. No other place is searched.

**The choice is yours alone**: it is written to `.godot/godot_il2x/local.cfg`, which git ignores. What a project starts with, for everybody, is in `addons/godot_il2x/godot_il2x.cfg`: `runtime = dotnet`, `dotnet-selfcontained`, `nativeaot` or `il2x`, and for IL2X `il2x_compiler = msvc`, `gcc`, `clang` or `llvm` (without it each system takes its default, which is best when people on several systems share the project). The environment variables `GODOT_IL2X_RUNTIME` and `GODOT_IL2X_COMPILER` win over both; the menu then says so and cannot be changed.

**The editor itself always runs C# on .NET**, whichever the game uses: only .NET can let go of code it has loaded and load the next build. The first line Godot prints says what runs: `runtime: il2x (llvm)` for a game, `runtime: dotnet in the editor, il2x (llvm) for the game` in the editor.

### The .NET version

**Two different things have a version number.** The **SDK** is the tool that builds; the **.NET version** is what your code is made for: which .NET runs it, and which .NET classes and which C# it may use. A new SDK builds for older versions too, so you never need two SDKs: with the .NET 11 SDK you make a game for .NET 10 or for .NET 11.

**The entry ".NET Version" of the GodotIL2X menu chooses 10 or 11.** The choice is the project's, not yours alone: it is the line `<TargetFramework>net10.0</TargetFramework>` of your `.csproj`, which is in git and which your code editor reads as well. Changing the line by hand is the same. 10 is a good choice unless you want something that is new in 11: it is a version with long support.

| The game runs on | To play it here | On the player's PC |
| --- | --- | --- |
| .NET | an SDK of the version or newer, **and the runtime of that version** | the .NET runtime of that version |
| .NET Self-Contained, .NET AOT | an SDK of the version or newer | nothing |
| IL2X | an SDK of the version or newer | nothing |

- **A version or an entry that cannot be used on this PC is gray**, and says what to install.
- **IL2X** compiles the same code, whichever version it is made for, but runs it on its own library, which is that of .NET 10. A class that is new in .NET 11 fails in the build with IL2X.
- **The editor** runs on the newest .NET that is installed when it starts, which loads the C# of both versions. So the version of the game never needs another editor or a restart (only after you installed a newer .NET while the editor was open).
- **An export preset** can name another version than the project ("Dotnet Version", next to "Runtime").
- The environment variable `GODOT_IL2X_DOTNET` (`10`, `11`) wins over all of it; `publish.ps1` has the option `-DotnetVersion`.
- **A file `global.json`** in your project can hold back a newer SDK. If the menu says that the SDK here is an older one than you installed, look there.
- .NET 8 and .NET 9 are not supported by this addon.

A good way to work: stay on .NET while you write the game, and switch to the runtime you ship to test it.

### From a terminal

```powershell
dotnet build
<godot> --path .
```

builds and runs on .NET. For IL2X:

```powershell
addons/godot_il2x/tools/publish.ps1 -IL2X <il2x> -Compiler llvm
$env:GODOT_IL2X_RUNTIME = 'il2x'
$env:GODOT_IL2X_COMPILER = 'llvm'
<godot> --path .
```

The first line compiles your C# to the game library of that compiler (`addons/godot_il2x/bin/game/il2x-llvm/godot_il2x_game.dll`); without `-Compiler` it is the default of your system. (On Linux the library is `libgodot_il2x_game.so`, on macOS `libgodot_il2x_game.dylib`, and the two variables are set with `export GODOT_IL2X_RUNTIME=il2x GODOT_IL2X_COMPILER=llvm`.) The next two choose what the game runs on in this PowerShell window. For .NET AOT it is `publish.ps1 -Runtime nativeaot` and `GODOT_IL2X_RUNTIME = 'nativeaot'`, for .NET Self-Contained both times `dotnet-selfcontained`. Without the variables a game started here runs on what the menu of the editor says.

To run the editor itself on IL2X or .NET AOT, write `editor_runtime = il2x` into `godot_il2x.cfg` (or set the environment variable `GODOT_IL2X_EDITOR_RUNTIME`). Neither can load a library a second time, so that editor has to be restarted after each build, and says so.

## Export a game

Export as any Godot project: Project > Export, choose or add a preset for the system you are on, press "Export Project...". **Each system exports its own games**: the C# is compiled with the compilers of that system, for its processor.

**The preset has the option "Runtime"** (in the section "C#", at the end of its options): the entries of the menu, or "Project Default", which is the setting in `godot_il2x.cfg`. The choice of the menu is for Play only and never changes an export. **"Dotnet Version"** below it is the .NET version, or "Project Default", which is that of your `.csproj`. The export builds the C# for that runtime (in Release) and puts its files next to the game:

- **IL2X:** the executable, its `.pck`, `godot_il2x.dll` and `godot_il2x_game.dll`. It runs on a PC without .NET.
- **.NET AOT:** the executable, its `.pck`, `godot_il2x.dll` and `godot_il2x_game_aot.dll`. It runs on a PC without .NET.
- **.NET:** the executable, its `.pck`, `godot_il2x.dll`, your assembly, the bindings (5 MB), the loader and three small settings files. The PC that runs it needs the .NET runtime of the version the game is made for (.NET 10 or .NET 11); without it the game starts without its C#, and prints which one to install.
- **.NET Self-Contained:** the executable, its `.pck`, `godot_il2x.dll`, a small settings file, and the folder `dotnet` with your assembly, the bindings and .NET itself (about 90 MB, 190 files). It runs on a PC without .NET. Security updates of .NET reach the players with your next export, because the game does not use the .NET of their PC. .NET is not trimmed to what the game uses: a game trimmed that way did not start.

On Linux and macOS the two libraries are named `libgodot_il2x.so` and `libgodot_il2x_game.so`, or `.dylib`.

**On macOS** these files are inside the app: the libraries in `Contents/Frameworks`, and what .NET needs in `Contents/Resources/GodotIL2X`. Godot signs them and the app. In the preset:

- Set **Binary Format > Architecture** to the processor of your Mac, `arm64` or `x86_64`. A game with C# cannot be `universal` (which is Godot's default for a new preset), and the export says so.
- For `arm64` Godot asks for the project setting Rendering > Textures > VRAM Compression > **Import ETC2 ASTC**.
- Switch on **Codesign > Entitlements > Disable Library Validation** when you sign without a certificate. Godot does it for the export anyway, and otherwise shows a window that says so after each one.
- The signature Godot makes without an Apple certificate is enough for your own Mac. For other people's Macs an app needs a certificate and Apple's notarization, as any Godot game.

**When the C# does not build, the export fails**, and the errors are in the export's messages and in the Output panel. A preset for another system than the one you are on fails with a message that says so.

From the command line, for the runtime the preset names:

```powershell
<godot> --headless --path . --export-release "Windows Desktop" export/MyGame.exe
```

(Build once before, in the editor or with `dotnet build`: the export is C# of the addon.) Or for a runtime you name, whatever the preset says:

```powershell
addons/godot_il2x/tools/publish.ps1 -IL2X <il2x> -Export "Windows Desktop" -Godot <godot>
addons/godot_il2x/tools/publish.ps1 -Runtime nativeaot -Export "Windows Desktop" -Godot <godot>
addons/godot_il2x/tools/publish.ps1 -Runtime dotnet -Export "Windows Desktop" -Godot <godot>
addons/godot_il2x/tools/publish.ps1 -Runtime dotnet-selfcontained -DotnetVersion 11 -Export "Windows Desktop" -Godot <godot>
```

`"Windows Desktop"` is the name of your preset. The game goes to `export/<runtime>/` (`-ExportDir` names another folder, `-ExportName` another name for the executable, `-ExportDebug` uses Godot's debug template).

**The text of your C# files is not in the exported game.** Scenes with `.cs` scripts work as in the project: the pack has the path of each script with an empty file, and nothing of the other `.cs` files; the classes are in the game library or assembly.

## The rules

### Classes

- A C# class that derives from a class of Godot (`Node` and everything below it, `Resource`, `RefCounted`, `GodotObject`) is a class of Godot. It has to be `partial`, stand directly in a namespace or in none, and have a constructor without parameters. What cannot be registered is a build error that says why.
- **The name inside Godot is the name of the class without its namespace**: `Game.Things.Enemy` is `Enemy`. Two classes with one name, or a class named like a class of the engine, are build errors.
- A C# class may derive from another C# class. An abstract class is known to Godot as a class that cannot be made. A generic class is not a class of Godot, but an abstract one can be the base of classes that are: `class Pool<T> : Node` and `partial class BulletPool : Pool<Bullet>`.
- Godot makes the instances, also one to read the default values of the properties. So a constructor should only set fields; do the work in `_Ready`.
- Overriding a virtual method of the engine (`_Ready`, `_Process`, `_PhysicsProcess`, `_Input`, `_Draw`, ...) needs no mark.

### Names

Inside Godot the members of a C# class are named as the engine names its own:

| C# | Inside Godot |
| --- | --- |
| property or method `MaxSpeed`, `TakeDamage` | `max_speed`, `take_damage` |
| signal `HealthChangedEventHandler` | `health_changed` |
| argument `oldValue` | `old_value` |
| constant `MaxSpeed`, enum value `WhenPaused` | `MAX_SPEED`, `WHEN_PAUSED` |
| `HTTPPort`, `V2I` | `http_port`, `v2_i` |

Capital letters and digits split the words mechanically. Where that gives a name you do not want, every attribute takes another one: `[Export(Name = "v2i")]`, `[Signal(Name = "...")]`.

### `[Export]`

`[Export]` is the one mark for what a class gives to Godot. What is not marked stays C# only.

```csharp
[Export] public float MaxSpeed { get; set; } = 10f;        // a property: max_speed
[Export(PropertyHint.Range, "0,100,1")] public int Health = 100;
[Export] public Texture2D? Icon { get; set; }               // a resource, picked in the inspector
[Export] public Godot.Collections.Array<Node3D> Targets { get; set; } = new();

[ExportGroup("Engine")]
[Export] public float Power { get; set; }                   // under the heading "Engine"

[Export] public int TakeDamage(int amount, bool critical = false) { ... }   // a method: take_damage(amount, critical = false)
[Export] public const int MaxLevel = 99;                    // a constant: MyClass.MAX_LEVEL
[Export] public enum State { Idle, WhenPaused }             // an enum: MyClass.State.WHEN_PAUSED
```

- **Properties** are shown in the inspector and saved with the scene. The type gives the editor of the value: an enum is a list, a `[Flags]` enum check boxes, a node class a node of the scene, a resource class a resource. A hint (`PropertyHint.Range` and the like) gives another one. `[ExportGroup]`, `[ExportSubgroup]` and `[ExportCategory]` start a heading.
- A property also gets the methods `get_max_speed()` and `set_max_speed()`. Where a base class has a method of that name already, they are `get_<name>_property()` and `set_<name>_property()`.
- **Methods** take and return any type the bindings pass. A method Godot cannot call (a type Godot has no value for, `ref`/`out`, `params`, a generic method, two marked methods with one name) is a build error. A default of `null` for text or a collection is the empty value in Godot. An override of an exported `virtual` method needs no mark. `[Export]` on an override of a method of the engine (`_Ready`) is a build error, because Godot calls it already.
- **Constants** have to be integers, which is all Godot's classes can have. The values of an exported enum are constants of the class, so two enums of one class cannot both have `None`.
- **An exception** in a method Godot calls is caught and reported in Godot's error output; the call gives nil and the game goes on.
- `[ExportToolButton("Text")]` on a `Callable` property is a button in the inspector. The class needs `[Tool]`.

### `[Signal]`

```csharp
[Signal] public delegate void HealthChangedEventHandler(int oldValue, int newValue);
```

A delegate inside the class whose name ends in `EventHandler`. It gives the signal `health_changed` to Godot, and to C# the event `HealthChanged`, the method `EmitSignalHealthChanged(old, new)` and the name `SignalName.HealthChanged`.

Signals of the engine are C# events as well: `button.Pressed += OnPressed;`. To wait for one: `await ToSignal(timer, Timer.SignalName.Timeout);`.

### `[Tool]`

A class with `[Tool]` runs in the editor too. A class without it runs only in the game: in the editor Godot shows a stand-in that has the exported properties, keeps and saves their values, and runs no C# code.

A class that derives from a class of the editor needs `[Tool]`. One that derives from `EditorPlugin` is a plugin by itself: the editor makes one when it starts, with no `plugin.cfg` and nothing to switch on.

`[Icon("res://icon.svg")]` on a class gives it an icon in the editor.

### `[Rpc]`

```csharp
[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true)]
public void TakeHit(int damage) { ... }
```

On a method of a node class, with the options of Godot's own C#. The method is given to Godot without a second mark, and is called with `Rpc("take_hit", 5)`. It cannot be static.

### Doc comments

The `/// <summary>` of a class and of what it exports is what the editor's help shows for it. `<remarks>` is the long description of a class, `<param>` and `<returns>` are added to the description of a method. A `<see cref="..."/>` shows the name as code, not as a link.

### Objects

- One Godot object is one C# object, whoever made it. `GetNode<Spinner>("Spinner")` gives the object with its C# fields, and `is` and `as` work.
- After `Free()` (or `QueueFree()` once it ran) the C# object still exists, `GodotObject.IsInstanceValid(obj)` is false, and a call into Godot throws `ObjectDisposedException`.
- `async` and `await` work as in Godot's own C#: after an `await`, a method that started on Godot's main thread is on the main thread again. From another thread, use `CallDeferred` or `GodotSynchronizationContext.Instance.Post(...)` to reach the tree.
- Packed arrays are C# arrays (`byte[]`, `Vector3[]`) and are copied on the way in and out. `Godot.Collections.Array` and `Dictionary` are references to Godot's own, as in GDScript.

## What is different from Godot's own C#

Code written for Godot's C# mostly reads the same here: the classes, methods, properties, signals, `GD`, `Mathf`, `Variant`, `Callable` and the collections have the same names. The differences:

- **A class is a node type first.** Every C# class is in the "Create New Node" dialog under its own name. It is a script too when its file is named after it, and then one class can be used both ways.
- **Not every `.cs` file is a script**: only a file that holds the class it is named after. Godot's own C# treats every `.cs` file as a script.
- **A node with a C# script is not of the script's class to GDScript** (`node is Enemy` is false there); a node of the node type is.
- **Names inside Godot are snake_case.** GDScript, `Call("take_damage")`, signal names in a scene file and animation tracks use `max_speed`, not `MaxSpeed`. Use the generated names to be safe: `MethodName.TakeDamage`, `PropertyName.MaxSpeed`, `SignalName.HealthChanged`.
- **`[Export]` also marks methods, constants and enums.** In Godot's C# every public method is visible to GDScript; here only what is marked.
- **The editor always runs C# on .NET**, also for a game that runs on IL2X. It builds on Play and loads the build without a restart, as Godot's C# does; the very first build of a project is a command.
- **After a build, objects of `[Tool]` classes are made again**: the exported values are kept, other fields are not, and `_Ready` is not called again.
- **There is no `[GlobalClass]`**: every C# class is in the editor's dialogs under its name, a resource class too, as a class of Godot and not as a named script.
- Text for a `StringName` or `NodePath` is converted once and kept. Methods that take any number of arguments take them one by one without an array.

## Known limits

- **Windows and Linux (x64 and ARM64), macOS (Apple silicon and Intel).** On an ARM64 computer Godot, the .NET SDK and the C++ tools all have to be the ones for ARM64. The web is planned.
- **A game is built on the kind of computer it is for**: an ARM64 game for Windows on a Windows ARM64 PC, and so on.
- **An exported game for macOS is for one processor**: a game for both kinds of Mac is two exports, each made on such a Mac.
- **On macOS a call from GDScript to C# costs far more with IL2X (Clang)** than with the other entries: about 0.45 microseconds on Apple silicon and 1.75 on an Intel Mac, where IL2X (LLVM) takes 0.02 and 0.08. So IL2X (LLVM) is the default there. The cause is known and is to be solved in IL2X.
- **Two changes need a restart of the editor**: another base class for a class that exists, and `[Tool]` added or removed. Everything else is loaded after a build.
- **Each build the editor loads leaves memory behind until the editor is closed**: 13 KB for a C# class on average (Godot keeps the old table of a class that is registered again), 2.3 MB a build for the 180 classes of the test project. An editor that is closed in the same moment it loads a build can crash while closing (Godot is still making its help pages); nothing is lost by it.
- **After an update of the addon, restart the editor once.** The build and the game work at once; the editor itself goes on with the part of the addon it started with (the loader), and says so in the Output panel after a build.
- **The signal dock of the editor cannot write a new C# method** for a connection: write the method, mark it `[Export]`, build, and pick it.
- **No debugger setup is provided**, and attaching a .NET debugger to the Godot process is not tested. Under IL2X the game is native code.
- **On Linux .NET needs the ICU libraries of the system** (`libicu`), on every kind of .NET, as every .NET program does. Desktop systems have them.
- **IL2X has its own core library**, which is smaller than .NET's, and it has no stack traces. Code that uses reflection, `dynamic`, or a part of .NET it does not have fails at build time (the build uses `--strict`), not in the game.
- **A call from GDScript to C# costs more on IL2X** than on .NET: 31 to 43 ns for a method instead of 29, by the compiler (LLVM is the fastest). A call from C# to Godot costs nearly the same on every runtime.
- **Left out of the value types:** the OK HSL members of `Color`.
- **The classes of the engine have no doc comments in C#**: your code editor shows their names and types, not Godot's descriptions.
- **A class nested in another class** cannot be a class of Godot, and a property made with `_Get` cannot hold nil (nil means "no such property").
- The classes of the editor cost an exported IL2X game about 70 KB, and your doc comments their length twice; nothing strips them yet.

## This repository

- `addons/godot_il2x/`: the extension. `native/` is the C source of the native library, `managed/` the C# (bindings, source generator, loader), `tools/` the generator of the bindings, and the commands for a terminal (`godot_il2x.cs`, which `publish.ps1`, `publish.sh` and the other scripts start).
- `car/`, `main.tscn`: a box car to drive (W/A/S/D, Space brakes, Tab opens the menu of test scenes).
- `tests/`: the test scenes, about 3,000 checks that have to give the same lines on every runtime. `tests/run.ps1 -Godot <godot> [-Runtime dotnet|dotnet-selfcontained|nativeaot|il2x] [-Compiler msvc|gcc|clang|llvm]` runs them (`tests/run.sh` on Linux and macOS).
- `AGENTS.md`: the design decisions, what the bindings cover in detail, and how the tests work.

Code that was ported from Godot is listed in `addons/godot_il2x/THIRD_PARTY_NOTICES.md`.
