using System.Text;

namespace BidiLint;

// Sends the rendered report to stdout or to a file. A path of "-" keeps
// stdout. The file is replaced atomically and is not created when the parent
// directory is missing.
internal static class ReportOutput
{
    public static void Write(
        TextWriter stdout,
        string? outputPath,
        string workingDirectory,
        Action<TextWriter> write)
    {
        if (string.IsNullOrWhiteSpace(outputPath) || outputPath == "-")
        {
            write(stdout);
            return;
        }

        string fullPath;
        try
        {
            fullPath = Path.IsPathRooted(outputPath)
                ? Path.GetFullPath(outputPath)
                : Path.GetFullPath(Path.Combine(workingDirectory, outputPath));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ConfigException($"Cannot write report to \"{outputPath}\": {ex.Message}");
        }
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            throw new ConfigException($"Cannot write report to {fullPath}: directory does not exist.");

        using var buffer = new StringWriter();
        write(buffer);
        var temporary = fullPath + ".bidilint-tmp";
        try
        {
            File.WriteAllText(temporary, buffer.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporary, fullPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ConfigException($"Cannot write report to {fullPath}: {ex.Message}");
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
