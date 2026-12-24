using Microsoft.CodeAnalysis;

namespace Servicefy.Package.Diagnostics;

public class SVCFY018(Location? location) : ServicefyDiagnosticBase(location)
{
    public override string Id => "SVCFY018";
    public override string Title => "Unsupported configuration binding";

    public Diagnostic CreateDiagnostic(string type, string reason)
        => base.Create($"Cannot generate Native AOT-safe binding for {type}: {reason}. " +
                       "Use a concrete non-generic settings class with public read/write scalar properties or register it manually.");
}
