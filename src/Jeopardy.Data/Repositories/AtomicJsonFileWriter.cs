using Jeopardy.Core.Exceptions;

namespace Jeopardy.Data.Repositories;

// Tien ich ghi tep JSON nguyen tu (ghi .tmp roi File.Move ghi de) dung chung cho SaveStorage & HighScoreRepository (DRY)
internal static class AtomicJsonFileWriter
{
    public static void Write(string finalPath, string json, string contextLabel)
    {
        string tempPath = finalPath + ".tmp";
        try
        {
            string? dir = Path.GetDirectoryName(finalPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, finalPath, overwrite: true);
        }
        catch (Exception ex)
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
            throw new SaveCorruptedException($"Could not write {contextLabel}: {ex.Message}", ex);
        }
    }
}
