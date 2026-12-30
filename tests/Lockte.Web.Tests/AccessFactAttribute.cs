namespace Lockte.Web.Tests;

/// <summary>A test that writes or reads an Access file: skipped on a machine without the Access database engine (GitHub's runner).</summary>
public sealed class AccessFactAttribute : FactAttribute
{
    public AccessFactAttribute()
    {
        if (!OperatingSystem.IsWindows() || Type.GetTypeFromProgID("Microsoft.ACE.OLEDB.16.0") is null)
            Skip = "ต้องมี Microsoft Access Database Engine (ACE 16.0) ในเครื่อง";
    }
}
