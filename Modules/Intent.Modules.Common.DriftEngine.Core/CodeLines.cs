namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// The text of a line of code, as a finding quotes it: each file under the output folder is read once, and a line is given
/// trimmed. A file that can't be read, or a line it hasn't, gives none.
/// </summary>
internal sealed class CodeLines(string outputFolder)
{
    private readonly Dictionary<string, string[]?> _files = new(StringComparer.Ordinal);

    /// <summary>The line's text, trimmed; null for none, or a blank line.</summary>
    /// <param name="file">Relative to the output folder.</param>
    /// <param name="line">Counting from 1.</param>
    public string? Of(string? file, int? line)
    {
        if (string.IsNullOrEmpty(file) || line is not > 0)
        {
            return null;
        }

        if (!_files.TryGetValue(file, out var lines))
        {
            try
            {
                lines = File.ReadAllText(Path.Combine(outputFolder, file)).Split(["\r\n", "\n", "\r"], StringSplitOptions.None);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                lines = null;
            }

            _files[file] = lines;
        }

        return lines is not null && line.Value <= lines.Length && lines[line.Value - 1].Trim() is { Length: > 0 } text ? text : null;
    }
}
