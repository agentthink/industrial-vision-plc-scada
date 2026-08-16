using System.IO.Compression;

namespace ToolsCommon.Core.DeployTools;

public sealed record DeployPackageOptions(string SourceRoot, string OutputZip, IReadOnlyList<string> IncludeRelativePaths);

public sealed class OfflineNuGetExportService
{
    public IReadOnlyList<string> BuildExportCommands(string solutionFile, string outputDirectory)
        =>
        [
            $"dotnet restore \"{solutionFile}\" --packages \"{outputDirectory}\"",
            $"Compress-Archive -Path \"{outputDirectory}\\*\" -DestinationPath \"{outputDirectory}.zip\" -Force"
        ];
}

public sealed class EnvironmentCheckScriptBuilder
{
    public string BuildBat()
        => """
           @echo off
           setlocal
           echo ===== VisionPLC ToolsCommon Environment Check =====
           net session >nul 2>&1
           if %errorlevel% neq 0 (
             echo [FAIL] Please run as Administrator.
           ) else (
             echo [PASS] Administrator privilege.
           )
           dotnet --version
           if %errorlevel% neq 0 echo [FAIL] .NET SDK missing.
           dotnet --list-runtimes | findstr Microsoft.WindowsDesktop.App
           if %errorlevel% neq 0 echo [FAIL] .NET Desktop Runtime missing.
           echo [INFO] Check completed.
           endlocal
           """;
}

public sealed class DeployPackageService
{
    public string CreatePackage(DeployPackageOptions options)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(options.OutputZip)!);
        if (File.Exists(options.OutputZip))
        {
            File.Delete(options.OutputZip);
        }

        using var archive = ZipFile.Open(options.OutputZip, ZipArchiveMode.Create);
        foreach (var relative in options.IncludeRelativePaths)
        {
            var fullPath = Path.Combine(options.SourceRoot, relative);
            if (File.Exists(fullPath))
            {
                archive.CreateEntryFromFile(fullPath, relative.Replace('\\', '/'));
            }
            else if (Directory.Exists(fullPath))
            {
                foreach (var file in Directory.EnumerateFiles(fullPath, "*", SearchOption.AllDirectories))
                {
                    var entryName = Path.GetRelativePath(options.SourceRoot, file).Replace('\\', '/');
                    archive.CreateEntryFromFile(file, entryName);
                }
            }
        }

        return options.OutputZip;
    }
}
