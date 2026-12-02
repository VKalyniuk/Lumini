using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The stage module's graph (spec Q-041, rules 1-5), read from the embedded source text of the
// entry (lab-stage.js), core (lab-stage/core.js) and the kind modules (lab-stage/kinds/*.js): every
// StageLayout kind has exactly one kind module, registered by the entry, and every import is
// relative, core importing no kind and a kind importing only core.
public partial class StageModulesTests
{
    private const string Prefix = "Quant.Web.js/";
    private const string Entry = "lab-stage.js";
    private const string Core = "lab-stage/core.js";
    private const string KindsFolder = "lab-stage/kinds/";

    // The stage modules by their path under wwwroot/js.
    private static readonly IReadOnlyDictionary<string, string> Modules = LoadModules();

    private static IReadOnlyDictionary<string, string> KindModules =>
        Modules.Where(module => module.Key.StartsWith(KindsFolder, StringComparison.Ordinal))
            .ToDictionary(module => module.Key, module => module.Value, StringComparer.Ordinal);

    [Fact]
    public void StageModules_EveryStageLayoutKind_HasExactlyOneRegisteredKindModule()
    {
        var layoutKinds = typeof(StageLayout).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(int)
                && field.Name.StartsWith("Kind", StringComparison.Ordinal) && field.Name != nameof(StageLayout.KindIndex))
            .ToDictionary(field => field.Name, field => (int)field.GetRawConstantValue()!, StringComparer.Ordinal);
        var coreKinds = CoreKind().Matches(Modules[Core])
            .ToDictionary(match => match.Groups["name"].Value, match => int.Parse(match.Groups["value"].Value), StringComparer.Ordinal);
        var entry = Modules[Entry];
        KindModules.ShouldNotBeEmpty();

        var registered = new List<string>();
        foreach (var (path, source) in KindModules)
        {
            var kinds = KindsLiteral().Match(source);
            kinds.Success.ShouldBeTrue($"{path} has no kinds literal in its default export");
            foreach (var name in kinds.Groups["names"].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                layoutKinds.ShouldContainKey(name, $"{path}: {name} is no StageLayout kind");
                coreKinds.ShouldContainKey(name, $"{path}: {name} is no Kind constant of core.js");
                coreKinds[name].ShouldBe(layoutKinds[name], $"core.js {name}");
                registered.Add(name);
            }

            // The entry imports this kind module and registers it, once each.
            var file = path[KindsFolder.Length..];
            var imports = Regex.Matches(entry, $"""^import (?<local>\w+) from "\./lab-stage/kinds/{Regex.Escape(file)}";""", RegexOptions.Multiline);
            imports.Count.ShouldBe(1, $"the entry does not import {path} exactly once");
            Regex.Matches(entry, $@"^registerKind\({imports[0].Groups["local"].Value}\);", RegexOptions.Multiline)
                .Count.ShouldBe(1, $"the entry does not register {path} exactly once");
        }

        registered.ShouldBeUnique();
        registered.ShouldBe(layoutKinds.Keys, ignoreOrder: true);
    }

    [Fact]
    public void StageModules_Imports_AreRelativeAndCoreImportsNoKind()
    {
        foreach (var (path, source) in Modules)
        {
            foreach (var specifier in Specifiers(source))
            {
                (specifier.StartsWith("./", StringComparison.Ordinal) || specifier.StartsWith("../", StringComparison.Ordinal))
                    .ShouldBeTrue($"{path} imports '{specifier}', not a relative specifier");
            }
        }

        Specifiers(Modules[Core]).ShouldNotContain(specifier => specifier.Contains("kinds/", StringComparison.Ordinal));
        foreach (var (path, source) in KindModules)
        {
            Specifiers(source).ShouldAllBe(specifier => specifier == "../core.js", $"{path} imports more than core.js");
        }
    }

    // Every module specifier of a module: static imports, re-exports and dynamic import().
    private static IEnumerable<string> Specifiers(string source) =>
        StaticSpecifier().Matches(source).Concat(DynamicSpecifier().Matches(source))
            .Select(match => match.Groups["specifier"].Value);

    private static Dictionary<string, string> LoadModules()
    {
        var assembly = typeof(StageModulesTests).Assembly;
        var modules = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            modules[name[Prefix.Length..].Replace('\\', '/')] = reader.ReadToEnd();
        }

        modules.ShouldContainKey(Entry);
        modules.ShouldContainKey(Core);
        return modules;
    }

    [GeneratedRegex("""^export const (?<name>Kind\w+) = (?<value>\d+);""", RegexOptions.Multiline)]
    private static partial Regex CoreKind();

    [GeneratedRegex("""^export default \{\s*kinds: \[(?<names>[^\]]*)\]""", RegexOptions.Multiline)]
    private static partial Regex KindsLiteral();

    [GeneratedRegex("""^(?:import|export)\b[^;]*?\bfrom\s+"(?<specifier>[^"]+)"|^import\s+"(?<specifier>[^"]+)";""", RegexOptions.Multiline)]
    private static partial Regex StaticSpecifier();

    [GeneratedRegex("""\bimport\s*\(\s*["'`](?<specifier>[^"'`]+)""")]
    private static partial Regex DynamicSpecifier();
}
