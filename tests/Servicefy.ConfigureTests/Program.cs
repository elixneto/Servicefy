using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Servicefy.ConfigureTests;

if (RuntimeFeature.IsDynamicCodeSupported)
    throw new InvalidOperationException("Run the published Native AOT executable.");

var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
configuration["Db:server-name"] = "first";
configuration["Db:Port"] = "443";
configuration["Db:Mode"] = "read";
configuration["Db:Timeout"] = "";

var services = new ServiceCollection();
services.AddServicefy(configuration);
using var root = services.BuildServiceProvider(validateScopes: true);
using var scope = root.CreateScope();
var provider = scope.ServiceProvider;
var singleton = provider.GetRequiredService<SingletonSettings>();
var scoped = provider.GetRequiredService<ScopedSettings>();
var transient = provider.GetRequiredService<TransientSettings>();
if (singleton.Server != "first" || scoped.Server != "first" || transient.Server != "first" ||
    singleton.Port != 443 || singleton.Mode != Mode.Read || singleton.Timeout != null || !singleton.Enabled)
    throw new InvalidOperationException("Initial binding or defaults failed.");

configuration["Db:server-name"] = "second";
configuration.Reload();
using var next = root.CreateScope();
if (next.ServiceProvider.GetRequiredService<SingletonSettings>() != singleton || singleton.Server != "first" ||
    provider.GetRequiredService<ScopedSettings>() != scoped || scoped.Server != "first" ||
    next.ServiceProvider.GetRequiredService<ScopedSettings>().Server != "second" ||
    provider.GetRequiredService<TransientSettings>().Server != "second")
    throw new InvalidOperationException("Incorrect lifetime or reload behavior.");

using var missing = new ServiceCollection().AddServicefy(new ConfigurationBuilder().Build()).BuildServiceProvider();
ExpectBindingError(missing, "Db");
configuration["Db:Port"] = "not-an-integer";
using var invalid = new ServiceCollection().AddServicefy(configuration).BuildServiceProvider();
ExpectBindingError(invalid, "Db:Port");

static void ExpectBindingError(IServiceProvider provider, string path)
{
    try
    {
        provider.GetRequiredService<SingletonSettings>();
    }
    catch (InvalidOperationException e) when (e.Message.Contains(path, StringComparison.Ordinal))
    {
        return;
    }
    throw new InvalidOperationException($"Expected a binding error for {path}.");
}

namespace Servicefy.ConfigureTests
{
    public enum Mode { Write, Read }

    public class Settings
    {
        [ConfigurationKeyName("server-name")]
        public string Server { get; set; } = "";
        public int Port { get; set; }
        public Mode Mode { get; set; }
        public int? Timeout { get; set; } = 30;
        public bool Enabled { get; set; } = true;
    }

    [Configure("Db", Lifetime.Singleton)]
    public class SingletonSettings : Settings { }

    [Configure("Db", Lifetime.Scoped)]
    public class ScopedSettings : Settings { }

    [Configure("Db", Lifetime.Transient)]
    public class TransientSettings : Settings { }
}
