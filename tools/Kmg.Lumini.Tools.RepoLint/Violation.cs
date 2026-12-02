namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>One rule broken at one place. Printed as "&lt;rule&gt;: &lt;path&gt;[:line] - &lt;message&gt;".</summary>
internal sealed record Violation(string Rule, string Path, int? Line, string Message)
{
    public override string ToString() =>
        Line is null ? $"{Rule}: {Path} - {Message}" : $"{Rule}: {Path}:{Line} - {Message}";
}
