# GodotIL2X

Notes for agents working in this repository. Keep this file current: when a decision or a build step changes, change it here in the same commit.

## Goal

A GDExtension that lets a standard Godot 4.8 editor (the build without C#) use C# classes as node types and as scripts. Two runtimes are both fully supported, for running a game and for exporting it:

- **.NET 10**, hosted inside Godot's process through `hostfxr`.
- **IL2X**, the owner's C# to native compiler (its own repository, not part of this one), which compiles the same C# into a native library that needs no .NET.

Which runtime a game uses is a choice of the project. Another runtime, such as the older Mono, may be added later, so nothing may assume there are only two.

## Decisions

- **A C# class is a class of Godot, and a script as well when a file is named after it.** A C# class that derives from a Godot class is registered as a node type (an extension class). The class a `.cs` file of the project is named after (`Enemy.cs`, class `Enemy`) is also a script: "C#" is a language of Godot's "Attach Node Script" window, and the file can be attached to a node. Every other `.cs` file is ordinary code. (Until step 8 there were node types only. The owner asked for C# in that window on 2026-12-29.)
- **Nothing is compiled while Godot runs.** A script is a class of the game's assembly, like every other class: the source generator writes which file is which class, and a script that was not built yet is "not valid" until the next build.
- **Our own bindings**, written by our own generator from Godot's `extension_api.json`. Public names follow Godot's built-in C# (`Node3D`, `_Process`, `RotateY`, `[Export]`). godot-dotnet is a reference to read, not a dependency.
- **The generator writes the whole API** (it started with the few classes of the first test scene). What it cannot write yet is listed with the reason in `skipped.txt`, and "The order of the work" says in which step each kind comes.
- **The native library is plain C**: no C++, no godot-cpp, only Godot's `gdextension_interface.h`. It is the bootloader, the same file for every game. Each runtime sits behind one small interface in it (start, get the entry method, stop).
- **Two native files in an export**: the bootloader and the game library.
- **One entry method for every runtime**: `godot_il2x_init`, with the signature of a GDExtension initialization function. It is generated into the game assembly together with `Main`, because IL2X exports only methods of the assembly that has `Main`. After that call Godot and C# call each other directly through function pointers.
- **Names inside Godot are snake_case**, made from the C# names: a C# class is a class of the engine to GDScript, so `MaxSpeed` is `max_speed`, the signal `HealthChanged` is `health_changed`, a constant is `MAX_SPEED`. (Godot's own C# keeps the C# names, because there a class is a script.) Every attribute that gives Godot something takes `Name = "..."` for another name. Capital letters and digits split the words mechanically (`HTTPPort` is `http_port`, `V2I` is `v2_i`). The conversion is in one file, `GodotNaming.cs` of the source generator, and nowhere else.
- **`[Export]` is the one mark**: on a field or property it makes a property of Godot, on a method a method of Godot. What is not marked is not given to Godot. Signals have `[Signal]`; an overridden virtual method of the engine needs no mark.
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

## The order of the work

Steps 1 to 3 gave a rotating box on both runtimes, in the project and exported. The bindings grow in this order:

- **Step 4 (done): the foundation.** `Variant`, reference counted objects and resources, singletons, Godot's global functions, the value types with their math, the whole API switched on, the test runner with its test scenes, and the box car as the main scene.
- **Step 5 (done): collections, callables and signals.** `Array`, `Dictionary`, the packed arrays, `Callable`, signals (events, `[Signal]`, `Signal`, await), and a menu in the main scene that opens the test scenes.
- **Step 6 (done): full class registration.** Exporting objects, resources, enums and arrays with hints and groups, C# methods, constants and enums that GDScript can use, `[Rpc]`, every virtual method, `_Notification`, `_Get`/`_Set`/`_GetPropertyList` and the rest of Godot's own handling of an object, the kinds of classes (several levels, abstract, below a generic class, in a namespace), `[Tool]`, `[Icon]`, the editor test, and the settings of the car.
- **Step 8: C# as a script language.** Part 1 (done): the language, a script that runs, the editor's stand-in. Then: the build from the editor, exports, and the editor taking a build without a restart.
- **Step 7 (done): completion.** Nothing of the API left out; the classes of the editor and plugins written in C#; `async`/`await` on Godot's main thread and the rules for other threads; speed and memory (the slow path of properties measured in step 3, no garbage per frame, the long run); doc comments in the editor's help; the README.

Not in these steps: reload in the editor without a restart, a hook in Godot's export dialog, macOS, Linux, WASM.

## What the bindings cover

- **Classes.** Every class of the API (1,069 classes and about 17,000 methods in Godot 4.8, the 84 classes of the editor among them): methods, static methods, properties, enums, constants, optional arguments, methods with any number of arguments (`params Variant[]`), and the virtual methods a C# class overrides. The names are those of Godot's own C#, by the rules of Godot's own generator (`Naming.cs`): `Json`, `HttpRequest`, `CpuParticles3D`, `Node.ProcessModeEnum`.
- **Singletons** as in Godot's C#: `Input.IsActionPressed(...)` is a static class, and `Input.Singleton` gives the object, of the class `InputInstance`.
- **Global functions** in `GD` (`GD.Print`, `GD.Load<T>`, `GD.Randf`, ...); the math functions are in `Mathf`.
- **`Variant`** keeps its value on the C# side and becomes Godot's variant only during a call. With it `Call`, `Get`, `Set`, `SetMeta` and the like work for every type the bindings know. A C# nil is written into Godot's memory by Godot (`variant_new_nil`): `NativeVariant` has room for a Variant of a double precision build and is larger than the Variant of a standard one.
- **`Godot.Collections.Array` and `Dictionary`** (`Collections/`) are references to Godot's own array and dictionary, as in GDScript and in Godot's C#: assigning one, passing it to a method or putting it into a `Variant` never copies the elements, and a change made on either side is seen on the other. `Duplicate` copies. The C# object holds one reference of Godot's collection and gives it back in `Dispose`, or through the release queue when the collector finds it; what is left when Godot shuts down is given back then (`BuiltinHandles`), so an array of resources that a C# object still holds is not reported as a leak. They implement `IList<Variant>` and `IDictionary<Variant, Variant>`. `Array<T>` and `Dictionary<TKey, TValue>` wrap them and convert the elements; one made in C# is typed inside Godot too (`Array[int]`), with the class for a class of Godot or a registered C# class. In the API `typedarray::X` is `Array<X>`, with `long` and `double` for Godot's int and float. Null is passed to Godot as an empty collection. A dictionary keeps Godot's rules for keys: 1 and 1.0 are different keys.
- **Packed arrays** are C# arrays: `byte[]`, `int[]`, `long[]`, `float[]`, `double[]`, `string[]`, `Vector2[]`, `Vector3[]`, `Color[]`, `Vector4[]`. A method of the engine returns a new C# array and takes a `ReadOnlySpan<T>`, which a C# array converts to by itself (a virtual method and an exported property have the array type). **A packed array is always copied on the way**, in both directions: Godot gets a packed array of its own with the elements of the C# array, and a result is a new C# array. Neither side sees what the other does to its copy afterwards; reading a property twice gives two arrays, and `gradient.Colors[1] = ...` changes nothing. A `Variant` made from a C# array takes its copy at that moment. Null is passed as an empty array, and a null string in a `string[]` as an empty string. Numbers and vectors are copied as one block of memory (`NativeInterop/PackedArrays.cs`), strings one by one.
- **`Callable`** (`Callable.cs`, `NativeInterop/CustomCallables.cs`) is a struct, as in Godot's C#. It is a method of a Godot object (`new Callable(node, "method")`, with `Target` and `Method`), a C# method or lambda (`Callable.From(...)`, with `Delegate`), or a callable only Godot can take apart (a lambda of GDScript, a callable with bound arguments), which is kept as Godot's value. `Call`, `CallDeferred`, `Callv`, `Bind`, `Unbind`, `IsValid` and the rest work for all three.
  - **`Callable.From`** has an overload for each `Action` and `Func` with up to nine arguments (`Callable.From.cs`, written once by a script). Each one is a static lambda that reads the arguments with `Variant.As<T>` and calls the delegate: no reflection and no `DynamicInvoke`. `Callable.CreateWithTrampoline` is the same for a delegate type of its own, for generated code.
  - **A delegate reaches Godot as a custom callable** each time it is passed. Godot says when its last copy is gone, and the delegate is let go then (`Callable.DelegatesHeldByGodot` counts those held). Equal delegates are equal callables, also to Godot, so `Disconnect` and `IsConnected` find a connection made with another `Callable.From` of the same method. A callable that comes back from Godot is the same delegate again.
  - **A delegate on a Godot object belongs to that object** for Godot: a signal drops the connection when the object is freed, and the callable is invalid from then on, so nothing calls C# code of a freed object.
  - **A call with the wrong number of arguments** is refused by Godot with its usual error; called from C# (`Call`) a delegate is called directly and throws. An exception inside a delegate that Godot calls is caught and reported in Godot's error output, and the call gives nil.
  - A callable only Godot can take apart is released when the collector finds it, or when Godot shuts down (`NativeVariantOwner.ReleaseAll`), so a lambda of GDScript that C# still holds is not reported as a leak.
- **Methods with any number of arguments** (`Call`, `CallDeferred`, `EmitSignal`, `Rpc`, `RpcId`, `CallGroup`, `CallGroupFlags`, `Callv` and the rest) take `params ReadOnlySpan<Variant>`, and every type the bindings know converts to `Variant` by itself. Arguments written one by one (`EmitSignal(name, 3, position)`) stay on the stack: the compiler makes no array. Each of these methods is there a second time with `params Variant[]`, for an array.
- **A text where a `StringName` or a `NodePath` is expected** (`Input.IsActionPressed("jump")`, `GetNode("Arm")`, `Call("method")`) is converted once: the same text gives the same object again (up to 4,096 different texts of each kind; after that each conversion makes a new one). Such an object lives as long as the game, and `Dispose` leaves it alone. A `StringName` that comes from Godot (`node.Name`) is compared with another name without its text, and reads its text from Godot when it is first asked for.
- **Signals of the engine are C# events**, as in Godot's C#: `button.Pressed += OnPressed;`, `timer.Timeout -= OnTimeout;`. A signal without arguments is an `Action`; one with arguments has a delegate type next to it (`BaseButton.ToggledEventHandler`). `+=` connects a callable for the delegate and `-=` disconnects the equal one, so a lambda has to be kept in a variable to take it off again; taking off what is not connected does nothing. Adding the same handler twice is refused by Godot with its error, as `Connect` is. Every class has a nested class `SignalName` with the names, which a derived class inherits (`Button.SignalName.Pressed`, `Button.SignalName.Ready`); they go to `Connect`, `Disconnect`, `IsConnected`, `EmitSignal` and `ToSignal`. A singleton has static events (`Input.JoyConnectionChanged`). A signal whose name a method or property of the class has gets `Signal` behind its name (none in Godot 4.8).
- **`[Signal]`** on a delegate inside a C# class, whose name ends in `EventHandler`, gives the class a signal: `[Signal] public delegate void HealthChangedEventHandler(int oldValue, int newValue);`. The source generator registers it with Godot, with the names and types of its arguments, so GDScript and the editor see it and connect to it, and writes the event `HealthChanged`, the method `EmitSignalHealthChanged(int, int)` (protected) and `SignalName.HealthChanged`. **The name inside Godot is snake_case** (`health_changed`, arguments `old_value`, `new_value`), by the same rule as an exported member: a C# class is a class of the engine to GDScript, not a script. (Godot's own C# keeps the C# name there.) An argument is of any type the bindings pass, `Variant` included.
- **A connection keeps its handler alive**, and what the handler refers to: Godot holds the delegate until the signal is disconnected or the object that emits is freed. A handler that is a method of a Godot object goes with that object (see `Callable`). So an object connected to a signal of a long-lived object, such as a singleton, has to be disconnected to be collected.
- **`Signal`** (`Signal.cs`) is a struct with `Owner` and `Name`, what GDScript gets from `node.pressed`: `Connect`, `Disconnect`, `IsConnected`, `Emit`, `GetConnections`, and it can be awaited.
- **Awaiting a signal:** `Variant[] args = await ToSignal(timer, Timer.SignalName.Timeout);` (`SignalAwaiter.cs`). The method continues inside the emit, on the thread that emits, with the arguments of the signal. It never continues when the object that emits, or the object `ToSignal` was called on, is freed first. An exception after the `await` goes where the next point says.
- **`async` and `await`.** Godot's main thread has a synchronization context (`GodotSynchronizationContext`), so the code after an `await` in a method that started on the main thread runs on the main thread again: after `await Task.Delay(...)`, `await Task.Run(...)`, an `async Task<T>` method, `Task.WhenAll`, `Task.WhenAny`, a `ValueTask`, `await foreach`. `_Ready`, `_Process`, a signal handler and every other method Godot calls on the main thread start there.
  - **It continues at one fixed point of the frame**: after every node was processed (the place where the release queue is emptied), in the order the awaited things finished. Never in the middle of `_Process`. What is posted there while it runs waits for the next frame, so a method that awaits in a loop cannot hold a frame up.
  - **An exception after an `await` in an `async void` method** is caught there and reported in Godot's error output ("C# exception in code that continues after an await: ..."), and the game goes on. An exception in an `async Task` method arrives at whoever awaits it, as in any C# program; when nobody does, nobody hears of it.
  - `await ToSignal(...)` is the one exception to the fixed point: it continues inside the emit, as GDScript's `await` does.
  - `ConfigureAwait(false)` gives the context up: the code after it runs on whatever thread finished the task and must keep to what the next point allows. A method that awaits such a method is back on the main thread after its own `await`.
  - **To get to the main thread from anywhere**: `GodotSynchronizationContext.Instance.Post(_ => ..., null)` (returns at once) or `Send` (waits until it ran; on the main thread it runs at once). `GodotSynchronizationContext.IsMainThread` says where the caller is.
  - In the editor the same holds for the code of `[Tool]` classes.
- **Calls into Godot from another thread** (a `Thread` or a task of C#, a callable that Godot's `WorkerThreadPool` or one of its own threads calls). The bindings pass every call on: they hold no lock that one thread could keep from another, and their own tables (the C# objects of Godot objects, callables, the release queue) are safe to use from every thread. What is allowed is what Godot allows:
  - **Allowed:** `CallDeferred`, `SetDeferred` and `Callable.CallDeferred`, which hand the call to the main thread; posting to the synchronization context; the singletons Godot keeps safe for every thread (`Time`, `OS`, `ResourceLoader`, `WorkerThreadPool`, the servers by Godot's own rules for them); an object the thread made itself and no other thread uses yet (an `Image`, a resource, a branch of nodes that is not in the tree: build it on the thread, then `CallDeferred("add_child", branch)`); `Dispose` of anything.
  - **Refused by Godot with an error, in every build:** changing the tree from another thread, such as adding or removing a child of a node in the tree or renaming one ("... is only allowed from the main thread. Use `set_name.call_deferred(new_name)`."). Nothing changes, and C# gets no exception: Godot reports and returns.
  - **Refused by Godot with an error in the editor and in a debug export only:** most other calls on a node in the tree ("Caller thread can't call this function in this node ... Use call_deferred() or call_thread_group() instead."). A release export has no such check, and what happens there is not defined. So: nothing on a node in the tree from another thread, ever.
  - The bindings add no check of their own: it would cost every call, and most classes are used from threads rightfully.
  - A C# method that Godot calls on another thread (a callable in the `WorkerThreadPool`, `AudioStreamPlayback._Mix`) has no synchronization context: an `await` there continues on a thread of the pool. An exception in it is caught and reported like any other. An exception that leaves the method of a C# `Thread` ends the process, as in every C# program.
- **C# classes.** Every C# class that derives from a class of Godot is a class of Godot: of `Node` and what is below it, of `Resource`, of `RefCounted`, or of `GodotObject` itself (which lives until `Free`). It is declared `partial`, directly in a namespace or in none, and has a constructor without parameters, because Godot makes the instances. What cannot be registered is a build error with the reason (`GIL2X001` not `partial`, `GIL2X002` nested in another type, `GIL2X003` no such constructor, `GIL2X010` generic, `GIL2X011` a name that is taken).
  - **A C# class may derive from another C# class**, over any number of levels. Godot knows the whole chain (`KindLeaf < KindMiddle < KindBase < Node3D`), GDScript's `is` and typed variables follow it, and a GDScript can `extends` a C# class or be attached to a node of one. An override is a C# override: `base._Ready()` runs the method of the class above, and an exported method that is `virtual` or `abstract` is registered once, where it is declared, and calls the override (which needs no mark; a mark on it changes nothing).
  - **An abstract class** is known to Godot as a class that cannot be made (`ClassDB.can_instantiate` is false, the editor does not offer it).
  - **The name inside Godot is the name of the class without its namespace** (`Game.Things.Enemy` is `Enemy`), as in Godot's own C#. So two classes with one name in different namespaces, and a class with the name of a class of the engine, are build errors.
  - **A generic class is not a class of Godot**: Godot has no generic classes. Declared `abstract`, it can be the base of classes that are: `class Pool<T> : Node` and `partial class BulletPool : Pool<Bullet>`. To Godot `BulletPool` derives from `Node`, and has the exported members and the overrides of `Pool<T>` as its own.
- **C# scripts.** A `.cs` file is a script when it declares the registered C# class it is named after: `res://enemies/Enemy.cs` with `public partial class Enemy : CharacterBody3D`. The class is one that can be registered at all (it derives from a class of Godot, is `partial`, not nested, not generic), and the name is compared exactly. The source generator finds these files at build time (it is given the folder of the project, `GodotIL2XProjectDir`) and writes one line for each into the entry code (`ClassRegistrar.AddScript("Enemy", "res://enemies/Enemy.cs")`). A file with several classes, a file named otherwise (`Enemy.Movement.cs`) and every file below `addons/godot_il2x/` are plain code: Godot does not list them as resources, so they are not offered where a script is chosen.
  - **The language is C# code of the addon** (`managed/GodotIL2X.Scripting/`: `CSharpLanguage`, `CSharpScript`, the loader and the saver of `.cs` files), which `GodotIL2X.Game.props` compiles into every game. So the source generator registers its classes like the game's own, and it runs on every runtime. It is started by the entry code after the classes were registered (`CSharpLanguage.Start()`), and takes itself out of Godot when the classes go (`ScriptBridge.Stopping`). What it needs of the bindings is in `NativeInterop/ScriptBridge.cs`.
  - **Attaching a script makes a C# object of the class for the Godot object that is there**: the constructor of `Enemy` runs and takes the existing `CharacterBody3D` instead of asking Godot for a new one (`GodotObject.Adopt`). From then on that C# object is the C# object of the node: `GetNode<Enemy>()`, `GetChild`, a `Variant`, `InstanceFromId` give it, with its fields.
  - **A C# object the node had before stands for nothing afterwards**, and a call on it throws `ObjectDisposedException` with a text that says so: `var body = GetNode<CharacterBody3D>("Body"); body.SetScript(script);` leaves `body` unusable. Take the id first and ask again: `var enemy = (Enemy)GodotObject.InstanceFromId(id);`. (Godot's own C# has the same rule.) The earlier object keeps the new one alive, so a reference counted object does not go in between. Taking the script off again (`SetScript(default)`, `set_script(null)`) does the same in the other direction: the `Enemy` object keeps its C# fields and stands for nothing, and the node has a plain C# object again when it is asked for.
  - **Godot calls a script by name, with Variants** (the script instance functions of the extension interface, `GDExtensionScriptInstanceInfo3`). The bindings answer from what the class registered: exported properties (through their accessors), exported methods, the signals, the constants, the virtual methods of the engine the class overrides, `_Notification`, `_Set`/`_Get`/`_GetPropertyList`, `_PropertyCanRevert`/`_PropertyGetRevert`, `_ValidateProperty`, `_ToString`. A class and its C# base classes are looked up as one (`ClassRegistrar.MembersOf`). For a name the class does not have the answer is "no such method", and Godot goes on to the class of the object: it asks the script first for every virtual method of the engine.
  - **What is the same in both ways**, because both read the same tables: the names inside Godot, the exported properties with their hints and groups, default values (asked of ClassDB, which made one instance of the class), exported methods with default arguments, `[Signal]` with its event and `EmitSignal...`, `MethodName`/`PropertyName`/`SignalName`, the overridden virtual methods, `[Tool]`, doc comments (the page of the class), one C# object for one Godot object, `Free` and `QueueFree`.
  - **Where a node with the script `Enemy.cs` differs from a node of the class `Enemy`:**
    - Inside Godot the node is of the class the scene names: `get_class()` gives `CharacterBody3D`, and a scene file has `type="CharacterBody3D"` with `script = ExtResource(...)`. So GDScript's `node is Enemy`, a variable typed `Enemy`, an `Array[Enemy]`, and an exported property of the type `Enemy` in the inspector do not take the node; in C# `node is Enemy` is true in both ways.
    - `_Ready` is not called for a script that is attached to a node which is ready already (as with GDScript). The constructor runs when the script is attached.
    - `[Rpc]` is told to Godot through the script (`Script.get_rpc_config()`), not through `Node.rpc_config`, so `get_node_rpc_config()` of the node does not list it. `Rpc("shout", ...)` works in both ways.
    - The properties are listed as those of a script (the usage has `PROPERTY_USAGE_SCRIPT_VARIABLE`), under a heading with the name of the file.
    - A call from Godot goes by name with Variants and not through a function pointer, so it costs more (see "Speed and memory").
  - **A script is never a global class of Godot** (`class_name` in GDScript): the name is the name of the node type already, and the node type wins. So a C# script has no entry of its own in "Create New Node"; the class has.
  - **Refused, with an error that says why:** attaching a C# script to an object that is of a C# class already, as a node of that class or through another C# script (derive the class of the script from that class instead); attaching it to an object of another class of the engine than the script's class derives from; an abstract class (Godot's own check).
  - **A script whose class derives from another script's class** (`Boss.cs`: `class Boss : Enemy`) is attached to a `CharacterBody3D` like `Enemy.cs`: `get_base_script()` is `Enemy.cs`, and the object has the members of both.
  - **A resource** takes a script the same way (`Resource` with `ItemData.cs`), and is saved as `[gd_resource type="Resource"]` with the script, while `new ItemData()` is saved as `type="ItemData"`.
  - **Not built yet** (the file is there, the class is not in the C# code that runs): the script loads and is not valid. The editor prints one warning with the path and what to do; a node keeps every value its scene gives it (Godot's placeholder with "fallback"), so saving the scene loses nothing. A game prints an error and runs the node without the script.
  - **In the editor** a script of a class without `[Tool]` gets Godot's stand-in for a script instance (`placeholder_script_instance_create`), which lists the exported properties, keeps what is set, has the default values (so the revert arrow works) and runs no C# code. With `[Tool]` the C# object is made and runs.
  - **The window "Attach Node Script"** lists C# with two templates: "Node: Default" (an empty class with `_Ready` and `_Process`) and "Object: Empty". The file is named in PascalCase after its class; a name that is no C# identifier, a word of C#, or the name of another class is refused there. The base class is written with its C# name (`CpuParticles3D` for `CPUParticles3D`).
  - **Opening a script** follows Godot's setting Editor Settings > Text Editor > External: with an external editor set, Godot starts it; otherwise Godot's own script editor shows the file, with the words, comments and strings of C# colored. The editor checks nothing in the text: the build does.
  - **`.cs.uid` files:** Godot writes one next to every script, as for GDScript, and they belong in git. Plain `.cs` files get none.
- **`[Tool]`** on a class makes its code run in the editor as well. A class without it is a runtime class of Godot's interface: in the editor Godot puts a stand-in in its place, which has the exported properties with their default values, shows them in the inspector and keeps and saves what is set, and runs no C# code (no `_Ready`, no accessor, no exported method; Godot makes one real instance once, to read the default values). In the game there is no difference between the two.
- **`[Icon("res://icon.svg")]`** on a class gives it an icon in the editor, which the scene dock shows next to a node of the class. A class without it has the icon of its base class.
- **Doc comments are the class reference.** The XML doc comment (`/// <summary>`) of a registered C# class, and of what it gives to Godot (an exported property, method, constant or value of an enum, a signal), is what the editor's help shows for it: press F1 in the editor and search for the class, or hold Ctrl and click its name in a script.
  - `<summary>` of a class is its short description and `<remarks>` its long one. Everything else has one description in Godot: the summary, then the remarks, then for a method or signal a line for each `<param>` (under the name the argument has inside Godot) and one for `<returns>`.
  - Inside the text `<c>` is code, `<code>` a block of code, `<para>` a paragraph, `<paramref>` an argument, `<b>` and `<i>` bold and italic, `<list>` a list, and `<see cref="..."/>` the name it refers to, shown as code (not a link).
  - The source generator reads the comments from the source text (`DocComments.cs`), so a project needs no documentation file. It writes Godot's XML for each class that has a comment into the entry code of the game, and the editor is given it when it starts (`editor_help_load_xml_from_utf8_chars_and_len`). A game never loads it, but it is in the game's assembly and library: the text of the comments, twice its length in bytes (62 KB for the 66 documented classes of the test project, of 3.4 MB).
- **One Godot object is one C# object**, whoever made it: `new MyNode()` in C#, `MyNode.new()` in GDScript, `ClassDB.instantiate`, a scene (`scene.Instantiate<MyNode>()`), a loaded resource. `GetNode<MyNode>()`, `GetChild`, `GetParent`, a `Variant` and a value that comes back from a script all give that same C# object, with the fields it has, so `as` and `is` work as on any C# object and `ReferenceEquals` holds.
- **After `Free`** (or `QueueFree` once it has run, or `free()` in a script) the C# object is still there, and its C# fields with it, but it stands for nothing: `GodotObject.IsInstanceValid(obj)` is false, and every call into Godot throws `ObjectDisposedException` with the text "The Godot object was freed.".
- **Exported properties.** `[Export]` on a field or property of a C# class makes a property of Godot, shown in the inspector and saved with the scene or resource. Every type the bindings pass can be exported: numbers (with their exact type), `bool`, `string`, `StringName`, `NodePath`, the value types, enums, nodes and resources (classes of the engine and C# classes), `Array`, `Array<T>`, `Dictionary`, `Dictionary<TKey, TValue>`, the packed arrays, `Callable` and `Variant`.
  - **The type gives the hint**, the same one GDScript gives its own `@export` of that type (the test compares them): an enum is a list (`Idle:0,Running:1,When Paused:5`), a `[Flags]` enum check boxes, a node class a node of the scene (saved as a path), a resource class a resource, `Array<T>` and `Dictionary<TKey, TValue>` typed lists (`24/17:Texture2D`), also nested and of resources and nodes.
  - **`[Export(PropertyHint.Range, "0,10,0.1")]`** gives another hint; on a typed array or a packed array it is the hint of the elements. `Usage = PropertyUsageFlags.Storage` (saved, not shown), `Editor` (shown, not saved) or `None` (for scripts only) says where the value is used. `Name = "..."` gives another name.
  - **`[ExportGroup("Engine", "engine_")]`, `[ExportSubgroup]` and `[ExportCategory]`** on an exported member start a heading at that member. Godot's interface has no call for a category, so it is registered as an entry without a value: reading `node.get("Extras")` gives nil.
  - **`[ExportToolButton("Text", Icon = "Reload")]`** on a `Callable` property with a getter is a button in the inspector. The class needs `[Tool]`.
  - **Default values** need nothing: Godot makes one instance of the class to read them (also in the editor, where a class without `[Tool]` otherwise runs no code), so the constructor of a C# class should do nothing but set fields. With them the inspector's revert arrow works, and a value that equals the default is not written into a scene or resource file.
  - **The accessors** are methods of Godot named `get_<name>` and `set_<name>`. Where a base class has a method of that name (a property `Path` of a node: `Node.get_path`), they are `get_<name>_property` and `set_<name>_property`. A property whose name a base class has already is refused at build time.
  - A read-only field, a property without `set`, a static member and a type Godot has no value for give a build warning (`GIL2X004`, `GIL2X005`) and are not exported.
- **Exported methods.** `[Export]` on a method of a C# class makes a method of Godot: `[Export] public int TakeDamage(int amount, bool critical = false)` is `take_damage(amount, critical = false)` to GDScript, to `call`, `call_deferred`, `Callable(obj, "take_damage")` and to the editor's signal dock. The method may be static (`MyNode.twice(2)`) and need not be public. A method without the mark is not given to Godot.
  - **Arguments and result** are of any type the bindings pass, `Variant` included. Godot is told their names (in snake_case), types and classes. C# default values become Godot's; `null` for text or a collection is the empty value there, because Godot has no null for them.
  - **A build error (`GIL2X008`)**, not silence, for a marked method Godot cannot call: a type Godot has no value for, `ref`/`out`/`in`, `params`, a generic method, two marked methods with one name (Godot has no overloads), a name a base class has taken for a method or signal, a hint or usage on the mark (only `Name` is for a method), the mark on an override of a virtual method of the engine (Godot calls `_Ready` already).
  - **An exception** inside the method is caught and reported in Godot's error output, and the call gives nil.
- **Exported constants and enums.** `[Export]` on a constant of an integer type makes a constant of the class: `[Export] public const int MaxSpeed = 120;` is `MyNode.MAX_SPEED`. `[Export]` on an enum declared inside the class makes an enum of the class: `[Export] public enum State { Idle, WhenPaused }` is `MyNode.State.IDLE` and `MyNode.State.WHEN_PAUSED`; with `[Flags]` it is a set of flags. A property, argument or result of such an enum names it to Godot (`MyNode.State`), so GDScript checks the type. An enum without the mark still works as the type of an exported member: Godot sees a number with a list to pick from. Godot's interface has integer constants only, so a marked constant of another type is a build error (`GIL2X009`), as are two names that are the same inside Godot (the values of an enum are constants of the class).
- **`[Rpc]`** on a method of a node class, with the options of Godot's C#: `[Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable, TransferChannel = 1)]`. The method is given to Godot as with `[Export]`, which it does not need as well. Every new instance tells its node (`Node.rpc_config`), so `Rpc("take_hit", 5)` and GDScript's `rpc` work, and `get_node_rpc_config()` shows it. On a static method, or in a class that is not a node, the mark is a build error.
- **`MethodName` and `PropertyName`**: the source generator writes these nested classes into every registered C# class, with the names inside Godot of its exported methods and properties (`MyNode.MethodName.TakeDamage` is `take_damage`), on top of those of its C# base class. Classes of the engine have only `SignalName`: their methods and properties are called directly.
- **Virtual methods.** Every virtual method of the engine (1,243 in 83 classes of Godot 4.8) can be overridden in a C# class, with every argument and result type: `_PhysicsProcess`, `_Input`, `_UnhandledInput`, `_Draw`, `_GuiInput`, `_GetMinimumSize`, `_IntegrateForces`, `ResourceFormatLoader._Load` and the rest. An override needs no mark. Godot is told only of the methods a class really overrides, so a class that overrides nothing is not called every frame.
- **Pointers to memory of the engine.** 62 methods of the API, 59 of them virtual, take or give a pointer: the buffer of samples an audio stream fills, the bytes of a stream or a packet, a struct for the result of a ray. They have C# pointer types, with nothing copied on the way: `AudioFrame*`, `byte*`, `byte**`, `int*`, `float*`, `void*`. A method that overrides one is `unsafe`, and makes a span where that reads better:
  ```csharp
  public override unsafe int _Mix(AudioFrame* buffer, float rateScale, int frames)
  {
      var samples = new Span<AudioFrame>(buffer, frames);
      ...
  ```
  (Godot's own C# leaves all of these methods out.) The memory belongs to the engine and is valid during the call only. Memory that C# gives the engine through such a pointer (`PacketPeerExtension._GetPacket`) has to stay where it is after the method returns: `NativeMemory.Alloc`, not a C# array.
  - **The structs of the engine** those pointers refer to (`AudioFrame`, `Glyph`, `CaretInfo`, `ObjectID`, `PhysicsServer3DExtensionRayResult` and the rest, 14 in Godot 4.8) are written by the generator from the API (`NativeStructures.g.cs`), with the fields in the engine's order and the names in C# style. An object of the engine in a struct is its address (`nint`, from `GodotObject.NativeInstance`), an enum of a class is an `int` field behind a property of the enum type, and an array inside a struct (`collisions[32]`) is a struct with an index (`result.Collisions[3]`) and `Length`. The test checks their sizes, so that every runtime lays them out as C does.
  - A pointer is a type of virtual methods of the engine only: a C# class cannot export a member with one, and gets the usual build error.
- **Godot's own handling of an object** is overridden the same way; the methods are on `GodotObject`:
  - `_Notification(int what)`: Godot tells the object something (`NotificationReady`, `NotificationPredelete`, a number a script sent). The classes of the engine have handled it before.
  - `_Set(StringName, Variant)` (true: taken), `_Get(StringName)` (nil: no such property) and `_GetPropertyList()` (a list of dictionaries with "name", "type", "hint", "hint_string", "usage", "class_name", as in GDScript) give an object properties that are decided while the game runs. They are shown in the inspector and saved with a scene like exported ones. Godot asks them only for names the class has not registered.
  - `_PropertyCanRevert(StringName)` and `_PropertyGetRevert(StringName)`: the inspector's revert arrow for such a property; a value that equals the revert value is not saved.
  - `_ValidateProperty(Dictionary)`: changes how a property is listed, an exported one or one of the engine, for example read-only.
  - `_ToString()`: the text for `str()`, `print()` and C#'s `ToString()`; null leaves Godot's own.
  - Godot asks only the class of the object itself for these, never a base class. So the source generator tells Godot about an override for the class and every registered class below it, and the call is a virtual call of C#: `base._Get(...)` works as in any C# class. `_GetPropertyList` is asked once, for the whole object.
- **Generic conversions** (`Variant.From<T>`, `Variant.As<T>`) are a chain of `typeof(T) == typeof(X)` tests, which every runtime folds away, and not reflection. A typed collection says in its static constructor how it is made from a `Variant`; code that has only the type parameter runs that constructor through `RuntimeHelpers.RunClassConstructor(typeof(T).TypeHandle)`. The type parameters carry `[DynamicallyAccessedMembers(NonPublicConstructors)]`, so a trimmer keeps the constructor.
- **Reference counted objects.** Every C# object of a reference counted class holds one reference and gives it back in `Dispose`, or through the release queue when the collector finds it. Since Godot 4.7 an object comes out of `classdb_construct_object3` with its one reference already taken for the caller, and Godot takes over the one reference of an instance it asked a C# class to create; `GodotObject.cs` follows that, and the test area `resources` counts references to keep it so.
- **Value types** (`Math/`): `Vector2/3/4` and their `I` forms, `Rect2(I)`, `Aabb`, `Plane`, `Quaternion`, `Basis`, `Transform2D`, `Transform3D`, `Projection`, `Color`, `Colors`, and `Mathf`. They are written in C#, ported from Godot (see `addons/godot_il2x/THIRD_PARTY_NOTICES.md`), and never call into the engine for arithmetic. Where Godot's C# and the engine compute differently they follow the engine. Numbers are `float`, as in a standard build of Godot; the generator writes the alias `real_t` and a check at init that the sizes are Godot's. Left out: the OK HSL members of `Color` and `Mathf.DecimalCount(decimal)`. Converting a float that is outside the range of the integer type is not defined the same on every runtime (IL2X's C target differs from .NET), so neither the bindings nor a test may rely on it.
- **`GodotObject.ToString()`** gives what Godot's `str()` gives. A property whose setter the engine keeps to itself (`Control.Position`, `Control.Size`, the anchors) is set by its name.
- **`CSharpRuntime.Name`** is `dotnet` or `il2x`. The native library answers the name `godot_il2x_runtime_name` in front of Godot's `get_proc_address`, so the entry method keeps its signature.
- **The classes of the editor** (`EditorPlugin`, `EditorInterface`, `EditorInspectorPlugin`, `EditorImportPlugin`, `EditorScript` and the rest, 84 in Godot 4.8) are part of the bindings like any other class. They exist only inside the editor, and the bindings follow that:
  - Godot is told of them, and of the C# classes that derive from them, at the level of the editor (`GDEXTENSION_INITIALIZATION_EDITOR`), which an exported game never reaches. Such a C# class needs `[Tool]` (build error `GIL2X012` without it), because nothing but the editor ever runs it.
  - **A C# class that derives from `EditorPlugin` is a plugin of the editor by itself**: the editor makes one instance when it starts and puts it into its tree, as it does for a plugin that is switched on. There is no `plugin.cfg`, no GDScript and nothing to switch on. `_EnterTree` adds what the plugin brings (`AddToolMenuItem`, `AddInspectorPlugin`, a dock, an import plugin), `_ExitTree` takes it away again.
  - A game starts and runs the same with these classes compiled in. Using one there fails with an exception that says so: the singleton `EditorInterface` does not exist ("Godot has no singleton named EditorInterface now."). The editor's own program knows the classes also while it runs the game, an exported game does not know them at all; so code of a game must not ask.
  - **They cost an exported game little**: IL2X leaves out what nothing uses. The game library of the test project grew by about 70 KB of 3 MB (2%) with all 84 classes and the test plugin in it, so there is no switch to leave them out. Under .NET the bindings assembly is larger by the classes.
- **Properties whose getter the engine keeps to itself** (`Image.data`, `SpriteFrames.animations`, `NavigationPolygon.outlines`, 26 in Godot 4.8): the method (`_get_data`) is not in the API, so C# reads and writes such a property by its name, as a script does. They are the forms the engine saves these objects in, and seldom what a game wants: `Image.Data` is a dictionary with the size, the format and all the bytes.
- **`GLTFAccessor.get_type`** is `GetType_()` in C#, because every C# object has `GetType()`; the property `Type` uses it. (Godot's own C# hides `object.GetType()` there with `new`. The underscore is what Godot's C# gives a method that has the name of its class.) The global function `typeof` is `GD.Typeof`.
- **What the generator leaves out** of Godot 4.8 (`skipped.txt`): nothing. The count is of all 1,069 classes: 17,236 methods and 518 signals.

## Speed and memory

What was measured in step 7, and the rules that keep it so. The numbers are of one PC (nanoseconds for one call, best of seven runs of 100,000); the report of step 7 has the whole table.

- **A call from C# into Godot** costs 4 to 40 ns on .NET and 25 to 65 ns on IL2X, by what travels. **A call from GDScript into C#**: on .NET a method costs 28 ns and a property read or written 38 to 47, which is what the engine's own cost (a method 27, a property 37). On IL2X a method costs 40 to 57 ns and a property 52 to 81, by the compiler (`llvm` is the fastest).
- **Under IL2X each step out of C# and back costs about 25 ns** (`IsInsideTree()`: 4 ns on .NET, 25 to 31 on IL2X): the thread tells the collector that it leaves compiled code, and saves what the collector would have to read. That is IL2X's own cost of a call into native code, the same for every program, and most of what a call costs there. A `try` block costs there too (`setjmp`), so a callback has one, not two.
- **`SuppressGCTransition` for the shortest functions of Godot only**: reading the type of a Variant, and copying a plain value (a number, a vector, a color) into or out of a Variant, in `MethodCall`. .NET allows it for a function that neither waits nor calls back, and both runtimes save the step with it. Never for a call that can reach a script or a C# class, which is nearly every method of the engine.
- **.NET runs with 128 bit registers** (`DOTNET_PreferredVectorBitWidth=128`, which the native library sets before it starts the runtime; a value that is set already is kept). The JIT compiler of .NET copies and clears values of 32 bytes and more with 256 bit registers and does not clear their upper halves before it calls native code. Godot is built with SSE, and the processor runs SSE code several times slower while those halves are in use: `GetBasis()` took 122 ns instead of 38, `GetTransform()` 106 instead of 21, `GetMeta()` 277 instead of 60, a property read from GDScript 136 instead of 38. This was the "slow property path" of step 3. What it costs: `Vector<T>` and the copy loops of .NET's own library use 128 bit registers in the game's process.
- **Do not clear what Godot fills.** A callback that Godot calls often (`MethodCall` in `ClassRegistrar.cs`: every read and write of an exported property) looks nothing up that the registration can look up (`MethodSignature.FromVariant`, `ToVariant`, the destructors) and does not clear the place of a result that the called method writes as a whole.
- **No garbage in a frame from the common calls**, measured on .NET (`GC.GetAllocatedBytesForCurrentThread`, 600 frames): reading and writing transforms and other value types, `RotateY`, `MoveAndSlide`, `Input.IsActionPressed`, `Input.GetAxis`, `GetNode<T>`, `GetChild`, `GetParent`, `GetTree`, emitting a signal with value arguments (`EmitSignalMoved(0.01f, Position)`) and receiving it in C#, `Call`, `Get` and `Set` by name, and the virtual calls `_Process` and `_PhysicsProcess` themselves. A scene of 200 nodes that each do these every frame allocates 0 bytes per frame; the car scene allocates only when the text on screen is rebuilt, four times a second.
- **What still allocates:** a `StringName` or `NodePath` that Godot returns (one small object: `node.Name` is 40 bytes), a `string` result, a C# array for a packed array, a new `Godot.Collections.Array` or `Dictionary` object for a collection Godot returns, `Callable.From(...)` (the delegate), and a `Variant` that holds a value type larger than 16 bytes (it is boxed). Keep such values in a field when a frame needs them.
- **The long run** (`tests/stress/`, see below) makes and frees 30,000 nodes with 30,000 resources written in C#, 30,000 meshes and 30,000 signal connections over 3,000 frames, with forced collections. On both runtimes the number of Godot's objects, Godot's memory and the managed memory stand still from the second sample on, and Godot reports nothing left behind at the end.

## IL2X stays general

IL2X has nothing to do with Godot. Nothing Godot-specific goes into it, and its repository is never changed from here. When something is missing in IL2X, stop and propose it to the owner as a general IL2X feature, in plain words with an example, before working around it.

What IL2X lacks that a game written for .NET 10 may use, each proposed to the owner and none worked around in the bindings:

- **`Task.WhenAll(a, b)` with separate arguments**, and `Task.WhenAny` with three or more. The compiler of C# 13 takes the overloads with `params ReadOnlySpan<Task>` for them, which the core library of IL2X does not have: `error: Method not found: ... Task::WhenAll<System.Int32>(System.ReadOnlySpan...)`. With an array (`Task.WhenAll(new[] { a, b })`) the same code builds on every runtime. The test `async` passes an array for that reason.

## Git and workflow

- Commit locally on the branch `dev`. Never push, never open a pull request, never create or switch branches, never rebase, amend, reset or otherwise rewrite history. The owner pushes.
- Small steps, one commit each, and a short plain report after each step.
- Never commit generated output, logs, caches or temporary files. Keep in git what Godot needs: `*.import`, `*.uid`, `export_presets.cfg`.
- No fixed machine paths in committed files. The locations of Godot, `il2x` and other tools come from arguments or environment variables.
- Do not kill processes you did not start, and do not install software.
- Ask the owner before adding an option or changing a decision above.

## The test scenes on screen

In the main scene **Tab or F1** opens a menu of the test scenes (`car/TestMenu.cs`): the arrow keys choose, Enter or a click opens, Escape or Tab closes, and the game is paused while the menu is open. The menu is built in C# from Godot's UI nodes and hears of its buttons through their `pressed` signals; its own signal `scene_chosen` is declared with `[Signal]`. A chosen scene is shown by `tests/viewer/test_viewer.tscn` (`TestViewer.cs`): it runs the scene alone, as the runner does, and writes on screen how many checks passed and failed, with every failed line. **Escape there goes back to the car; Escape in the car ends the game.** A test scene needs nothing for this: the viewer reads the two properties the runner reads, and adds a camera and a light to a scene that has no camera.

The test area `menu` checks the menu and the viewer without a person: it sends the keys as input events and presses a button through its signal.

## The self-test

`self_test.gd` on the root of `main.tscn` is the test runner. It stays in GDScript on purpose: it is a neutral observer, so the same run checks every C# runtime. With the user argument `--selftest` it removes the rest of the main scene, loads the test scenes of `tests/` one after another, prints one line per check (`PASS <area>.<name>` or `FAIL <area>.<name>: <what>`) and a last line `SELFTEST passed=<n> failed=<n>`, and exits with code 0 only when nothing failed. Without the argument the main scene just runs.

```text
<godot console executable> --headless --path <this folder> --fixed-fps 60 -- --selftest
```

`tests/expected.txt` holds the lines a correct run prints (those that start with `PASS`, `FAIL` or `SELFTEST`). They must be the same on every runtime. `tests/run.ps1` runs the game and compares:

```text
tests/run.ps1 -Godot <godot> [-Runtime dotnet|il2x]
tests/run.ps1 -Exe export/il2x/GodotIL2X.exe
```

The environment variable `GODOT` works in place of `-Godot`. The first line of the run is `SELFTEST frame=60 rotation_y=0.983334`: the rotating box of step 1, now the first test scene. (The value is 59/60 because the scene's root is processed before its child `Box`.) Some tests do on purpose what gives an error, so these lines in the error output belong to a correct run: five `ERROR: C# exception ... deliberate ...` (two of them after an `await`), two `ERROR: C# script ...` (a script that an object cannot take), one `ERROR: Error calling from signal 'health_changed' ...` (a signal emitted with too few arguments), one `ERROR: Can't retrieve singleton 'EditorInterface' outside of editor.` and one `ERROR: Changing the name to nodes inside the SceneTree is only allowed from the main thread. ...`.

The test areas: `rotating_box`, `objects`, `exports`, `variant`, `resources`, `singletons`, `collections`, `packed`, `callables`, `signals`, `methods`, `virtuals`, `pointers`, `classes`, `scripts`, `async`, `math`, `api` (a walk through classes of different corners of the API), `car` and `menu`.

- **`math`** has C# compute a value and GDScript compute the same from the same inputs in the same run: `T("name", "<GDScript expression of a, b, c, d>", <C# value>, a, b, c, d)`. Numbers may differ by 0.0001 of the value (by 0.0001 below one); everything else has to be equal. So a new method of a value type gets its checks without a number written down.
- **`scripts`** has nodes with `.cs` scripts in its scene (`ScriptEnemy.cs`, `ScriptBoss.cs`, `ScriptDynamic.cs`), attaches a script from GDScript and from C#, takes it off again, makes a scene with a script twice, and saves and loads a resource with a script (`ScriptNote.cs`). The classes of the scripts are ordinary classes of that folder, so the same run covers them as node types.
- **`async`** runs in real time: it waits for timers and for other threads. Without a window a frame takes no time, so the runner gives a scene 2000 frames and 30 seconds before it calls it unfinished, and the test itself gives up after 20 seconds. Each step awaits the thing it waits for, and the checks run one after another in one `async` method, so their order is the same in every run.
- **`car`** holds the keys through `Input` for fixed numbers of physics frames and compares where the car is with the place it had on .NET when the test was written, within one centimeter (the car's own arithmetic is C#, whose last digits may differ between runtimes). At the end it gives the car a tuning kit and the handling for ice, as the inspector would, and checks the top speed and how the car rolls. After a change to `car/Car.cs` or to the test, the lines `CarTest: ...` of a run give the new numbers for the constants in `tests/car/CarTest.cs`.

The runtime is the one of `addons/godot_il2x/godot_il2x.cfg` unless the environment variable `GODOT_IL2X_RUNTIME` (`dotnet` or `il2x`) names another; the first line Godot prints says which one runs (`GodotIL2X: ..., runtime: il2x`). The test has to pass in the project and in an export, on both runtimes, and with IL2X for each of `msvc`, `clang` and `llvm`.

### The long run

`tests/stress/stress.tscn` (`StressRun.cs`) is not a scene of the self-test, because it takes about twenty seconds:

```text
tests/run.ps1 -Godot <godot> -Stress [-Runtime dotnet|il2x]
tests/run.ps1 -Exe export/il2x/GodotIL2X.exe -Stress
```

That runs `<godot> --headless --verbose --quit-after 6000 --path . -- --stress`: with the user argument `--stress` the main scene changes to the stress scene (an exported game takes no scene on its command line). Every frame the scene makes ten nodes of a C# class, each with a resource written in C#, a mesh of the engine and a connection to a C# method, emits their signals, and frees the ten that are forty frames old (half with `Free`, half with `QueueFree`); it also makes an image, an array, a dictionary and a callable that nothing frees by hand. Every 250 frames it forces a collection and prints a line `STRESS frame=... godot_objects=... godot_kb=... managed_kb=...`. At the end it checks that the objects are gone, that Godot holds no delegate any more, and that none of the three numbers grew over the second half of the run (`PASS stress....`, then `STRESS passed=6 failed=0`). The script fails the run also when Godot reports leaked objects or resources at the end. (`godot_kb` is 0 in an export, whose Godot does not count its memory.)

### The editor test

What Godot's editor does with the C# classes is checked by a second, small test, because an exported game has no editor: `tests/editor/editor_test.gd`, run in the headless editor.

```text
tests/run.ps1 -Godot <godot> -Editor [-Runtime dotnet|il2x]
```

That runs `<godot> --headless --editor --path . --script res://tests/editor/editor_test.gd` and compares the lines that start with `PASS`, `FAIL` or `EDITORTEST` with `tests/editor/expected.txt` (`-Update` rewrites it). The script waits until the editor has read the project's files, makes objects of a class with `[Tool]` and of one without, opens `tests/editor/editor_scene.tscn` as a person would, and reads the lines of the scene dock (for the icons) and the properties the inspector lists. It finds the plugin written in C# (`tests/editor/ProbePlugin.cs`) in the editor's tree, chooses the entry the plugin added to the menu Project > Tools, and selects a node to see the control its inspector plugin adds. Then it opens `car/car.tscn` and compares the settings of the car, as the inspector lists them, with the list in the script (`CAR_SETTINGS`; after a change to the car's exported members the failed run prints the new list). Then it opens the help page of a C# class (`EditorDocProbe`) and reads there what the doc comments of the class say. Last the scripts: C# is a language of the editor and only a file named after a class is a script; the window "Attach Node Script" is opened, C# chosen and OK pressed, which writes `tests/editor/EditorTestNewScript.cs` (the test compares the text, sees that a node with this script that is not built keeps its values, and removes the file); `tests/editor/script_scene.tscn` is opened, where a node with a script without `[Tool]` lists its properties and runs nothing and one with `[Tool]` runs; and a script is opened in Godot's script editor, which colors the words of C#. The editor ends as soon as the script is done, so the warnings about leaked RIDs and objects at the end of this run are the editor's own. The test has to pass on both runtimes and with each compiler of IL2X.

### Adding a test scene

- A folder `tests/<area>/` with a scene `<area>_test.tscn` and the C# class of its root node, which derives from `TestCase` (`tests/TestCase.cs`): it names its area and makes its checks in `Run()` with `Check("name", condition)`. A test that needs several frames returns false from `FinishesInReady`, works in `_Process` and calls `Finish()`.
- Add the scene to the list `TESTS` in `self_test.gd`. The menu of the main scene reads the same list, so the scene shows up there by itself.
- Run `tests/run.ps1 -Godot <godot> -Update`, which rewrites `tests/expected.txt`, read the diff, and run the test on the other runtime without `-Update`.
- A test may write a file only under `user://`, and removes it again (the areas `exports` and `virtuals` save a resource there to read it back).
- A test that waits for the engine (a physics frame, an input event, a redraw) waits for the thing itself, with a limit of frames, and never for a fixed number of frames: on screen a frame is much shorter than under `--fixed-fps 60`.
- A check must never depend on a window, on timing or on stack traces, and its name must not contain a value that could differ between runtimes. A check that waits for the collector must hold with a collector that reads the stack conservatively (IL2X's PortableGC on a desktop can keep the object that was used last alive).

## Layout

- `README.md`: for people who use the addon in their own project: what is needed, the steps, the rules with examples, the differences from Godot's own C# and the known limits. It was proven by following it to the letter in a new, empty project; when a command, a rule or a limit changes here, change it there in the same commit.
- `project.godot`, `main.tscn`, `self_test.gd`, `export_presets.cfg`: the test project. The main scene is a box car to drive (W/A/S/D or the arrow keys, Space brakes, Tab or F1 opens the menu of test scenes, Escape quits), with the C# runtime and the frames per second on screen.
- `car/`: the car, its camera, the text on screen and the menu of test scenes (`TestMenu.cs`), all C#. The car's settings are exported and meant to be changed in the inspector (select the node `Car` of `main.tscn`, or open `car/car.tscn`): the groups Engine, Brakes, Steering and Body with ranges, the handling (the enum `Car.HandlingMode`), the paint (a color) and a tuning kit, which is a resource written in C# (`CarTuning.cs`; `tuning_sport.tres` is one). Without changes the car drives as the test `car` expects. The car has no `[Tool]` on purpose, as the example of a class without it: a new paint shows in the running game, not in the editor's 3D view.
- `tests/`: the test scenes, one folder per area of the bindings, with `TestCase.cs` (base class of their C# root nodes), `expected.txt` and `run.ps1`. `tests/viewer/` is not a test: it is the scene that shows one test scene to a person. `tests/editor/` is the editor test, which is not a scene of the runner, and `tests/stress/` is the long run, which `tests/run.ps1 -Stress` starts.
- `export/`: exported games, one folder per runtime (ignored by git).
- `GodotIL2X.csproj`: the game assembly. It compiles every `.cs` file of the project outside `addons/godot_il2x/`.
- `addons/godot_il2x/`: the extension. `native/` (C source and its build script), `managed/` (bindings, source generators, loader), `tools/` (the bindings generator, which the build of the bindings runs, and `publish.ps1`), `bin/` (built files, ignored by git), the `.gdextension` file, and `THIRD_PARTY_NOTICES.md` (the license notices of code that was ported; add to it when porting more).
- `addons/godot_il2x/managed/GodotIL2X.Scripting/`: the script language, C# source that every game compiles in (it is not a project of its own).
- `addons/godot_il2x/managed/GodotIL2X.Bindings/`: the hand-written part of the bindings. `Math/` (the value types), `Extensions/` (the generic helpers such as `GetNode<T>`), `NativeInterop/` (everything that talks to Godot). The classes of the engine are generated next to it at build time.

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

   The same build writes the engine classes of the bindings. It builds the bindings generator (`addons/godot_il2x/tools/GodotIL2X.BindingsGenerator`) and runs it on the `extension_api.json` that step 1 dumped, so step 1 comes first. The generated C# goes to `addons/godot_il2x/managed/GodotIL2X.Bindings/obj/Generated/`; it is never checked in, and it is written again only when the API file, the generator or the class list changes. `skipped.txt` in that folder says what was left out: the counts by reason first, then every member with its reason.

   Which classes are written is the property `GodotBindingClasses` of the bindings project: `all` (the default: every class of the API), or names separated by `;` (base classes come with them, and a few classes the hand-written part needs). A short list builds faster while working on the generator: `dotnet build -p:GodotBindingClasses=MeshInstance3D`; a plain `dotnet build` afterwards goes back to the default.

3. **Let Godot find the extension** once after a fresh checkout (this writes `.godot/`):

   ```text
   <godot> --headless --path . --import
   ```

The native library reads `addons/godot_il2x/godot_il2x.cfg` (`runtime = dotnet` or `runtime = il2x`); the environment variable `GODOT_IL2X_RUNTIME` overrides it. When the runtime or the game's C# code is missing, Godot prints an error and keeps running without the C# classes.

## Building for IL2X

The game is published for IL2X with one command. `<il2x>` is the IL2X compiler (`il2x.exe`); the environment variable `IL2X` works in place of `-IL2X`.

```text
addons/godot_il2x/tools/publish.ps1 -IL2X <il2x> [-Compiler msvc|clang|llvm]
```

It runs this, with `msvc` unless `-Compiler` names another compiler:

```text
<il2x> publish GodotIL2X.csproj --output-type library --compiler msvc --strict -o .godot/godot_il2x/il2x/msvc
```

and copies the game library that IL2X wrote (`.godot/godot_il2x/il2x/<compiler>/c/bin/<compiler>/GodotIL2X.dll`, or `.../llvm/bin/GodotIL2X.dll` for `llvm`) to `addons/godot_il2x/bin/godot_il2x_game.dll`. That fixed name next to the native library is where the runtime `il2x` loads it from. (The setting `il2x_library`, a path relative to the native library, names another place.) `-IL2XOptions` passes more options on to `il2x publish`.

- To IL2X the game is a program built as a library: IL2X keeps `Main`, and Godot may call the game's methods only while `Main` runs. The native library starts one thread that stays inside `IL2X_Main`, waits until `Main` reports that it runs (see `ExtensionMain.ProgramMain`), and calls `IL2X_Shutdown` after Godot's last deinitialize call. Nothing of .NET is loaded on this path.
- The collector is PortableGC, IL2X's default. The game library exports `IL2X_Main`, `IL2X_Shutdown` and `godot_il2x_init`.
- `il2x publish` builds the C# project in `Release` first, so `godot_il2x_game.cfg` then names the `Release` assembly for the .NET runtime. A plain `dotnet build` goes back to `Debug`.
- When the IL2X program ends, PortableGC writes one line of its own to the error output (`PortableGC: collections=... retain high-water=...`). That is IL2X, not an error.

Run the game on IL2X without changing the settings file:

```text
$env:GODOT_IL2X_RUNTIME = 'il2x'
<godot> --headless --path . --fixed-fps 60 -- --selftest
```

## Exporting a game

The same command exports, with `-Export <name of an export preset>`. `<godot>` is the Godot console executable; the environment variable `GODOT` works in place of `-Godot`.

```text
addons/godot_il2x/tools/publish.ps1 -IL2X <il2x> -Export "Windows Desktop" -Godot <godot>
addons/godot_il2x/tools/publish.ps1 -Runtime dotnet -Export "Windows Desktop" -Godot <godot>
```

The first line publishes with IL2X and exports into `export/il2x/`; the second builds the C# projects in `Release` and exports into `export/dotnet/`. `-ExportDir`, `-ExportName` and `-ExportDebug` change the folder, the name of the executable and the template. `export/` is ignored by git.

What happens: Godot's own export (`<godot> --headless --path . --export-release <preset> <folder>/<name>.exe`) writes the executable and its `.pck`, and copies the native library `godot_il2x.dll` next to the executable, because the `.gdextension` file names it. The script then puts the files of the C# runtime next to the executable. There is no project folder in an exported game, so the native library finds everything next to itself:

- **IL2X:** the game library `godot_il2x_game.dll`. Its presence is what tells the native library to use IL2X: with no `runtime` setting, a game library of IL2X next to it means `il2x`. No settings file is shipped. The folder holds four files, nothing of .NET, and runs on a PC without .NET.
- **.NET:** the loader (`GodotIL2X.Loader.dll` and its `.runtimeconfig.json`), the game's assembly with what it references (the bindings) and its `.deps.json`, and a settings file `godot_il2x.cfg` with `runtime = dotnet` and `dotnet_assembly = <name>.dll`. The .NET 10 runtime must be installed on the PC that runs the game.

A settings file `godot_il2x.cfg` next to the executable wins over what the files say. The settings file of the project (`addons/godot_il2x/godot_il2x.cfg`) is not part of an export: the native library reads the file one folder up only when the `.gdextension` file is there too.

An exported game runs the self-test like the project does:

```text
export/il2x/GodotIL2X.exe --headless --fixed-fps 60 -- --selftest
```

Exporting from Godot's export dialog gives the executable, the `.pck` and the native library only; the files of the runtime are added by the command above. A hook in the dialog comes later.
