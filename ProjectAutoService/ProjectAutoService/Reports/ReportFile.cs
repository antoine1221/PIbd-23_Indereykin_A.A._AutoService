namespace ProjectAutoService.Reports;

internal static class ReportFile
{
    public static void Write(string path, Action<string> generate)
    {
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".autoservice-{Guid.NewGuid():N}.tmp");
        try
        {
            generate(temporary);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
