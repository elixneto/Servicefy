namespace Servicefy.Package.ByConfiguration;

public static class ConfigureAttribute
{
    public static string Value(string namespacedName)
        => $$"""
             using System;
             namespace {{namespacedName}}
             {
                 /// <summary>
                 /// Generates Native AOT-safe assignments for public read/write scalar properties
                 /// and registers the settings class with the given <see cref="Lifetime"/>.
                 /// Singletons bind on first resolution. Scoped and transient registrations
                 /// read <c>IOptionsMonitor&lt;T&gt;.CurrentValue</c> when resolved.
                 /// </summary>
                 /// <seealso href="https://elixneto.github.io/Servicefy/byconfiguration/configure">Configure — Servicefy docs</seealso>
                 [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
                 internal sealed class ConfigureAttribute : Attribute
                 {
                     /// <summary>The configuration section name to bind.</summary>
                     public string SectionName { get; }

                     /// <summary>The lifetime used to register the bound options.</summary>
                     public Lifetime Lifetime { get; }

                     /// <summary>
                     /// Binds the configuration section <paramref name="sectionName"/> to the decorated class.
                     /// </summary>
                     /// <param name="sectionName">The name of the configuration section to bind.</param>
                     /// <param name="lifetime">The desired registration lifetime for the bound options.</param>
                     /// <exception cref="ArgumentException">
                     /// <b>SVCFY005</b> — reported at compile time if <paramref name="sectionName"/> or
                     /// <paramref name="lifetime"/> is omitted.
                     /// </exception>
                     /// <exception cref="ArgumentException">
                     /// <b>SVCFY006</b> — the class needs a public parameterless constructor.<br/>
                     /// <b>SVCFY018</b> — the settings type cannot be bound safely. Use a concrete,
                     /// non-generic class with public scalar get/set properties or register it manually.
                     /// </exception>
                     public ConfigureAttribute(string sectionName, Lifetime lifetime)
                     {
                         SectionName = sectionName;
                         Lifetime = lifetime;
                     }
                 }
             }
             """;
}
