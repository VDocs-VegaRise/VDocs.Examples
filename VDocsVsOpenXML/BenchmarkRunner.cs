using System.Diagnostics;

namespace Benchmark;

public record BenchmarkResult(
    string Library,
    int Iteration,
    double TimeMs,
    long ManagedMemoryBytes,
    long AllocatedBytes,
    long FileSizeBytes);

public static class BenchmarkRunner
{
    public static void WarmUp(params IDocumentBuilder[] builders)
    {
       // var tmp = Path.Combine(Path.GetTempPath(), "vdocs_bench_warmup.docx");
        foreach (var builder in builders)
        {
            try
            {
                builder.Build(builder.Name+".docx");
            }
            catch
            {
                // Ignore warm-up failures
            }

        }
    }

    public static List<BenchmarkResult> Run(IDocumentBuilder builder, int iterations)
    {
        var results = new List<BenchmarkResult>();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        for (int i = 0; i < iterations; i++)
        {
            var outputPath = Path.Combine(
                Path.GetTempPath(),
                $"{builder.Name.Replace(" ", "")}_{i}.docx");

            long memBefore = GC.GetTotalMemory(forceFullCollection: true);
            long allocBefore = GC.GetTotalAllocatedBytes(precise: true);

            var sw = Stopwatch.StartNew();
            builder.Build(outputPath);
            sw.Stop();

            long allocAfter = GC.GetTotalAllocatedBytes(precise: true);
            long memAfter = GC.GetTotalMemory(forceFullCollection: true);
            long fileSize = new FileInfo(outputPath).Length;

            long allocated = allocAfter - allocBefore;
            long residual = Math.Max(0, memAfter - memBefore);

            results.Add(new BenchmarkResult(
                Library: builder.Name,
                Iteration: i,
                TimeMs: sw.Elapsed.TotalMilliseconds,
                ManagedMemoryBytes: residual,
                AllocatedBytes: allocated,
                FileSizeBytes: fileSize));

            if (File.Exists(outputPath)) File.Delete(outputPath);

            Console.WriteLine(
                $"  [{builder.Name}] iter {i + 1,2}/{iterations}: " +
                $"{sw.Elapsed.TotalMilliseconds,8:F2} ms | " +
                $"alloc {allocated / 1024.0,8:F1} KB | " +
                $"residual {residual / 1024.0,8:F1} KB | " +
                $"file {fileSize / 1024.0,8:F1} KB");
        }

        return results;
    }

    public static void PrintReport(List<BenchmarkResult> results)
    {
        Console.WriteLine();
        Console.WriteLine("==================================================");
        Console.WriteLine(" RESULTS SUMMARY");
        Console.WriteLine("==================================================");

        foreach (var g in results.GroupBy(r => r.Library))
        {
            var times = g.Select(r => r.TimeMs).OrderBy(x => x).ToArray();
            var allocs = g.Select(r => r.AllocatedBytes).OrderBy(x => x).ToArray();
            var files = g.Select(r => r.FileSizeBytes).OrderBy(x => x).ToArray();

            Console.WriteLine();
            Console.WriteLine(g.Key);
            Console.WriteLine(new string('-', 50));
            Console.WriteLine($"  Iterations              : {times.Length}");
            Console.WriteLine($"  Time  (min / med / max) : {times[0],8:F2} / {times[times.Length / 2],8:F2} / {times[^1],8:F2} ms");
            Console.WriteLine($"  Alloc (min / med / max) : {allocs[0] / 1024.0,8:F1} / {allocs[allocs.Length / 2] / 1024.0,8:F1} / {allocs[^1] / 1024.0,8:F1} KB");
            Console.WriteLine($"  File size (bytes)       : {files[files.Length / 2]:N0}");
        }

        if (results.Select(r => r.Library).Distinct().Count() == 2)
        {
            Console.WriteLine();
            Console.WriteLine("==================================================");
            Console.WriteLine(" VDOCS VS OPENXML (median values)");
            Console.WriteLine("==================================================");

            double vTime = Median(results.Where(r => r.Library == "VDocs").Select(r => r.TimeMs));
            double oTime = Median(results.Where(r => r.Library == "OpenXML SDK").Select(r => r.TimeMs));
            double vAlloc = Median(results.Where(r => r.Library == "VDocs").Select(r => (double)r.AllocatedBytes));
            double oAlloc = Median(results.Where(r => r.Library == "OpenXML SDK").Select(r => (double)r.AllocatedBytes));

            Console.WriteLine($"  Time : VDocs {vTime,8:F2} ms  vs  OpenXML {oTime,8:F2} ms   (=> {oTime / vTime:F2}x)");
            Console.WriteLine($"  Alloc: VDocs {vAlloc / 1024.0,8:F1} KB vs  OpenXML {oAlloc / 1024.0,8:F1} KB   (=> {oAlloc / vAlloc:F2}x)");
        }
    }

    private static double Median(IEnumerable<double> values)
    {
        var arr = values.OrderBy(x => x).ToArray();
        if (arr.Length == 0) return 0;
        return arr.Length % 2 == 1
            ? arr[arr.Length / 2]
            : (arr[arr.Length / 2 - 1] + arr[arr.Length / 2]) / 2.0;
    }
}