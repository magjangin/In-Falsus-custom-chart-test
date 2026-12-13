using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SignatureDumper
{
    public partial class AssemblySignatureDumper
    {
        private void WriteIndividualFiles(string decompileDir, List<TypeSignatureInfo> infos)
        {
            if (_options.CleanDecompileFolder && Directory.Exists(decompileDir))
            {
                Directory.Delete(decompileDir, true);
            }
            Directory.CreateDirectory(decompileDir);

            // 디렉터리별로 이미 쓴 파일명 (대소문자 무시)
            var usedNames = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var info in infos)
            {
                string nsPath = info.Namespace == "<global>" || string.IsNullOrEmpty(info.Namespace) ? "Global" : info.Namespace.Replace('.', Path.DirectorySeparatorChar);
                string targetDir = Path.Combine(decompileDir, nsPath);
                Directory.CreateDirectory(targetDir);

                // Windows 파일 시스템은 대소문자를 구분하지 않는다. 난독화된 타입은 _fA / _FA 처럼
                // 대소문자만 다른 이름이 흔해서, 그냥 쓰면 뒤 타입이 앞 타입을 덮어써 사라진다.
                string baseName = SanitizeFileName(info.RawTypeName ?? info.Name);
                string safeFileName = baseName + ".cs";

                if (!usedNames.TryGetValue(targetDir, out var takenInDir))
                {
                    takenInDir = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (Directory.Exists(targetDir))
                    {
                        foreach (var existing in Directory.GetFiles(targetDir, "*.cs"))
                        {
                            takenInDir.Add(Path.GetFileName(existing));
                        }
                    }
                    usedNames[targetDir] = takenInDir;
                }

                if (!takenInDir.Add(safeFileName))
                {
                    int dup = 2;
                    while (!takenInDir.Add($"{baseName}__{dup}.cs")) dup++;
                    safeFileName = $"{baseName}__{dup}.cs";
                }

                string filePath = Path.Combine(targetDir, safeFileName);

                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    writer.WriteLine("using System;");
                    writer.WriteLine("using System.Collections.Generic;");
                    writer.WriteLine("using UnityEngine;");
                    writer.WriteLine();

                    string nsHeader = info.Namespace == "<global>" || string.IsNullOrEmpty(info.Namespace) ? "Global" : info.Namespace;
                    writer.WriteLine($"namespace {nsHeader}");
                    writer.WriteLine("{");

                    string baseClause = "";
                    var bases = new List<string>();
                    if (!string.IsNullOrEmpty(info.BaseType)) bases.Add(info.BaseType);
                    if (info.Interfaces != null && info.Interfaces.Count > 0) bases.AddRange(info.Interfaces);
                    if (bases.Count > 0) baseClause = $" : {string.Join(", ", bases)}";

                    writer.WriteLine($"    {info.AccessModifiers} {info.Kind} {info.Name}{baseClause}");
                    writer.WriteLine("    {");

                    if (info.Kind == "enum")
                    {
                        foreach (var member in info.EnumMembers)
                        {
                            writer.WriteLine($"        {member},");
                        }
                    }
                    else
                    {
                        if (info.Fields.Count > 0)
                        {
                            writer.WriteLine("        // Fields");
                            foreach (var field in info.Fields) writer.WriteLine($"        {field}");
                            writer.WriteLine();
                        }

                        if (info.Properties.Count > 0)
                        {
                            writer.WriteLine("        // Properties");
                            foreach (var prop in info.Properties) writer.WriteLine($"        {prop}");
                            writer.WriteLine();
                        }

                        if (info.Events.Count > 0)
                        {
                            writer.WriteLine("        // Events");
                            foreach (var ev in info.Events) writer.WriteLine($"        {ev}");
                            writer.WriteLine();
                        }

                        if (info.Constructors.Count > 0)
                        {
                            writer.WriteLine("        // Constructors");
                            foreach (var ctor in info.Constructors) writer.WriteLine($"        {ctor}");
                            writer.WriteLine();
                        }

                        if (info.Methods.Count > 0)
                        {
                            writer.WriteLine("        // Methods");
                            foreach (var method in info.Methods) writer.WriteLine($"        {method}");
                        }
                    }

                    writer.WriteLine("    }");
                    writer.WriteLine("}");
                }
            }
        }

        private string SanitizeFileName(string fileName)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char c in fileName)
            {
                if (invalidChars.Contains(c) || c == '<' || c == '>' || c == ':' || c == '*' || c == '?' || c == '"' || c == '|' || c == '/')
                {
                    sb.Append('_');
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private void WriteCSharpSignatures(string filePath, string asmName, List<TypeSignatureInfo> infos)
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                writer.WriteLine($"// ==========================================================================");
                writer.WriteLine($"// Assembly Signature Dump for: {asmName}");
                writer.WriteLine($"// Generated on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"// Total Types: {infos.Count}");
                writer.WriteLine($"// ==========================================================================\n");

                var groups = infos.GroupBy(i => i.Namespace).OrderBy(g => g.Key);

                foreach (var group in groups)
                {
                    writer.WriteLine($"namespace {group.Key}");
                    writer.WriteLine("{");

                    foreach (var info in group)
                    {
                        string baseClause = "";
                        var bases = new List<string>();
                        if (!string.IsNullOrEmpty(info.BaseType)) bases.Add(info.BaseType);
                        if (info.Interfaces != null && info.Interfaces.Count > 0) bases.AddRange(info.Interfaces);
                        if (bases.Count > 0) baseClause = $" : {string.Join(", ", bases)}";

                        writer.WriteLine($"    {info.AccessModifiers} {info.Kind} {info.Name}{baseClause}");
                        writer.WriteLine("    {");

                        if (info.Kind == "enum")
                        {
                            foreach (var member in info.EnumMembers)
                            {
                                writer.WriteLine($"        {member},");
                            }
                        }
                        else
                        {
                            if (info.Fields.Count > 0)
                            {
                                writer.WriteLine("        // Fields");
                                foreach (var field in info.Fields) writer.WriteLine($"        {field}");
                                writer.WriteLine();
                            }

                            if (info.Properties.Count > 0)
                            {
                                writer.WriteLine("        // Properties");
                                foreach (var prop in info.Properties) writer.WriteLine($"        {prop}");
                                writer.WriteLine();
                            }

                            if (info.Events.Count > 0)
                            {
                                writer.WriteLine("        // Events");
                                foreach (var ev in info.Events) writer.WriteLine($"        {ev}");
                                writer.WriteLine();
                            }

                            if (info.Constructors.Count > 0)
                            {
                                writer.WriteLine("        // Constructors");
                                foreach (var ctor in info.Constructors) writer.WriteLine($"        {ctor}");
                                writer.WriteLine();
                            }

                            if (info.Methods.Count > 0)
                            {
                                writer.WriteLine("        // Methods");
                                foreach (var method in info.Methods) writer.WriteLine($"        {method}");
                            }
                        }

                        writer.WriteLine("    }\n");
                    }

                    writer.WriteLine("}\n");
                }
            }
        }

        private void WriteSummaryText(string filePath, string asmName, List<TypeSignatureInfo> infos)
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                writer.WriteLine("==========================================================================");
                writer.WriteLine($"  ASSEMBLY SIGNATURE DUMP SUMMARY - {asmName}");
                writer.WriteLine("==========================================================================");
                writer.WriteLine($"Generated At    : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"Total Types     : {infos.Count}");
                writer.WriteLine($"Classes         : {infos.Count(i => i.Kind == "class")}");
                writer.WriteLine($"Structs         : {infos.Count(i => i.Kind == "struct")}");
                writer.WriteLine($"Enums           : {infos.Count(i => i.Kind == "enum")}");
                writer.WriteLine($"Interfaces      : {infos.Count(i => i.Kind == "interface")}");
                writer.WriteLine($"Delegates       : {infos.Count(i => i.Kind == "delegate")}");
                writer.WriteLine($"Total Methods   : {infos.Sum(i => i.Methods.Count)}");
                writer.WriteLine($"Total Fields    : {infos.Sum(i => i.Fields.Count)}");
                writer.WriteLine($"Total Properties: {infos.Sum(i => i.Properties.Count)}");
                writer.WriteLine("--------------------------------------------------------------------------\n");

                writer.WriteLine("NAMESPACES SUMMARY:");
                var namespaces = infos.GroupBy(i => i.Namespace).OrderByDescending(g => g.Count());
                foreach (var ns in namespaces)
                {
                    writer.WriteLine($"  - {ns.Key,-40} : {ns.Count()} types");
                }

                writer.WriteLine("\n--------------------------------------------------------------------------");
                writer.WriteLine("ALL DUMPED TYPE NAMES:");
                writer.WriteLine("--------------------------------------------------------------------------");
                foreach (var info in infos)
                {
                    writer.WriteLine($"[{info.Kind.ToUpper(),-9}] {info.FullName}");
                }
            }
        }

        private void WriteJsonMetadata(string filePath, List<TypeSignatureInfo> infos)
        {
            var sb = new StringBuilder();
            sb.AppendLine("[");
            for (int i = 0; i < infos.Count; i++)
            {
                var item = infos[i];
                sb.AppendLine("  {");
                sb.AppendLine($"    \"Namespace\": \"{EscapeJson(item.Namespace)}\",");
                sb.AppendLine($"    \"Name\": \"{EscapeJson(item.Name)}\",");
                sb.AppendLine($"    \"FullName\": \"{EscapeJson(item.FullName)}\",");
                sb.AppendLine($"    \"Kind\": \"{EscapeJson(item.Kind)}\",");
                sb.AppendLine($"    \"AccessModifiers\": \"{EscapeJson(item.AccessModifiers)}\",");
                sb.AppendLine($"    \"BaseType\": {(item.BaseType == null ? "null" : $"\"{EscapeJson(item.BaseType)}\"")},");
                sb.AppendLine($"    \"Interfaces\": [{string.Join(", ", item.Interfaces.Select(x => $"\"{EscapeJson(x)}\""))}],");
                sb.AppendLine($"    \"EnumMembers\": [{string.Join(", ", item.EnumMembers.Select(x => $"\"{EscapeJson(x)}\""))}],");
                sb.AppendLine($"    \"FieldsCount\": {item.Fields.Count},");
                sb.AppendLine($"    \"PropertiesCount\": {item.Properties.Count},");
                sb.AppendLine($"    \"MethodsCount\": {item.Methods.Count}");
                sb.Append("  }");
                if (i < infos.Count - 1) sb.AppendLine(",");
                else sb.AppendLine();
            }
            sb.AppendLine("]");
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        private string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }
    }
}
