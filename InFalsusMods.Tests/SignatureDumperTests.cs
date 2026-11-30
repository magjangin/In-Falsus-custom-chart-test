using System;
using System.IO;
using SignatureDumper;
using Xunit;

namespace InFalsusMods.Tests
{
    public class SignatureDumperTests
    {
        public static class SampleStaticHolder
        {
            public static int StaticCount { get; set; }
            public static string ReadOnlyStatic => "ok";
        }

        [Fact]
        public void Dump_StaticProperties_EmitStaticModifier()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "SigDumpTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                var options = new SignatureDumperOptions
                {
                    TargetAssemblyPath = typeof(SignatureDumperTests).Assembly.Location,
                    OutputDirectory = tempDir,
                    DecompileFolderName = "Out",
                    CleanDecompileFolder = true,
                    DumpIndividualFiles = true
                };

                new AssemblySignatureDumper(options).Dump();

                string file = Path.Combine(tempDir, "Out", "InFalsusMods", "Tests", "SampleStaticHolder.cs");
                Assert.True(File.Exists(file), $"Expected dumped file at {file}");

                string content = File.ReadAllText(file);
                Assert.Contains("public static int StaticCount { get; set; }", content);
                Assert.Contains("public static string ReadOnlyStatic { get; }", content);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void Dump_RepeatedCalls_DoNotOverwriteCrossAssemblyCollisionsOrLeakResolve()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "SigDumpCross_" + Guid.NewGuid().ToString("N"));
            try
            {
                string asmDir = Path.Combine(tempDir, "asms");
                Directory.CreateDirectory(asmDir);

                // Build two minimal real DLLs on disk using Roslyn? No, just verify collision with existing file on disk
                // when CleanDecompileFolder = false, plus multiple Dump() iterations.
                string outDir = Path.Combine(tempDir, "Out");
                string nsDir = Path.Combine(outDir, "InFalsusMods", "Tests");
                Directory.CreateDirectory(nsDir);

                // Simulate an earlier assembly having written a case-colliding file in the same directory
                string preExisting = Path.Combine(nsDir, "SampleStaticHolder.cs");
                File.WriteAllText(preExisting, "// from assembly A\n");

                var options = new SignatureDumperOptions
                {
                    TargetAssemblyPath = typeof(SignatureDumperTests).Assembly.Location,
                    OutputDirectory = tempDir,
                    DecompileFolderName = "Out",
                    CleanDecompileFolder = false,
                    DumpIndividualFiles = true
                };

                new AssemblySignatureDumper(options).Dump();
                new AssemblySignatureDumper(options).Dump();

                Assert.Equal("// from assembly A\n", File.ReadAllText(preExisting));
                Assert.True(File.Exists(Path.Combine(nsDir, "SampleStaticHolder__2.cs")));
                Assert.True(File.Exists(Path.Combine(nsDir, "SampleStaticHolder__3.cs")));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
