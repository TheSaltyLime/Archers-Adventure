using ArchersAdventure;

AdventureChecks.Run();
if (args.Contains("--stress-checks"))
{
    StressChecks.Run();
    return;
}
if (args.Contains("--adventure-checks"))
{
    Console.WriteLine("Adventure feature checks passed.");
    return;
}

if (args.Contains("--armor-checks"))
{
    ArmorChecks.Run();
    Console.WriteLine("Armor inventory, equipment, trading, loot, modifiers and persistence checks passed.");
    return;
}

if (args.Contains("--character-checks"))
{
    CharacterChecks.Run();
    Console.WriteLine("Character combat and persistence checks passed.");
    return;
}
if (args.Contains("--castle-checks"))
{
    EnemyChecks.CheckCastleEncounter();
    Console.WriteLine("Castle encounter checks passed.");
    return;
}

if (args.Contains("--frame-checks"))
{
    EnemyChecks.CheckFrameAndProjectileTiming();
    Console.WriteLine("Frame and projectile checks passed.");
    return;
}

const double viewportWidth = 1000;
const double viewportHeight = 600;

static void Near(double actual, double expected, string message)
{
    if (Math.Abs(actual - expected) > 0.0001)
    {
        throw new InvalidOperationException($"{message}: expected {expected}, got {actual}");
    }
}

var world = new GameWorld(Array.Empty<Rock>());
var camera = world.CameraOrigin(viewportWidth, viewportHeight);
Near(world.PlayerX - camera.X, viewportWidth / 2, "Player starts centered horizontally");
Near(world.PlayerY - camera.Y, viewportHeight / 2, "Player starts centered vertically");

var initialX = world.PlayerX;
var initialY = world.PlayerY;
world.Move(1, -1, 1);
var diagonalX = world.PlayerX - initialX;
var diagonalY = world.PlayerY - initialY;
var groundDy = diagonalY / GameWorld.DepthScale;
Near(Math.Sqrt(diagonalX * diagonalX + groundDy * groundDy), 330, "Diagonal speed");
Near(diagonalX, 330 * Math.Sqrt(0.5), "Horizontal ground speed");
Near(groundDy, -330 *  Math.Sqrt(0.5), "Vertical ground speed matches horizontal");
camera = world.CameraOrigin(viewportWidth, viewportHeight);
Near(world.PlayerX - camera.X, viewportWidth / 2, "Camera follows horizontally");
Near(world.PlayerY - camera.Y, viewportHeight / 2, "Camera follows vertically");

world.Move(-1, -1, 100);
camera = world.CameraOrigin(viewportWidth, viewportHeight);
Near(world.PlayerX, 24, "Left player boundary");
Near(world.PlayerY, 24, "Top player boundary");
Near(camera.X, -48, "Left camera boundary");
Near(camera.Y, -120, "Top camera boundary");
world.Move(-1, -1, 1);
Near(world.PlayerX, 24, "Player cannot cross left boundary");
Near(world.PlayerY, 24, "Player cannot cross top boundary");

world.Move(1, 1, 100);
camera = world.CameraOrigin(viewportWidth, viewportHeight);
Near(world.PlayerX, GameWorld.FieldSize - 24, "Right player boundary");
Near(world.PlayerY, GameWorld.ProjectedHeight - 24, "Bottom player boundary");
Near(camera.X + viewportWidth, GameWorld.FieldSize + 48, "Right camera boundary");
Near(camera.Y + viewportHeight, GameWorld.ProjectedHeight + 48, "Bottom camera boundary");
world.Move(1, 1, 1);
Near(world.PlayerX, GameWorld.FieldSize - 24, "Player cannot cross right boundary");
Near(world.PlayerY, GameWorld.ProjectedHeight - 24, "Player cannot cross bottom boundary");

var beforeX = world.PlayerX;
var beforeY = world.PlayerY;
world.Move(-1, -1, 0);
Near(world.PlayerX, beforeX, "Zero elapsed time preserves horizontal position");
Near(world.PlayerY, beforeY, "Zero elapsed time preserves vertical position");

camera = world.CameraOrigin(20000, 16000);
Near(camera.X, (-48 + GameWorld.FieldSize + 48 - 20000) / 2, "Oversized viewport centered horizontally");
Near(camera.Y, (-120 + GameWorld.ProjectedHeight + 48 - 16000) / 2, "Oversized viewport centered vertically");

var flagWorld = new GameWorld(Array.Empty<Rock>());
if (flagWorld.HasFlag || flagWorld.DirectionToFlag is not { } direction)
{
    throw new InvalidOperationException("The flag should start uncollected with a direction marker.");
}

var flagDx = flagWorld.FlagX - flagWorld.PlayerX;
var flagDy = flagWorld.FlagY - flagWorld.PlayerY;
var flagDistance = Math.Sqrt(flagDx * flagDx + flagDy * flagDy);
Near(direction.X, flagDx / flagDistance, "Marker points toward flag horizontally");
Near(direction.Y, flagDy / flagDistance, "Marker points toward flag vertically");

flagWorld.Move(0, -1, 400.0 / GameWorld.DepthScale / 330);
flagWorld.Move(1, 0, (flagWorld.FlagStartX - 40 - flagWorld.PlayerX) / 330);
if (flagWorld.HasFlag)
{
    throw new InvalidOperationException("The flag should not be picked up outside its pickup radius.");
}

direction = flagWorld.DirectionToFlag
    ?? throw new InvalidOperationException("The direction marker should remain until pickup.");
Near(direction.X, 1, "Marker updates as the player moves");
Near(direction.Y, 0, "Marker aligns with the flag");
flagWorld.Move(1, 0, 80.0 / 330);
if (!flagWorld.HasFlag || flagWorld.DirectionToFlag is not null)
{
    throw new InvalidOperationException("Crossing the flag should collect it and hide the marker.");
}

flagWorld.Move(0, 1, 1);
Near(flagWorld.FlagX, flagWorld.PlayerX, "Collected flag follows horizontally");
Near(flagWorld.FlagY, flagWorld.PlayerY - 60, "The princess follows behind rather than being carried");
var followerX = flagWorld.FlagX;
var followerY = flagWorld.FlagY;
flagWorld.Move(0, 0, 1);
Near(flagWorld.FlagX, followerX, "The princess stops when the player stops horizontally");
Near(flagWorld.FlagY, followerY, "The princess stops when the player stops vertically");
CheckPrincessRoute();
if (!flagWorld.HasFlag)
{
    throw new InvalidOperationException("Moving away must not drop the flag.");
}

var nearMiss = new GameWorld(Array.Empty<Rock>());
nearMiss.Move(0, -1, (nearMiss.PlayerY - nearMiss.FlagStartY - 37) / GameWorld.DepthScale / 330);
nearMiss.Move(1, 0, (nearMiss.FlagStartX + 100 - nearMiss.PlayerX) / 330);
if (nearMiss.HasFlag)
{
    throw new InvalidOperationException("Passing outside the pickup radius must not collect the flag.");
}

var round = new GameWorld(Array.Empty<Rock>());
round.Move(1, 0, 1);
round.Move(-1, 0, 1);
if (round.HasWon || round.HasFlag || round.DirectionToBase is not null)
{
    throw new InvalidOperationException("Entering the base without the flag must not win.");
}

const double tripGroundDy = 400 / GameWorld.DepthScale;
var tripTime = Math.Sqrt(1000 * 1000 + tripGroundDy * tripGroundDy) / 330;
round.Move(1, -tripGroundDy / 1000, tripTime);
if (!round.HasFlag || round.HasWon || round.DirectionToFlag is not null ||
    round.DirectionToBase is not { } baseDirection)
{
    throw new InvalidOperationException("Picking up the flag should start the return trip, not win.");
}

flagDx = GameWorld.BaseX - round.PlayerX;
flagDy = GameWorld.BaseY - round.PlayerY;
flagDistance = Math.Sqrt(flagDx * flagDx + flagDy * flagDy);
Near(baseDirection.X, flagDx / flagDistance, "Base marker points horizontally toward base");
Near(baseDirection.Y, flagDy / flagDistance, "Base marker points vertically toward base");

round.Move(-1, 0, 1000.0 / 330);
round.Move(0, 1, (GameWorld.BaseY - GameWorld.BaseRadius * GameWorld.DepthScale - 2 - round.PlayerY) / GameWorld.DepthScale / 330);
if (round.HasWon)
{
    throw new InvalidOperationException("The player should not win outside the base.");
}

round.Move(0, 1, 10.0 / 330);
if (round.HasWon)
    throw new InvalidOperationException("Reaching home without the following princess must not win.");
round.Move(0, 1, (GameWorld.BaseY - round.PlayerY) / GameWorld.DepthScale / 330);
if (!round.HasWon || !round.HasFlag || round.DirectionToBase is not null)
{
    throw new InvalidOperationException("Returning the flag to the base should win the round.");
}

Near(round.PlayerY, GameWorld.BaseY, "The player leads the princess into the home zone");
var wonX = round.PlayerX;
var wonY = round.PlayerY;
round.Move(1, 1, 1);
Near(round.PlayerX, wonX, "Movement stops after winning horizontally");
Near(round.PlayerY, wonY, "Movement stops after winning vertically");

var freshRound = new GameWorld(new Random(5));
if (freshRound.HasWon || freshRound.HasFlag || freshRound.DirectionToFlag is null ||
    freshRound.DirectionToBase is not null)
{
    throw new InvalidOperationException("A fresh round must reset the win, flag, and objective.");
}
Near(freshRound.PlayerX, GameWorld.BaseX, "A fresh round starts at base horizontally");
Near(freshRound.PlayerY, GameWorld.BaseY, "A fresh round starts at base vertically");

RockChecks.Run();
CheckCaves();
EnemyChecks.Run();
NewFeaturesChecks.Run();
await CheckSaveQueue();
CharacterChecks.Run();
ArmorChecks.Run();
Console.WriteLine("World movement, camera, flag, base, win, rock, enemy, and character checks passed.");

static void CheckPrincessRoute()
{
    var explored = new bool[ExplorationMap.Size * ExplorationMap.Size];
    var state = new GameWorld(Array.Empty<Rock>()).CaptureRound(explored);
    state.HasFlag = true;
    state.PlayerX = GameWorld.BaseX + 1000;
    state.PlayerY = GameWorld.BaseY;
    state.Walls = [new Wall(state.PlayerX + 120, (state.PlayerY - 80) / GameWorld.DepthScale,
        state.PlayerX + 140, (state.PlayerY + 80) / GameWorld.DepthScale)];
    var escort = new GameWorld(state, new GameProgress());
    Near(escort.FlagX, escort.PlayerX, "A resumed princess rejoins the player");
    escort.Move(1, 0, 90.0 / GameWorld.Speed);
    var cornerX = escort.PlayerX;
    escort.Move(0, 1, 30.0 / GameWorld.DepthScale / GameWorld.Speed);
    Near(escort.FlagY, state.PlayerY, "The princess follows the old segment before turning");
    Near(escort.FlagX, cornerX - 30, "The princess does not cut across the corner");
    escort.Move(0, 1, 120.0 / GameWorld.DepthScale / GameWorld.Speed);
    Near(escort.FlagX, cornerX, "The princess turns along the player's route");
    escort.Move(1, 0, 200.0 / GameWorld.Speed);
    Near(escort.FlagY, escort.PlayerY, "The princess goes around the wall");
    Near(escort.FlagX, escort.PlayerX - 60, "The princess keeps her following distance");
    var shop = GameWorld.CreateShop(5, escort.Progress);
    shop.TakePlayerState(escort);
    if (!shop.HasFlag) throw new InvalidOperationException("The princess must accompany the player into the shop.");
    var restored = new GameWorld(escort.CaptureRound(explored), escort.Progress);
    if (!restored.HasFlag || restored.FlagX != restored.PlayerX || restored.FlagY != restored.PlayerY)
        throw new InvalidOperationException("Saving an escort must retain the princess.");
}

static void CheckCaves()
{
    foreach (var seed in new[] { 1, 2, 3 })
    {
        var surface = new GameWorld(new Random(seed));
        if (surface.Caves.Count < 5 || surface.FlagCaveIndex < 0 || surface.FlagCaveIndex >= surface.Caves.Count)
            throw new InvalidOperationException("Each map needs at least 5 caves, one holding the flag.");
        var flagCave = surface.Caves[surface.FlagCaveIndex];
        Near(flagCave.X, surface.FlagStartX, "The flag is at the flag cave");

        var restored = new GameWorld(surface.CaptureRound(new bool[ExplorationMap.Size * ExplorationMap.Size]), surface.Progress);
        if (restored.Caves.Count != surface.Caves.Count || restored.FlagCaveIndex != surface.FlagCaveIndex)
            throw new InvalidOperationException("Caves must survive a save round-trip.");

        var withFlag = GameWorld.CreateCave(new Random(seed), 1, surface.Progress, true);
        var without = GameWorld.CreateCave(new Random(seed), 1, surface.Progress, false);
        if (!withFlag.IsCave || !withFlag.FlagPresent || without.FlagPresent || without.DirectionToFlag is not null ||
            withFlag.Enemies.Count == 0)
            throw new InvalidOperationException("Cave worlds need enemies and a flag only when requested.");
    }
}

static async Task CheckSaveQueue()
{
    var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    var values = new List<int>();
    var queue = new ProgressSaveQueue(async snapshot =>
    {
        values.Add(snapshot.Gold);
        if (snapshot.Gold == 10)
        {
            started.SetResult();
            await release.Task;
        }
    });
    var progress = new GameProgress { Gold = 10 };
    var first = queue.Enqueue(progress);
    await started.Task;
    progress.Gold = 20;
    var second = queue.Enqueue(progress);
    progress.Gold = 30;
    if (values.Count != 1 || second.IsCompleted)
        throw new InvalidOperationException("A later save must wait for the earlier save.");
    release.SetResult();
    await Task.WhenAll(first, second);
    if (!values.SequenceEqual([10, 20]))
        throw new InvalidOperationException("Queued saves must use ordered snapshots.");

    var calls = 0;
    var failedQueue = new ProgressSaveQueue(_ =>
    {
        calls++;
        return Task.FromException(new IOException("Simulated save failure"));
    });
    var failed = failedQueue.Enqueue(progress);
    var afterFailure = failedQueue.Enqueue(progress);
    foreach (var task in new[] { failed, afterFailure })
    {
        try
        {
            await task;
            throw new InvalidOperationException("A failed save must be reported.");
        }
        catch (IOException)
        {
        }
    }
    if (calls != 1)
        throw new InvalidOperationException("A failed save queue must not overwrite progress with later snapshots.");

    var path = Path.Combine(Path.GetTempPath(), $"capture-flag-save-queue-{Guid.NewGuid():N}.txt");
    try
    {
        var store = new CheckpointStore(path);
        var diskQueue = new ProgressSaveQueue(snapshot => Task.Run(() => store.Save(snapshot)));
        var saved = new GameProgress { Gold = 10, UnlockedLevel = 5 };
        var one = diskQueue.Enqueue(saved);
        saved.Gold = 60;
        saved.DamageLevel = 1;
        saved.UnlockedLevel = 3;
        var two = diskQueue.Enqueue(saved);
        await Task.WhenAll(one, two);
        var loaded = store.Load();
        if (loaded.Gold != 60 || loaded.DamageLevel != 1 || loaded.UnlockedLevel != 5)
            throw new InvalidOperationException("Ordered disk saves must retain the latest purchase and highest checkpoint.");
    }
    finally
    {
        File.Delete(path);
    }
}
