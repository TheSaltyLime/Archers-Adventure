using System.Globalization;
using System.IO;
using System.Text.Json;

namespace ArchersAdventure;

internal sealed class CheckpointStore(string path)
{
    public GameProgress Load()
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (FileNotFoundException)
        {
            return new GameProgress();
        }
        catch (DirectoryNotFoundException)
        {
            return new GameProgress();
        }

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level) && level >= 1)
        {
            return new GameProgress { UnlockedLevel = level };
        }

        try
        {
            var progress = JsonSerializer.Deserialize<GameProgress>(text);
            if (progress is null || !progress.IsValid())
            {
                throw new InvalidDataException("The saved checkpoint is invalid.");
            }
            return progress;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The saved checkpoint is invalid.", ex);
        }
    }

    public void Save(GameProgress progress)
    {
        if (!progress.IsValid())
        {
            throw new ArgumentException("Progress is invalid.", nameof(progress));
        }

        var saved = progress.Copy();
        saved.UnlockedLevel = Math.Max(saved.UnlockedLevel, Load().UnlockedLevel);
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidOperationException("Checkpoint path has no directory.");
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(saved));
            File.Move(temporary, path, true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }
}
