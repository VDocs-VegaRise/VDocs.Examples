using Benchmark;

Console.WriteLine("==================================================");
Console.WriteLine(" VDocs vs OpenXML SDK — DOCX Creation Benchmark");
Console.WriteLine("==================================================");
Console.WriteLine();

const int iterations = 10;

var vdocsBuilder = new VDocsDocumentBuilder();
var openXmlBuilder = new OpenXmlDocumentBuilder();

Console.WriteLine("Warming up...");
BenchmarkRunner.WarmUp(vdocsBuilder, openXmlBuilder);
Console.WriteLine("Warm-up complete.");
Console.WriteLine();

var results = new List<BenchmarkResult>();

Console.WriteLine("Running VDocs benchmark...");
results.AddRange(BenchmarkRunner.Run(vdocsBuilder, iterations));

Console.WriteLine("Running OpenXML SDK benchmark...");
results.AddRange(BenchmarkRunner.Run(openXmlBuilder, iterations));

BenchmarkRunner.PrintReport(results);