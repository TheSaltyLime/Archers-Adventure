namespace ArchersAdventure;

internal sealed class ProgressSaveQueue(Func<GameProgress, Task> save)
{
    private Task _tail = Task.CompletedTask;

    public Task Enqueue(GameProgress progress)
    {
        var snapshot = progress.Copy();
        _tail = SaveAfterAsync(_tail, snapshot);
        return _tail;
    }

    private async Task SaveAfterAsync(Task previous, GameProgress snapshot)
    {
        await previous.ConfigureAwait(false);
        await save(snapshot).ConfigureAwait(false);
    }
}
