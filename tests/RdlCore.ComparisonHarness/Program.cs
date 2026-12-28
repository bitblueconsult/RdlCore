using RdlCore.ComparisonHarness;

string command = args.Length == 0 ? "render" : args[0];
string root = null;
string fixtureFilter = null;
for (int i = 1; i < args.Length; i++)
{
    if (args[i] == "--root" && i + 1 < args.Length)
    {
        root = args[++i];
    }
    else if (args[i] == "--fixture" && i + 1 < args.Length)
    {
        fixtureFilter = args[++i];
    }
}
root ??= Path.Combine(Environment.CurrentDirectory, "artifacts", "2.1.0-comparison");
root = Path.GetFullPath(root);
string fixturesDir = Path.Combine(AppContext.BaseDirectory, "Fixtures");
if (!Directory.Exists(fixturesDir))
{
    fixturesDir = Path.Combine(Environment.CurrentDirectory, "tests", "RdlCore.ComparisonHarness", "Fixtures");
}

switch (command)
{
    case "prepare":
        Renderer.Prepare(root, fixturesDir);
        Console.WriteLine($"Prepared {root}");
        break;
    case "render":
        Renderer.RenderAll(root, fixturesDir, fixtureFilter);
        break;
    case "compare":
        var report = Comparison.CompareAll(root);
        Environment.ExitCode = report.UnexpectedCount == 0 ? 0 : 1;
        break;
    case "all":
        Renderer.RenderAll(root, fixturesDir, fixtureFilter);
        var allReport = Comparison.CompareAll(root);
        Environment.ExitCode = allReport.UnexpectedCount == 0 ? 0 : 1;
        break;
    default:
        Console.Error.WriteLine("Usage: RdlCore.ComparisonHarness [render|compare|prepare|all] [--root <path>]");
        Environment.ExitCode = 2;
        break;
}
