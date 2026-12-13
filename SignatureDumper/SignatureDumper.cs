using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SignatureDumper
{
    public class TypeSignatureInfo
    {
        public string Namespace { get; set; }
        public string Name { get; set; }
        public string RawTypeName { get; set; }
        public string FullName { get; set; }
        public string Kind { get; set; } // class, struct, interface, enum, delegate
        public string AccessModifiers { get; set; }
        public string BaseType { get; set; }
        public List<string> Interfaces { get; set; } = new List<string>();
        public List<string> EnumMembers { get; set; } = new List<string>();
        public List<string> Fields { get; set; } = new List<string>();
        public List<string> Properties { get; set; } = new List<string>();
        public List<string> Events { get; set; } = new List<string>();
        public List<string> Constructors { get; set; } = new List<string>();
        public List<string> Methods { get; set; } = new List<string>();
    }

    public class SignatureDumperOptions
    {
        public string GameDirectory { get; set; } = @"H:\steam\steamapps\common\In Falsus";
        public string TargetAssemblyPath { get; set; }
        public string OutputDirectory { get; set; } = AppDomain.CurrentDomain.BaseDirectory;
        public bool DumpCSharpSignatures { get; set; } = false;
        public bool DumpJsonMetadata { get; set; } = false;
        public bool DumpSummaryText { get; set; } = false;
        public bool DumpIndividualFiles { get; set; } = true;
        public string DecompileFolderName { get; set; } = "Decompiled";
        // false로 두면 이전 어셈블리의 덤프 결과를 지우지 않고 같은 Decompiled 트리에 이어서 쓴다.
        public bool CleanDecompileFolder { get; set; } = true;
    }

    public partial class AssemblySignatureDumper
    {
        private readonly SignatureDumperOptions _options;

        public AssemblySignatureDumper(SignatureDumperOptions options)
        {
            _options = options ?? new SignatureDumperOptions();
        }

        public void Dump()
        {
            string assemblyPath = _options.TargetAssemblyPath;

            if (string.IsNullOrEmpty(assemblyPath))
            {
                // Il2Cpp: MelonLoader\Il2CppAssemblies, Mono: <Game>_Data\Managed
                var defaultPaths = new List<string>
                {
                    Path.Combine(_options.GameDirectory, "MelonLoader", "Il2CppAssemblies", "Assembly-CSharp.dll")
                };

                if (Directory.Exists(_options.GameDirectory))
                {
                    foreach (var dataDir in Directory.GetDirectories(_options.GameDirectory, "*_Data"))
                    {
                        defaultPaths.Add(Path.Combine(dataDir, "Managed", "Assembly-CSharp.dll"));
                    }
                }

                assemblyPath = defaultPaths.FirstOrDefault(File.Exists);

                if (assemblyPath == null)
                {
                    throw new FileNotFoundException(
                        "Assembly-CSharp.dll not found in default paths: " + string.Join(" | ", defaultPaths));
                }
            }

            Console.WriteLine($"[SignatureDumper] Target Assembly: {assemblyPath}");
            string searchDir = Path.GetDirectoryName(assemblyPath);

            var assemblyCache = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

            ResolveEventHandler resolveHandler = (sender, args) =>
            {
                try
                {
                    var reqName = new AssemblyName(args.Name).Name;
                    var asmName = reqName + ".dll";

                    if (assemblyCache.TryGetValue(reqName, out var cached)) return cached;

                    var candidatePaths = new List<string>
                    {
                        Path.Combine(searchDir, asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "Il2CppAssemblies", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "net6", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "net472", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "net35", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "Dependencies", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "Dependencies", "Il2CppAssemblyGenerator", "Cpp2IL", "cpp2il_out", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "Dependencies", "Il2CppAssemblyGenerator", asmName),
                        Path.Combine(_options.GameDirectory, "MelonLoader", "Managed", asmName)
                    };

                    if (Directory.Exists(_options.GameDirectory))
                    {
                        foreach (var dataDir in Directory.GetDirectories(_options.GameDirectory, "*_Data"))
                        {
                            candidatePaths.Add(Path.Combine(dataDir, "Managed", asmName));
                        }
                    }

                    foreach (var path in candidatePaths)
                    {
                        if (File.Exists(path))
                        {
                            var loaded = Assembly.LoadFrom(path);
                            assemblyCache[reqName] = loaded;
                            return loaded;
                        }
                    }
                }
                catch { }
                return null;
            };

            AppDomain.CurrentDomain.AssemblyResolve += resolveHandler;
            try
            {
                Assembly asm = Assembly.LoadFrom(assemblyPath);
                Type[] types;

                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                    Console.WriteLine($"[SignatureDumper] Warning: Loaded {types.Length} types with some unresolved dependencies.");
                }

                Console.WriteLine($"[SignatureDumper] Analyzing {types.Length} types...");

                List<TypeSignatureInfo> infos = new List<TypeSignatureInfo>();

                var orderedTypes = types.OrderBy(t => {
                    try { return t.Namespace ?? ""; } catch { return ""; }
                }).ThenBy(t => {
                    try { return t.Name ?? ""; } catch { return ""; }
                });

                foreach (var type in orderedTypes)
                {
                    try
                    {
                        infos.Add(AnalyzeType(type));
                    }
                    catch (Exception ex)
                    {
                        string name = "<unknown>";
                        try { name = type.FullName ?? type.Name; } catch { }
                        Console.WriteLine($"[SignatureDumper] Error analyzing type '{name}': {ex.Message}");
                    }
                }

                Directory.CreateDirectory(_options.OutputDirectory);
                string asmBaseName = Path.GetFileNameWithoutExtension(assemblyPath);

                if (_options.DumpCSharpSignatures)
                {
                    string csPath = Path.Combine(_options.OutputDirectory, $"{asmBaseName}_Signatures.cs");
                    WriteCSharpSignatures(csPath, asmBaseName, infos);
                    Console.WriteLine($"[SignatureDumper] Dumped single C# signature file to: {csPath}");
                }

                if (_options.DumpIndividualFiles)
                {
                    string decompileDir = Path.Combine(_options.OutputDirectory, _options.DecompileFolderName);
                    WriteIndividualFiles(decompileDir, infos);
                    Console.WriteLine($"[SignatureDumper] Generated {infos.Count} individual C# files in folder: {decompileDir}");
                }

                if (_options.DumpSummaryText)
                {
                    string summaryPath = Path.Combine(_options.OutputDirectory, $"{asmBaseName}_Summary.txt");
                    WriteSummaryText(summaryPath, asmBaseName, infos);
                    Console.WriteLine($"[SignatureDumper] Dumped Summary to: {summaryPath}");
                }

                if (_options.DumpJsonMetadata)
                {
                    string jsonPath = Path.Combine(_options.OutputDirectory, $"{asmBaseName}_Signatures.json");
                    WriteJsonMetadata(jsonPath, infos);
                    Console.WriteLine($"[SignatureDumper] Dumped JSON metadata to: {jsonPath}");
                }
            }
            finally
            {
                AppDomain.CurrentDomain.AssemblyResolve -= resolveHandler;
            }
        }
    }
}
