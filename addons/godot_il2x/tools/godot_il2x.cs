#:property PublishAot=false
#:property Nullable=enable

// The commands of GodotIL2X for a terminal, the same on Windows, Linux and macOS:
//
//   native    builds the native library of the addon       (native/build.ps1, native/build.sh)
//   publish   builds the game's C# for a runtime, exports  (tools/publish.ps1, tools/publish.sh)
//   test      runs the tests and compares what they print  (tests/run.ps1, tests/run.sh)
//
// The .NET SDK runs this file as it is: "dotnet run --file godot_il2x.cs -- <command> ...".
// The scripts named above do only that. "<command> --help" lists the options. An option may
// be written as -Compiler, --compiler or -compiler.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

try
{
    if (args.Length == 0)
    {
        throw new Problem("Which command? native, publish or test.");
    }
    var options = new Options(args[1..]);
    return args[0] switch
    {
        "native" => Native.Run(options),
        "publish" => Publish.Run(options),
        "test" => Test.Run(options),
        _ => throw new Problem($"There is no command \"{args[0]}\". It is native, publish or test."),
    };
}
catch (Problem problem)
{
    Console.Error.WriteLine(problem.Message);
    return 1;
}

/// <summary>Something the person at the terminal can do something about.</summary>
sealed class Problem(string message) : Exception(message);

/// <summary>The options of a command: names without regard to case and dashes.</summary>
sealed class Options
{
    private readonly string[] _args;
    private readonly HashSet<int> _used = [];

    public Options(string[] args) => _args = args;

    private static string Plain(string name) => name.Replace("-", "").ToLowerInvariant();

    private int Find(string name)
    {
        for (int i = 0; i < _args.Length; i++)
        {
            if (!_used.Contains(i) && _args[i].StartsWith('-') && Plain(_args[i]) == Plain(name))
            {
                _used.Add(i);
                return i;
            }
        }
        return -1;
    }

    public bool Flag(string name) => Find(name) >= 0;

    public string? Value(string name)
    {
        int i = Find(name);
        if (i < 0)
        {
            return null;
        }
        if (i + 1 >= _args.Length)
        {
            throw new Problem($"{_args[i]} needs a value.");
        }
        _used.Add(i + 1);
        return _args[i + 1];
    }

    public string? Choice(string name, params string[] choices)
    {
        string? value = Value(name)?.ToLowerInvariant();
        if (value != null && !choices.Contains(value))
        {
            throw new Problem($"-{name} is one of: {string.Join(", ", choices)}. It was \"{value}\".");
        }
        return value;
    }

    /// <summary>Prints the help when it is asked for, and refuses what no option took.</summary>
    public bool Done(string help)
    {
        if (_args.Any(a => Plain(a) is "help" or "h" or "?" && a.StartsWith('-')))
        {
            Console.WriteLine(help);
            return false;
        }
        for (int i = 0; i < _args.Length; i++)
        {
            if (!_used.Contains(i))
            {
                throw new Problem($"What is \"{_args[i]}\"? -Help lists the options.");
            }
        }
        return true;
    }
}

/// <summary>What the commands share: the folders of the project, the system, running programs.</summary>
static class Shared
{
    private static string ThisFile([CallerFilePath] string path = "") => path;

    public static readonly string AddonDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
    public static readonly string BinDir = Path.Combine(AddonDir, "bin");
    public static readonly string ProjectDir = Path.GetFullPath(Path.Combine(AddonDir, "..", ".."));

    public static readonly bool Windows = OperatingSystem.IsWindows();
    public static readonly bool Mac = OperatingSystem.IsMacOS();

    /// <summary>The compilers IL2X has on this system; the first is the one it gets when none is named.</summary>
    public static readonly string[] Compilers = Windows ? ["msvc", "clang", "llvm"] : Mac ? ["llvm", "clang"] : ["gcc", "clang", "llvm"];

    /// <summary>Whether this computer has an ARM64 processor. Everything is built for the processor of the computer.</summary>
    public static readonly bool Arm64 = RuntimeInformation.OSArchitecture == Architecture.Arm64;

    /// <summary>The file name of a shared library on this system.</summary>
    public static string Library(string name) => Windows ? name + ".dll" : Mac ? "lib" + name + ".dylib" : "lib" + name + ".so";

    public static string? Env(string name)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public static string Program(string? path, string what, string option)
    {
        if (path == null)
        {
            throw new Problem($"The place of {what} is not known. Pass -{option} <path>, or set the environment variable {option.ToUpperInvariant()}.");
        }
        // The program inside an app of macOS.
        if (Mac && path.TrimEnd('/').EndsWith(".app") && Directory.Exists(path))
        {
            string inside = Path.Combine(path, "Contents", "MacOS");
            path = Directory.Exists(inside) ? Directory.GetFiles(inside).FirstOrDefault() ?? path : path;
        }
        if (!File.Exists(path))
        {
            throw new Problem($"{char.ToUpperInvariant(what[0])}{what[1..]} was not found: {path}");
        }
        return Path.GetFullPath(path);
    }

    /// <summary>
    /// The IL2X compiler: what was named (the program, its folder or the folder of IL2X), or
    /// the one on the PATH. The editor has its setting as well: CSharpIl2x.cs.
    /// </summary>
    public static string Il2x(string? named)
    {
        string file = Windows ? "il2x.exe" : "il2x";
        const string Build = "dotnet build IL2X.CLI -c Release";
        string? InFolder(string folder)
        {
            foreach (string place in new[] { "", "Release", Path.Combine("bin", "Release"), Path.Combine("IL2X.CLI", "bin", "Release") }.Select(i => Path.Combine(folder, i)).Where(Directory.Exists))
            {
                string? found = Directory.GetDirectories(place, "net*").Prepend(place).Select(d => Path.Combine(d, file)).Where(File.Exists).MaxBy(File.GetLastWriteTimeUtc);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
        string? program = named == null
            ? (Env("PATH") ?? "").Split(Path.PathSeparator).Where(f => f.Length > 0).Select(f => Path.Combine(f, file)).FirstOrDefault(File.Exists)
            : File.Exists(named) ? named : Directory.Exists(named) ? InFolder(named) : null;
        if (program == null)
        {
            throw new Problem(named != null && File.Exists(Path.Combine(named, "IL2X.CLI", "IL2X.CLI.csproj"))
                ? $"IL2X is not built in {named}. Run this in that folder: {Build}"
                : (named != null ? $"The IL2X compiler was not found at {named}." : "The place of the IL2X compiler is not known.") +
                  $" Pass -IL2X <path>, or set the environment variable IL2X: the path of {file}, or the folder of IL2X.");
        }
        program = Path.GetFullPath(program);
        using Process ask = Start(program, ["help", "publish"], null, null, true, false);
        string help = ask.StandardOutput.ReadToEnd();
        ask.WaitForExit();
        if (!help.Contains("--output-type"))
        {
            throw new Problem($"The IL2X compiler {program} is too old, or is not IL2X: it has no --output-type library. Update it in the folder of IL2X: git pull, then {Build}");
        }
        Console.WriteLine($"IL2X: {program}");
        return program;
    }

    /// <summary>Runs a program with this terminal as its own. Gives its exit code.</summary>
    public static int Run(string program, IEnumerable<string> arguments, string? folder = null, Dictionary<string, string?>? environment = null)
    {
        using Process process = Start(program, arguments, folder, environment, false, false);
        process.WaitForExit();
        return process.ExitCode;
    }

    public static Process Start(string program, IEnumerable<string> arguments, string? folder, Dictionary<string, string?>? environment, bool output, bool errors)
    {
        var start = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = output, RedirectStandardError = errors };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        if (folder != null)
        {
            start.WorkingDirectory = folder;
        }
        if (output)
        {
            start.StandardOutputEncoding = Encoding.UTF8;
        }
        if (errors)
        {
            start.StandardErrorEncoding = Encoding.UTF8;
        }
        // "dotnet run" leaves marks for the program it starts, which another dotnet would take for its own.
        foreach (string name in start.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase) || k is "DOTNET_HOST_PATH" or "DOTNET_LAUNCH_PROFILE").ToArray())
        {
            start.Environment.Remove(name);
        }
        foreach ((string name, string? value) in environment ?? [])
        {
            if (value != null)
            {
                start.Environment[name] = value;
            }
        }
        Console.Out.Flush();
        return Process.Start(start) ?? throw new Problem($"{program} could not be started.");
    }

    /// <summary>
    /// The .NET version the game is made for: what was named, the environment variable
    /// GODOT_IL2X_DOTNET, or the TargetFramework of the game's project. Every build this
    /// command starts gets it through the variable (see GodotIL2X.Game.targets).
    /// </summary>
    public static string DotnetVersion(string? named, string project)
    {
        string? version = named ?? Env("GODOT_IL2X_DOTNET");
        if (version != null)
        {
            if (!int.TryParse(version, out _))
            {
                throw new Problem($"The .NET version is a number such as 10 or 11. It was \"{version}\".");
            }
            Environment.SetEnvironmentVariable("GODOT_IL2X_DOTNET", version);
            return version;
        }
        Match framework = Regex.Match(File.ReadAllText(project), @"<TargetFramework>\s*net(\d+)\.");
        return framework.Success ? framework.Groups[1].Value : "";
    }

    public static void Must(string what, int exitCode)
    {
        if (exitCode != 0)
        {
            throw new Problem($"{what} failed (exit code {exitCode}).");
        }
    }

    /// <summary>
    /// What a build with a C compiler needs in its environment on Linux when the first clang of
    /// the PATH is not the newest one for this processor (see CSharpTargets.FindClang).
    /// </summary>
    public static Dictionary<string, string?> ClangEnvironment()
    {
        var environment = new Dictionary<string, string?>();
        if (Windows || Mac)
        {
            return environment;
        }
        string Ask(string clang, string question)
        {
            using Process ask = Start(clang, [question], null, null, true, false);
            string answer = ask.StandardOutput.ReadToEnd().Trim();
            ask.WaitForExit();
            return answer;
        }
        string own = Arm64 ? "aarch64" : "x86_64";
        string[] all = (Env("PATH") ?? "").Split(':').Where(f => f.Length > 0).Select(f => Path.Combine(f, "clang")).Where(File.Exists).ToArray();
        string? best = all.Where(c => Ask(c, "-dumpmachine").StartsWith(own)).MaxBy(c => int.TryParse(Ask(c, "-dumpversion").Split('.')[0], out int major) ? major : 0);
        if (best != null && best != all[0])
        {
            environment["PATH"] = Path.GetDirectoryName(best) + ":" + Env("PATH");
            environment["IL2X_CLANG"] = Env("IL2X_CLANG") ?? best;
        }
        return environment;
    }

    /// <summary>The folder of Visual Studio's tool vswhere, or null.</summary>
    public static string? VisualStudioInstaller()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer");
        return Windows && File.Exists(Path.Combine(folder, "vswhere.exe")) ? folder : null;
    }
}

static class Native
{
    private const string Help = """
        Builds the native library of GodotIL2X into addons/godot_il2x/bin, for this system.

        It needs a C compiler: Visual Studio with the C++ tools for this processor on
        Windows, cc (GCC or Clang) elsewhere, or the one the environment variable CC names. The static nethost
        library of the .NET 10 SDK is linked in (it finds .NET when a game starts).

          -Godot <path>        The Godot 4.8 editor. Only needed the first time, or with
                               -RedumpApi: its header gdextension_interface.h and its
                               extension_api.json are written to native/godot_api.
                               Default: the environment variable GODOT.
          -RedumpApi           Writes the two files again, after an update of Godot.
          -DotnetRoot <path>   The .NET installation that has the SDK. Default: the one of
                               the dotnet command.
          -DebugSymbols        Without optimization, with debug information.
        """;

    public static int Run(Options options)
    {
        string? godot = options.Value("Godot") ?? Shared.Env("GODOT");
        bool redump = options.Flag("RedumpApi");
        string? dotnetRoot = options.Value("DotnetRoot");
        bool debug = options.Flag("DebugSymbols");
        if (!options.Done(Help))
        {
            return 0;
        }

        string nativeDir = Path.Combine(Shared.AddonDir, "native");
        string apiDir = Path.Combine(nativeDir, "godot_api");
        string objDir = Path.Combine(nativeDir, "obj");
        string header = Path.Combine(apiDir, "gdextension_interface.h");
        string api = Path.Combine(apiDir, "extension_api.json");
        if (redump || !File.Exists(header) || !File.Exists(api))
        {
            string editor = Shared.Program(godot, "the Godot editor", "Godot");
            Directory.CreateDirectory(apiDir);
            Console.WriteLine("Dumping gdextension_interface.h and extension_api.json from Godot");
            foreach (string dump in new[] { "--dump-gdextension-interface", "--dump-extension-api" })
            {
                Shared.Must("Godot " + dump, Shared.Run(editor, ["--headless", dump], apiDir));
            }
            if (!File.Exists(header) || !File.Exists(api))
            {
                throw new Problem($"Godot did not write its header and API description into {apiDir}");
            }
        }

        string nethost = Nethost(dotnetRoot);
        Directory.CreateDirectory(objDir);
        Directory.CreateDirectory(Shared.BinDir);
        string other = Shared.Windows ? "platform_posix.c" : "platform_windows.c";
        string[] sources = Directory.GetFiles(Path.Combine(nativeDir, "src"), "*.c").Where(s => Path.GetFileName(s) != other).Order(StringComparer.Ordinal).ToArray();
        string library = Path.Combine(Shared.BinDir, Shared.Library("godot_il2x"));
        if (Shared.Windows)
        {
            BuildWithVisualStudio(sources, apiDir, nethost, objDir, library, debug);
        }
        else
        {
            BuildWithCc(sources, apiDir, nethost, objDir, library, debug);
        }
        Console.WriteLine($"Built {library}");
        return 0;
    }

    /// <summary>The folder of the .NET 10 SDK with nethost.h, hostfxr.h and the static library.</summary>
    private static string Nethost(string? dotnetRoot)
    {
        // This program runs on the .NET of the dotnet command: <root>/shared/Microsoft.NETCore.App/<version>/.
        string root = dotnetRoot ?? Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", ".."));
        string library = Shared.Windows ? "libnethost.lib" : "libnethost.a";
        string packages = Shared.Env("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        const string Pack = "Microsoft.NETCore.App.Host.";
        string architecture = "-" + RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
        // A distribution of Linux names the pack of its own .NET after itself (fedora.45-x64).
        var found = new List<(Version Version, string Folder)>();
        foreach (string packs in new[] { Path.Combine(root, "packs"), packages })
        {
            foreach (string pack in Directory.Exists(packs) ? Directory.GetDirectories(packs) : [])
            {
                string name = Path.GetFileName(pack);
                if (!name.StartsWith(Pack, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(architecture, StringComparison.OrdinalIgnoreCase) || name.Contains("musl"))
                {
                    continue;
                }
                foreach (string version in Directory.GetDirectories(pack))
                {
                    string folder = Path.Combine(version, "runtimes", name[Pack.Length..], "native");
                    if (Version.TryParse(Path.GetFileName(version).Split('-')[0], out Version? number) && number.Major >= 10 && File.Exists(Path.Combine(folder, library)))
                    {
                        found.Add((number, folder));
                    }
                }
            }
            if (found.Count > 0)
            {
                (Version best, string place) = found.OrderBy(f => f.Version.Major).ThenByDescending(f => f.Version).First();
                Console.WriteLine($"nethost {best} in {place}");
                return place;
            }
        }
        throw new Problem($"The .NET 10 SDK was not found in {root}: there is no packs/{Pack}*{architecture}/10.* with {library}. Install the .NET 10 SDK, or pass -DotnetRoot <folder>.");
    }

    private static void BuildWithVisualStudio(string[] sources, string apiDir, string nethost, string objDir, string library, bool debug)
    {
        string architecture = Shared.Arm64 ? "arm64" : "x64";
        string installer = Shared.VisualStudioInstaller() ?? throw new Problem("vswhere.exe was not found. Install Visual Studio with the C++ desktop workload.");
        using Process ask = Shared.Start(Path.Combine(installer, "vswhere.exe"),
            ["-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools." + (Shared.Arm64 ? "ARM64" : "x86.x64"), "-property", "installationPath"], null, null, true, false);
        string visualStudio = ask.StandardOutput.ReadToEnd().Split('\n')[0].Trim();
        ask.WaitForExit();
        string vcvars = Path.Combine(visualStudio, "VC", "Auxiliary", "Build", "vcvarsall.bat");
        if (visualStudio.Length == 0 || !File.Exists(vcvars))
        {
            throw new Problem($"No Visual Studio with the C++ {architecture} tools was found.");
        }
        var command = new List<string> { "cl", "/nologo", "/TC", "/std:c11", "/utf-8", "/W4", "/MT", "/LD", "/DUNICODE", "/D_UNICODE" };
        command.AddRange(debug ? ["/Od", "/Zi", $"/Fd\"{objDir}\\godot_il2x_compile.pdb\""] : ["/O2", "/DNDEBUG"]);
        command.AddRange([$"/I\"{apiDir}\"", $"/I\"{nethost}\"", $"/Fo\"{objDir}\\\\\"", $"/Fe\"{library}\""]);
        command.AddRange(sources.Select(s => $"\"{s}\""));
        command.AddRange(["/link", "/NOLOGO", $"/IMPLIB:\"{objDir}\\godot_il2x.lib\"", $"\"{nethost}\\libnethost.lib\"", "advapi32.lib"]);
        if (debug)
        {
            command.AddRange(["/DEBUG", $"/PDB:\"{Shared.BinDir}\\godot_il2x.pdb\""]);
        }
        // cl runs inside the environment of vcvarsall.bat, so both go into one batch file.
        // vcvarsall.bat looks for vswhere.exe on the PATH.
        string batch = Path.Combine(objDir, "build.cmd");
        File.WriteAllLines(batch, ["@echo off", "chcp 65001 >nul", $"set \"PATH=%PATH%;{installer}\"", $"call \"{vcvars}\" {architecture} >nul", "if errorlevel 1 exit /b 1", string.Join(' ', command)], new UTF8Encoding(false));
        Console.WriteLine($"Compiling with {visualStudio}");
        Shared.Must("The build of godot_il2x.dll", Shared.Run(batch, []));
    }

    private static void BuildWithCc(string[] sources, string apiDir, string nethost, string objDir, string library, bool debug)
    {
        string compiler = Shared.Env("CC") ?? "cc";
        // Under another name first, then renamed: an editor that is open has the old file loaded.
        string built = Path.Combine(objDir, Path.GetFileName(library));
        var command = new List<string> { "-std=gnu11", "-Wall", "-Wextra", "-fPIC", "-fvisibility=hidden" };
        command.AddRange(debug ? ["-O0", "-g"] : ["-O2", "-DNDEBUG"]);
        command.AddRange(["-I" + apiDir, "-I" + nethost]);
        command.AddRange(sources);
        command.AddRange([Path.Combine(nethost, "libnethost.a"), "-o", built]);
        // nethost is C++ inside.
        command.AddRange(Shared.Mac
            ? ["-dynamiclib", "-install_name", "@rpath/" + Path.GetFileName(library), "-lc++"]
            : ["-shared", "-lstdc++", "-ldl", "-lpthread", "-Wl,--no-undefined", "-Wl,--exclude-libs,ALL"]);
        Console.WriteLine($"Compiling with {compiler}");
        Shared.Must("The build of " + Path.GetFileName(library), Shared.Run(compiler, command));
        File.Move(built, library, true);
    }
}

static class Publish
{
    private static readonly string Help = $"""
        Builds the game's C# for a runtime, and on request exports the game.

          -Runtime <name>      il2x (default): compiled by IL2X to the game library
                               addons/godot_il2x/bin/game/il2x-<compiler>/{Shared.Library("godot_il2x_game")}
                               nativeaot: compiled by .NET's own ahead-of-time compiler to
                               addons/godot_il2x/bin/game/nativeaot/{Shared.Library("godot_il2x_game_aot")}
                               dotnet: the C# projects in Release
                               dotnet-selfcontained: the same with the .NET runtime of this
                               system, to addons/godot_il2x/bin/game/dotnet-selfcontained
          -DotnetVersion <n>   The .NET version the game is made for, 10 or 11. Default: the
                               environment variable GODOT_IL2X_DOTNET, then the
                               TargetFramework of the game's .csproj.
          -Compiler <name>     What builds the game library of IL2X: {string.Join(", ", Shared.Compilers)}. Default: {Shared.Compilers[0]}
          -IL2X <path>         The IL2X compiler, or the folder of IL2X. Default: the environment
                               variable IL2X, then il2x on the PATH.
          -IL2XOptions <text>  More options for "il2x publish", in one text: "--gc boehm"
          -Export <preset>     Exports the game with this export preset of Godot, for the
                               runtime named here whatever the preset says. Godot's export
                               builds the C# itself then, as the Export window does.
          -Godot <path>        The Godot editor that exports. Default: the environment variable GODOT.
          -ExportDir <folder>  Default: export/<runtime> in the project.
          -ExportName <name>   The name of the exported game, without an ending. Default: that of the .csproj.
          -ExportDebug         With Godot's debug template instead of the release one.
          -ProjectDir <folder> The Godot project. Default: the one this addon is in.
        """;

    public static int Run(Options options)
    {
        string runtime = options.Choice("Runtime", "il2x", "nativeaot", "dotnet", "dotnet-selfcontained") ?? "il2x";
        string? dotnetVersion = options.Value("DotnetVersion");
        string compiler = options.Choice("Compiler", Shared.Compilers) ?? Shared.Compilers[0];
        string? il2x = options.Value("IL2X") ?? Shared.Env("IL2X");
        string[] il2xOptions = (options.Value("IL2XOptions") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string? preset = options.Value("Export");
        string? godot = options.Value("Godot") ?? Shared.Env("GODOT");
        string? exportDir = options.Value("ExportDir");
        string? exportName = options.Value("ExportName");
        bool exportDebug = options.Flag("ExportDebug");
        string projectDir = Path.GetFullPath(options.Value("ProjectDir") ?? Shared.ProjectDir);
        if (!options.Done(Help))
        {
            return 0;
        }

        string[] projects = Directory.GetFiles(projectDir, "*.csproj");
        if (projects.Length != 1)
        {
            throw new Problem($"Expected one .csproj in {projectDir}, found {projects.Length}.");
        }
        string project = projects[0];
        dotnetVersion = Shared.DotnetVersion(dotnetVersion, project);
        string name = Path.GetFileNameWithoutExtension(project);
        string workDir = Path.Combine(projectDir, ".godot", "godot_il2x");
        if (runtime == "il2x")
        {
            il2x = Shared.Il2x(il2x);
        }

        // ---- 1. The game's C# for the runtime ----

        if (runtime != "dotnet" || preset != null)
        {
            // The editor runs C# on .NET whatever the game runs on, the export plugin among it.
            Command("dotnet", ["build", project, "-c", "Debug", "--nologo", "-v", "q"]);
        }
        // With -Export Godot's export does the rest itself. It is done here first only for options
        // that the export does not know (-IL2XOptions): the export then finds the library built.
        if (runtime == "il2x" && (preset == null || il2xOptions.Length > 0))
        {
            string output = Path.Combine(workDir, "il2x", compiler);
            // --strict: a place IL2X cannot compile is an error here, not an exception when the game runs.
            Command(il2x!, ["publish", project, "--output-type", "library", "--compiler", compiler, "--strict", "-o", output, .. il2xOptions], Shared.ClangEnvironment());
            string binaries = compiler == "llvm" ? Path.Combine(output, "llvm", "bin") : Path.Combine(output, "c", "bin", compiler);
            SetGameLibrary(binaries, name, "il2x-" + compiler, "godot_il2x_game", dotnetVersion);
        }
        else if (runtime == "nativeaot" && preset == null)
        {
            // The build asks Visual Studio where its linker is. With Visual Studio 2026 that question
            // prints an error unless the folder of Visual Studio's installer is on the PATH, and the
            // build then takes the error for the linker's place.
            var environment = Shared.ClangEnvironment();
            if (Shared.VisualStudioInstaller() is string installer)
            {
                environment["PATH"] = Shared.Env("PATH") + Path.PathSeparator + installer;
            }
            Command("dotnet", ["publish", project, "-c", "Release", "-p:GodotIL2XNativeAot=true", "--nologo", "-v", "q"], environment);
            SetGameLibrary(Path.Combine(workDir, "nativeaot", "publish"), name, "nativeaot", "godot_il2x_game_aot", dotnetVersion);
        }
        else if (runtime == "dotnet" && preset == null)
        {
            Command("dotnet", ["build", project, "-c", "Release", "--nologo", "-v", "q"]);
        }
        else if (runtime == "dotnet-selfcontained" && preset == null)
        {
            Command("dotnet", ["build", project, "-c", "Release", "-p:GodotIL2XSelfContained=true", "--nologo", "-v", "q"]);
        }
        if (preset == null)
        {
            return 0;
        }

        // ---- 2. Godot's export, which builds the C# for the runtime and adds its files ----

        string editor = Shared.Program(godot, "the Godot editor", "Godot");
        exportDir = Path.GetFullPath(exportDir ?? Path.Combine(projectDir, "export", runtime));
        Directory.CreateDirectory(exportDir);
        string game = Path.Combine(exportDir, (exportName ?? name) + (Shared.Windows ? ".exe" : Shared.Mac ? ".app" : Shared.Arm64 ? ".arm64" : ".x86_64"));
        // What this command was asked for wins over the options of the preset.
        var wanted = new Dictionary<string, string?> { ["GODOT_IL2X_RUNTIME"] = runtime };
        if (runtime == "il2x")
        {
            wanted["GODOT_IL2X_COMPILER"] = compiler;
            wanted["IL2X"] = il2x;
        }
        string[] arguments = ["--headless", "--path", projectDir, exportDebug ? "--export-debug" : "--export-release", preset, game];
        Console.WriteLine($"{editor} {string.Join(' ', arguments)}");
        int exitCode = Shared.Run(editor, arguments, null, wanted);
        if (exitCode != 0)
        {
            throw new Problem($"Godot's export failed (exit code {exitCode}). The errors are above.");
        }
        if (!File.Exists(game) && !Directory.Exists(game))
        {
            throw new Problem($"Godot did not write {game}. Is \"{preset}\" the name of an export preset, and are the export templates installed?");
        }
        string native = Shared.Library("godot_il2x");
        string[] files = Directory.GetFiles(Shared.Mac ? game : exportDir, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
        if (!files.Any(f => Path.GetFileName(f) == native))
        {
            throw new Problem($"Godot did not copy the native library {native} into the exported game. Build it first: addons/godot_il2x/native/build{(Shared.Windows ? ".ps1" : ".sh")}");
        }
        Console.WriteLine($"Exported for the runtime {runtime}: {exportDir}");
        // The .NET of a self-contained game is some two hundred files in a folder of their own.
        string runtimeFolder = Path.DirectorySeparatorChar + "dotnet" + Path.DirectorySeparatorChar;
        string[] ofDotnet = files.Where(f => f[exportDir.Length..].Contains(runtimeFolder)).ToArray();
        foreach (string file in files.Except(ofDotnet))
        {
            Console.WriteLine($"  {new FileInfo(file).Length,12:N0}  {Path.GetRelativePath(exportDir, file)}");
        }
        if (ofDotnet.Length > 0)
        {
            Console.WriteLine($"  {ofDotnet.Sum(f => new FileInfo(f).Length),12:N0}  {Path.GetRelativePath(exportDir, Path.GetDirectoryName(ofDotnet[0])!)} ({ofDotnet.Length} files: the game's assemblies and .NET)");
        }
        return 0;
    }

    private static void Command(string program, string[] arguments, Dictionary<string, string?>? environment = null)
    {
        Console.WriteLine($"{program} {string.Join(' ', arguments)}");
        Shared.Must($"{Path.GetFileNameWithoutExtension(program)} {arguments[0]}", Shared.Run(program, arguments, null, environment));
    }

    /// <summary>
    /// Puts a game library where the native library of the addon looks for it in a project:
    /// a folder for each target, so that every target stays built while another one is used.
    /// </summary>
    private static void SetGameLibrary(string binaries, string name, string target, string file, string dotnetVersion)
    {
        string[] names = [Shared.Library(name), name + Path.GetExtension(Shared.Library(name))];
        string built = names.Select(n => Path.Combine(binaries, n)).FirstOrDefault(File.Exists)
            ?? throw new Problem($"The publish did not write the game library: {Path.Combine(binaries, names[0])}");
        string folder = Path.Combine(Shared.BinDir, "game", target);
        Directory.CreateDirectory(folder);
        string library = Path.Combine(folder, Shared.Library(file));
        File.Copy(built, library, true);
        // The note about what the library was made of. The editor's build writes its own when it
        // finds the library newer than every source file, and made for the same .NET version.
        File.WriteAllText(Path.Combine(folder, "built.txt"), "terminal net" + dotnetVersion);
        File.SetLastWriteTimeUtc(library, DateTime.UtcNow);
        Console.WriteLine($"Game library: {library} ({new FileInfo(library).Length} bytes)");
    }
}

static class Test
{
    private static readonly string Help = $"""
        Runs the self-test and compares what it prints with tests/expected.txt.

        It runs the project (with -Godot) or an exported game (with -Exe), headless and at a
        fixed 60 frames per second. The lines that start with PASS, FAIL or SELFTEST must be
        exactly those of the file, and the exit code must be 0.

          -Godot <path>    The Godot editor (on Windows the console executable). Default:
                           the environment variable GODOT.
          -Exe <path>      An exported game to run instead of the project.
          -Runtime <name>  dotnet, dotnet-selfcontained, nativeaot or il2x. Default: what the project's settings say.
          -Compiler <name> With il2x in the project, the game library that runs: {string.Join(", ", Shared.Compilers)}.
          -DotnetVersion <n>  The .NET version the builds of the editor, the reload and the play
                           test are for (10, 11). Default: that of the game's .csproj. The
                           self-test runs what was built, whatever it is for.
          -Update          Writes the lines of this run to the file instead of comparing.

        Other runs, one at a time:
          -Editor          The editor test (tests/editor/editor_test.gd): what the editor does
                           with C# classes. With -Runtime the editor itself runs on that runtime.
          -Reload          The reload test (tests/editor/reload_test.gd): the editor builds, and
                           loads the C# code again and again. -Runtime is that of the game.
          -Play            The play test (tests/editor/play_test.gd): Play from one open editor,
                           on every target. It needs IL2X: the path that is set in the
                               editor, or the environment variable IL2X.
          -Stress          The long run (tests/stress/): thousands of nodes made and freed. It
                           fails also when Godot reports something left behind.
        """;

    public static int Run(Options options)
    {
        string? godot = options.Value("Godot") ?? Shared.Env("GODOT");
        string? exe = options.Value("Exe");
        string? runtime = options.Choice("Runtime", "dotnet", "dotnet-selfcontained", "nativeaot", "il2x");
        string? dotnetVersion = options.Value("DotnetVersion");
        string? compiler = options.Choice("Compiler", Shared.Compilers);
        bool update = options.Flag("Update");
        string[] kinds = new[] { "Editor", "Reload", "Play", "Stress" }.Where(options.Flag).ToArray();
        if (!options.Done(Help))
        {
            return 0;
        }
        if (kinds.Length > 1)
        {
            throw new Problem("-Editor, -Reload, -Play and -Stress are different runs.");
        }
        string kind = kinds.FirstOrDefault() ?? "Self";
        bool editorRun = kind is "Editor" or "Reload" or "Play";
        if (editorRun && exe != null)
        {
            throw new Problem($"-{kind} runs the Godot editor, not an exported game.");
        }

        string tests = Path.Combine(Shared.ProjectDir, "tests");
        string program = exe != null ? Shared.Program(exe, "the exported game", "Exe") : Shared.Program(godot, "the Godot editor", "Godot");
        string[] project = exe != null ? [] : ["--path", Shared.ProjectDir];
        string title = kind == "Self" ? "SELFTEST" : kind.ToUpperInvariant() + (kind == "Stress" ? "" : "TEST");
        string script = kind.ToLowerInvariant();
        string[] arguments = editorRun
            ? ["--headless", "--editor", .. project, "--script", $"res://tests/editor/{script}_test.gd"]
            : kind == "Stress"
            // --stress makes the main scene start the long run; --verbose makes Godot name what is
            // left at the end; --quit-after ends a run in which the scene could not start.
            ? ["--headless", "--verbose", "--quit-after", "6000", .. project, "--", "--stress"]
            : ["--headless", .. project, "--fixed-fps", "60", "--", "--selftest"];

        var environment = new Dictionary<string, string?> { ["GODOT_IL2X_RUNTIME"] = runtime, ["GODOT_IL2X_COMPILER"] = compiler, ["GODOT_IL2X_DOTNET"] = dotnetVersion };
        if (kind == "Editor")
        {
            // The editor test checks the runtime itself, so the editor runs on it.
            environment["GODOT_IL2X_EDITOR_RUNTIME"] = runtime;
        }

        // Godot's errors go to the terminal as they are. The long run reads them, too: Godot
        // reports there what was left behind.
        bool stress = kind == "Stress";
        var output = new List<string>();
        // An exported game starts in its own folder: Godot takes a project of the folder it is
        // started in before the game's own pack, and that would be this project.
        string? folder = exe != null ? Path.GetDirectoryName(program) : null;
        using Process process = Shared.Start(program, arguments, folder, environment, true, stress);
        void Take(object sender, DataReceivedEventArgs line)
        {
            if (line.Data != null)
            {
                lock (output)
                {
                    output.Add(line.Data);
                }
            }
        }
        process.OutputDataReceived += Take;
        process.ErrorDataReceived += Take;
        process.BeginOutputReadLine();
        if (stress)
        {
            process.BeginErrorReadLine();
        }
        process.WaitForExit();
        int exitCode = process.ExitCode;

        Console.WriteLine(output.FirstOrDefault(l => l.StartsWith("GodotIL2X:")));
        bool ok = stress ? CheckStress(output) : Compare(output, title, Expected(tests, kind), update);
        if (exitCode != 0)
        {
            ok = false;
            Console.WriteLine($"The exit code is {exitCode}, not 0.");
        }
        Console.WriteLine(ok ? $"{title} OK" : $"{title} FAILED");
        return ok ? 0 : 1;
    }

    /// <summary>The file with the expected lines. The play test has one for each system, because the menu has other targets.</summary>
    private static string Expected(string tests, string kind) => kind switch
    {
        "Self" => Path.Combine(tests, "expected.txt"),
        "Editor" => Path.Combine(tests, "editor", "expected.txt"),
        "Play" => Path.Combine(tests, "editor", Shared.Windows ? "play_expected.txt" : Shared.Mac ? "play_expected_macos.txt" : "play_expected_linux.txt"),
        _ => Path.Combine(tests, "editor", kind.ToLowerInvariant() + "_expected.txt"),
    };

    private static bool CheckStress(List<string> output)
    {
        foreach (string line in output.Where(l => Regex.IsMatch(l, "^(STRESS |PASS |FAIL )")))
        {
            Console.WriteLine(line);
        }
        string[] left = output.Where(l => Regex.IsMatch(l, "leaked at exit|still in use at exit|Leaked instance|RID allocations? of type|were leaked")).ToArray();
        foreach (string line in left)
        {
            Console.WriteLine("Left behind: " + line);
        }
        return left.Length == 0 && !output.Any(l => l.StartsWith("FAIL ")) && output.Any(l => l.StartsWith("STRESS passed="));
    }

    private static bool Compare(List<string> output, string title, string path, bool update)
    {
        string[] actual = output.Where(l => Regex.IsMatch(l, $"^(PASS |FAIL |{title} )")).ToArray();
        if (update)
        {
            File.WriteAllText(path, string.Join('\n', actual) + "\n", new UTF8Encoding(false));
            Console.WriteLine($"Wrote {actual.Length} lines to {path}. Look at the diff before committing.");
            return true;
        }
        foreach (string line in actual.Where(l => l.StartsWith("FAIL ")))
        {
            Console.WriteLine(line);
        }
        Console.WriteLine(actual.LastOrDefault());
        string[] expected = File.Exists(path) ? File.ReadAllLines(path) : [];
        if (expected.SequenceEqual(actual, StringComparer.Ordinal))
        {
            Console.WriteLine($"{actual.Length} lines, as expected.");
            return true;
        }
        Console.WriteLine($"The output differs from {path} ('<=' is expected, '=>' is this run):");
        string[] missing = expected.Except(actual).ToArray();
        string[] more = actual.Except(expected).ToArray();
        foreach (string line in missing)
        {
            Console.WriteLine("  <= " + line);
        }
        foreach (string line in more)
        {
            Console.WriteLine("  => " + line);
        }
        if (missing.Length == 0 && more.Length == 0)
        {
            int at = 0;
            while (at < expected.Length && at < actual.Length && expected[at] == actual[at])
            {
                at++;
            }
            Console.WriteLine($"  The same lines in another order or number, from line {at + 1} on: {(at < actual.Length ? actual[at] : "(end)")}");
        }
        return false;
    }
}
