using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Deployment;

// Spec LG-006, rules 13 and 14. The LeadGen BFF gets the same identity, session connection and
// service discovery locally (the AppHost) and deployed (the dev values), and Access admits it as
// a service in both. The ingress declares the TLS inputs the pilot gate needs, and the gate is
// documented; whether a certificate is trusted or a controller deadline is long enough is a
// deployment fact these files cannot prove, and nothing here claims to.
public class DeploymentConfigurationTests
{
    private const string ApplicationId = "a2000000-0000-0000-0000-000000000003";

    [Fact]
    public void DeploymentConfiguration_LeadGen_UsesDeclaredIdentityConnectionsAndDiscovery()
    {
        // The application this BFF serves, in the BFF's own settings.
        using var settings = JsonDocument.Parse(RepositoryFile.Read("src/LeadGen/Kmg.Lumini.LeadGen.Bff/appsettings.json"));
        settings.RootElement.GetProperty("Bff").GetProperty("ApplicationId").GetString().ShouldBe(ApplicationId);

        // Local: the AppHost wires the session database, Access and LeadGenSearch, waits as the
        // Platform BFF does, and sets the same identity.
        var appHost = RepositoryFile.Read("src/Host/Kmg.Lumini.AppHost/AppHost.cs");
        var leadGenBff = RepositoryFile.Statement(appHost, "builder.AddProject<Projects.Kmg_Lumini_LeadGen_Bff>(\"leadgenbff\")");

        leadGenBff.ShouldContain(".WithReference(accessApi)");
        leadGenBff.ShouldContain(".WaitFor(accessApi)");
        leadGenBff.ShouldContain(".WithReference(leadGenSearchApi)");
        leadGenBff.ShouldContain(".WithReference(bffDb)");
        leadGenBff.ShouldContain($".WithEnvironment(\"Bff__ApplicationId\", \"{ApplicationId}\")");
        leadGenBff.ShouldContain(".WithEnvironment(\"CallerToken__Issuer\", callerTokenIssuer)");
        leadGenBff.ShouldContain(".WithEnvironment(\"CallerToken__SigningKey\", callerTokenKey)");
        leadGenBff.ShouldContain(".WithEnvironment(\"CallerToken__ServiceName\", \"leadgen\")");
        leadGenBff.ShouldNotContain("Places");
        appHost.ShouldContain("leadGenBff.WaitFor(bffDb);");

        var accessApi = RepositoryFile.Statement(appHost, "builder.AddProject<Projects.Kmg_Lumini_Access_Api>(\"accessapi\")");
        accessApi.ShouldContain("\"lumini:platform\")");
        accessApi.ShouldContain("\"lumini:leadgen\")");

        // Deployed: the same identity and connection, and each cluster's discovery name mapped
        // to its k8s Service.
        var values = FlatYaml.Parse(RepositoryFile.Read("deploy/values/leadgen-dev.yaml"));

        values["env.CallerToken__ServiceName"].ShouldBe("leadgen");
        values["env.Services__accessapi__http__0"].ShouldBe("access:80");
        values["env.Services__leadgensearchapi__http__0"].ShouldBe("leadgensearch:80");
        FlatYaml.Sequence(values, "envFromSecrets").ShouldBe(["bff-db", "caller-token"]);

        foreach (var cluster in settings.RootElement.GetProperty("ReverseProxy").GetProperty("Clusters").EnumerateObject())
        {
            foreach (var destination in cluster.Value.GetProperty("Destinations").EnumerateObject())
            {
                var host = new Uri(destination.Value.GetProperty("Address").GetString()!).Host;
                values.ShouldContainKey($"env.Services__{host}__http__0");
            }
        }

        // Secrets arrive in Secrets, never in values - and nothing for the WASM client.
        values.Keys.ShouldNotContain(key =>
            key.Contains("SigningKey", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ApiKey", StringComparison.OrdinalIgnoreCase)
            || key.Contains("Password", StringComparison.OrdinalIgnoreCase)
            || key.Contains("ConnectionStrings", StringComparison.OrdinalIgnoreCase));

        // Access admits the LeadGen BFF's service tokens deployed too, beside Platform's.
        var access = FlatYaml.Parse(RepositoryFile.Read("deploy/values/access-dev.yaml"));
        var issuers = access.Where(entry => entry.Key.StartsWith("env.CallerToken__ServiceIssuers__", StringComparison.Ordinal))
            .Select(entry => entry.Value)
            .ToList();

        issuers.ShouldBe(["lumini:platform", "lumini:leadgen"], ignoreOrder: true);
    }

    [Fact]
    public void DeploymentConfiguration_CredentialIngress_DeclaresTlsInputsAndPilotGate()
    {
        var values = FlatYaml.Parse(RepositoryFile.Read("deploy/values/leadgen-dev.yaml"));

        // Reachable only through the ingress, over TLS, with the Secret input declared. Its value
        // is the operator's to supply; empty is Traefik's self-signed default, not a verification.
        values["ingress.enabled"].ShouldBe("true");
        values["ingress.className"].ShouldBe("traefik");
        values["ingress.host"].ShouldNotBeNullOrWhiteSpace();
        values["ingress.tls.enabled"].ShouldBe("true");
        values.ShouldContainKey("ingress.tls.secretName");
        values.Keys.ShouldNotContain(key => key.StartsWith("service.", StringComparison.Ordinal));

        // No app-chart timeout: the effective deadlines are the installed controller's.
        values.Keys.ShouldNotContain(key =>
            key.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || key.Contains("annotations", StringComparison.OrdinalIgnoreCase));

        // The chart puts those inputs on the Ingress, and adds no timeout of its own.
        var ingress = RepositoryFile.Read("deploy/charts/lumini-service/templates/ingress.yaml");
        ingress.ShouldContain(".Values.ingress.tls.enabled");
        ingress.ShouldContain("secretName: {{ . | quote }}");
        ingress.ShouldContain("{{- with .Values.ingress.tls.secretName }}");
        ingress.ShouldContain("- host: {{ .Values.ingress.host | quote }}");
        ingress.ShouldNotContain("timeout", Case.Insensitive);

        // The pilot gate: the procedure the release operator follows and records before deployed
        // sign-in or search is enabled.
        var runbook = RepositoryFile.Read("docs/Selfhosted/01-K3s-Deployment.md");
        const string heading = "### 4.4 LeadGen pilot gate: trusted TLS and effective deadlines";
        var start = runbook.IndexOf(heading, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var end = runbook.IndexOf("\n#", start + heading.Length, StringComparison.Ordinal);
        var gate = runbook[start..(end < 0 ? runbook.Length : end)];

        gate.ShouldContain("`ingress.tls.secretName`");
        gate.ShouldContain("Verify return code: 0 (ok)");
        gate.ShouldContain("at least 240 seconds");
        gate.ShouldContain("no paid provider");
        gate.ShouldContain("| TLS Secret (namespace/name) |");
        gate.ShouldContain("| Provisioning and renewal owner |");
        gate.ShouldContain("| Traefik version and effective response/header deadlines |");
        gate.ShouldContain("| Delayed-response check (result, who, when) |");
    }
}
