namespace Benchmark;

/// <summary>
/// Contract implemented by each library-specific builder.
/// The benchmark harness only depends on this interface.
/// </summary>
public interface IDocumentBuilder
{
    /// <summary>Human-readable name used in reports.</summary>
    string Name { get; }

    /// <summary>Builds the benchmark DOCX at <paramref name="outputPath"/>.</summary>
    void Build(string outputPath);
}