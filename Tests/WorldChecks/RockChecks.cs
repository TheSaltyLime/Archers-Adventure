using ArchersAdventure;

internal static class RockChecks
{
    public static void Run()
    {
        CheckIndexedMovement();
        const double cx = GameWorld.BaseX;
        var collisionWorld = new GameWorld([new Rock(cx + 200, GameWorld.ProjectedHeight / 2, 50)]);
        collisionWorld.Move(1, 0, 5);
        Near(collisionWorld.PlayerX, cx + 200 - 50 - GameWorld.PlayerCollisionRadius, "Rock blocks a long movement");
        collisionWorld.Move(1, 0, 1);
        Near(collisionWorld.PlayerX, cx + 200 - 50 - GameWorld.PlayerCollisionRadius, "Rock remains solid");
        collisionWorld.Move(0, -1, 1);
        collisionWorld.Move(1, 0, 2);
        if (collisionWorld.PlayerX <= cx + 200)
        {
            throw new InvalidOperationException("The player should be able to move around a rock.");
        }

        static void CheckIndexedMovement()
        {
            var random = new Random(73);
            var rocks = Enumerable.Range(0, 100).Select(_ => new Rock(
                GameWorld.BaseX + random.Next(-2500, 2501),
                GameWorld.BaseY + random.Next(-2500, 2501) * GameWorld.DepthScale,
                random.Next(25, 75))).ToArray();
            var walls = Enumerable.Range(0, 100).Select(_ =>
            {
                var x = GameWorld.BaseX + random.Next(-2500, 2501);
                var y = GameWorld.BaseY / GameWorld.DepthScale + random.Next(-2500, 2501);
                return new Wall(x, y, x + random.Next(20, 350), y + random.Next(20, 350));
            }).ToArray();
            var world = new GameWorld(rocks, [], random, walls);
            for (var i = 0; i < 1000 && !world.HasWon; i++)
            {
                var dx = random.Next(-1, 2);
                var dy = random.Next(-1, 2);
                if (dx == 0 && dy == 0) continue;
                var elapsed = random.NextDouble() * 4;
                var length = Math.Sqrt(dx * dx + dy * dy);
                var distance = GameWorld.Speed * elapsed / length;
                var expectedX = ReferenceAxis(world.PlayerX, Math.Clamp(world.PlayerX + dx * distance, 24, GameWorld.FieldSize - 24),
                    world.PlayerY / GameWorld.DepthScale, true, rocks, walls);
                var expectedY = ReferenceAxis(world.PlayerY / GameWorld.DepthScale,
                    Math.Clamp(world.PlayerY + dy * distance * GameWorld.DepthScale, 24, GameWorld.ProjectedHeight - 24) / GameWorld.DepthScale,
                    expectedX, false, rocks, walls) * GameWorld.DepthScale;
                world.Move(dx, dy, elapsed);
                if (world.HasWon) break;
                Near(world.PlayerX, expectedX, "Indexed horizontal collision matches a full scan");
                Near(world.PlayerY, expectedY, "Indexed vertical collision matches a full scan");
            }
        }

        static double ReferenceAxis(double start, double target, double fixedCoordinate, bool horizontal,
            IReadOnlyList<Rock> rocks, IReadOnlyList<Wall> walls)
        {
            static double Clamp(double start, double target, double low, double high)
            {
                const double tolerance = 0.000001;
                if (target > start && start <= low + tolerance && target > low)
                    return Math.Min(target, Math.Max(start, low));
                if (target < start && start >= high - tolerance && target < high)
                    return Math.Max(target, Math.Min(start, high));
                return target;
            }

            foreach (var rock in rocks)
            {
                var center = horizontal ? rock.X : rock.Y / GameWorld.DepthScale;
                var other = horizontal ? rock.Y / GameWorld.DepthScale : rock.X;
                var radius = rock.Radius + GameWorld.PlayerCollisionRadius;
                var perpendicular = fixedCoordinate - other;
                if (Math.Abs(perpendicular) < radius)
                {
                    var offset = Math.Sqrt(radius * radius - perpendicular * perpendicular);
                    target = Clamp(start, target, center - offset, center + offset);
                }
            }
            foreach (var wall in walls)
            {
                var (otherMin, otherMax, low, high) = horizontal
                    ? (wall.Top, wall.Bottom, wall.Left, wall.Right)
                    : (wall.Left, wall.Right, wall.Top, wall.Bottom);
                if (fixedCoordinate > otherMin - GameWorld.PlayerCollisionRadius &&
                    fixedCoordinate < otherMax + GameWorld.PlayerCollisionRadius)
                    target = Clamp(start, target, low - GameWorld.PlayerCollisionRadius, high + GameWorld.PlayerCollisionRadius);
            }
            return target;
        }

        var verticalWorld = new GameWorld([new Rock(cx, GameWorld.ProjectedHeight / 2 + 200, 50)]);
        verticalWorld.Move(0, 1, 5);
        Near(verticalWorld.PlayerY,
            GameWorld.ProjectedHeight / 2 + 200 - (50 + GameWorld.PlayerCollisionRadius) * GameWorld.DepthScale,
            "Rock blocks vertical movement");
        verticalWorld.Move(0, -1, 1);
        if (verticalWorld.PlayerY >= GameWorld.ProjectedHeight / 2 + 200 -
            (50 + GameWorld.PlayerCollisionRadius) * GameWorld.DepthScale)
        {
            throw new InvalidOperationException("The player should be able to move away from a rock.");
        }

        var leftWorld = new GameWorld([new Rock(cx - 200, GameWorld.ProjectedHeight / 2, 50)]);
        leftWorld.Move(-1, 0, 5);
        Near(leftWorld.PlayerX, cx - 200 + 50 + GameWorld.PlayerCollisionRadius, "Rock blocks leftward movement");
        var upWorld = new GameWorld([new Rock(cx, GameWorld.ProjectedHeight / 2 - 200, 50)]);
        upWorld.Move(0, -1, 5);
        Near(upWorld.PlayerY,
            GameWorld.ProjectedHeight / 2 - 200 + (50 + GameWorld.PlayerCollisionRadius) * GameWorld.DepthScale,
            "Rock blocks upward movement");

        var firstLayout = new GameWorld(new Random(1));
        var secondLayout = new GameWorld(new Random(2));
        if (firstLayout.FlagStartX == secondLayout.FlagStartX && firstLayout.FlagStartY == secondLayout.FlagStartY)
        {
            throw new InvalidOperationException("Different seeds should place the flag differently.");
        }

        var previousWorld = new GameWorld(firstLayout.FlagStartX, firstLayout.FlagStartY);
        var dx = previousWorld.FlagStartX - firstLayout.FlagStartX;
        var dy = (previousWorld.FlagStartY - firstLayout.FlagStartY) / GameWorld.DepthScale;
        if (Math.Sqrt(dx * dx + dy * dy) < 800)
        {
            throw new InvalidOperationException("A new round must move the flag away from the previous spot.");
        }
        if (firstLayout.Rocks.SequenceEqual(secondLayout.Rocks))
        {
            throw new InvalidOperationException("Different random seeds should produce different rock layouts.");
        }

        for (var seed = 0; seed < 100; seed++)
        {
            var world = new GameWorld(new Random(seed));
            if (world.Rocks.Count != GameWorld.RockCount)
            {
                throw new InvalidOperationException($"Seed {seed} did not generate all rocks.");
            }

            var originalRocks = world.Rocks.ToArray();
            foreach (var rock in world.Rocks)
            {
                var requiredClearance = rock.Radius + GameWorld.PlayerCollisionRadius + 140;
                if (Distance(rock, GameWorld.FieldSize / 2, GameWorld.ProjectedHeight / 2) < requiredClearance ||
                    Distance(rock, world.FlagStartX, world.FlagStartY) < requiredClearance)
                {
                    throw new InvalidOperationException($"Seed {seed} placed a rock too close to the player or flag.");
                }

                if (rock.X < 200 || rock.X > GameWorld.FieldSize - 200 ||
                    rock.Y / GameWorld.DepthScale < 200 ||
                    rock.Y / GameWorld.DepthScale > GameWorld.FieldSize - 200)
                {
                    throw new InvalidOperationException($"Seed {seed} blocked the perimeter.");
                }
            }

            for (var i = 0; i < world.Rocks.Count; i++)
            {
                for (var j = i + 1; j < world.Rocks.Count; j++)
                {
                    var a = world.Rocks[i];
                    var b = world.Rocks[j];
                    var requiredGap = a.Radius + b.Radius + 2 * GameWorld.PlayerCollisionRadius + 80;
                    if (Distance(a, b.X, b.Y) < requiredGap)
                    {
                        throw new InvalidOperationException($"Seed {seed} placed rocks too close together.");
                    }
                }
            }

            world.Move(1, 0, 1);
            if (!originalRocks.SequenceEqual(world.Rocks))
            {
                throw new InvalidOperationException("Rocks must remain stationary.");
            }

            if (seed < 5)
            {
                CheckFlagReachable(new GameWorld(new Random(seed)));
                CheckFlagReachable(new GameWorld(new Random(seed), null, null, 2 + seed));
                CheckRandomMovement(new GameWorld(new Random(seed)), seed);
            }
        }
    }

    private static void CheckRandomMovement(GameWorld world, int seed)
    {
        var random = new Random(seed);
        for (var i = 0; i < 2000; i++)
        {
            world.Move(random.Next(-1, 2), random.Next(-1, 2), 0.05);
            foreach (var rock in world.Rocks)
            {
                if (Distance(rock, world.PlayerX, world.PlayerY) + 0.0001 <
                    rock.Radius + GameWorld.PlayerCollisionRadius)
                {
                    throw new InvalidOperationException("The player moved inside a rock.");
                }
            }
        }
    }

    private static void CheckFlagReachable(GameWorld world)
    {
        world.Hazards.Clear();
        world.PowerUps.Clear();
        foreach (var enemy in world.Enemies)
        {
            enemy.StunTimer = double.MaxValue;
            if (enemy.Kind == BatKind.Boss) enemy.DamageTaken = enemy.MaxHealth;
        }

        const int gridSize = 401;
        const int step = 40;
        const int start = 200;
        var goalX = (int)Math.Round(world.FlagStartX / step);
        var goalY = (int)Math.Round(world.FlagStartY / GameWorld.DepthScale / step);
        var previous = new int[gridSize, gridSize];
        for (var x = 0; x < gridSize; x++)
        {
            for (var y = 0; y < gridSize; y++)
            {
                previous[x, y] = -1;
            }
        }

        var queue = new Queue<(int X, int Y)>();
        queue.Enqueue((start, start));
        previous[start, start] = start * gridSize + start;
        (int X, int Y)[] directions = [(1, 0), (-1, 0), (0, 1), (0, -1)];
        while (queue.Count > 0 && previous[goalX, goalY] == -1)
        {
            var current = queue.Dequeue();
            foreach (var direction in directions)
            {
                var nextX = current.X + direction.X;
                var nextY = current.Y + direction.Y;
                if (nextX <= 0 || nextX >= gridSize - 1 || nextY <= 0 || nextY >= gridSize - 1 ||
                    previous[nextX, nextY] != -1 ||
                    !PathClear(world, current.X * step, current.Y * step, nextX * step, nextY * step))
                {
                    continue;
                }

                previous[nextX, nextY] = current.X * gridSize + current.Y;
                queue.Enqueue((nextX, nextY));
            }
        }

        if (previous[goalX, goalY] == -1)
        {
            throw new InvalidOperationException("Generated rocks left no tested route to the flag.");
        }

        var path = new List<(int X, int Y)>();
        var cursor = (X: goalX, Y: goalY);
        while (cursor != (start, start))
        {
            path.Add(cursor);
            var parent = previous[cursor.X, cursor.Y];
            cursor = (parent / gridSize, parent % gridSize);
        }

        path.Reverse();
        cursor = (start, start);
        foreach (var point in path)
        {
            var dx = point.X - cursor.X;
            var dy = point.Y - cursor.Y;
            world.Move(dx, dy, step / (            GameWorld.Speed * world.PlayerBonus));
            Near(world.PlayerX, point.X * step, "Player follows the route horizontally");
            Near(world.PlayerY, point.Y * step * GameWorld.DepthScale, "Player follows the route vertically");
            cursor = point;
        }

        if (world.Caves.Count > 0)
        {
            if (world.PendingCave is null)
            {
                throw new InvalidOperationException("The player must be able to reach the flag cave.");
            }

            return;
        }

        if (!world.HasFlag)
        {
            throw new InvalidOperationException("The player must be able to reach and collect the flag.");
        }

        path.Reverse();
        path.Add((start, start));
        foreach (var point in path.Skip(1))
        {
            var dx = point.X - cursor.X;
            var dy = point.Y - cursor.Y;
            world.Move(dx, dy, step / (            GameWorld.Speed * world.PlayerBonus));
            cursor = point;
            if (world.HasWon)
            {
                break;
            }

            Near(world.PlayerX, point.X * step, "Player returns along the route horizontally");
            Near(world.PlayerY, point.Y * step * GameWorld.DepthScale, "Player returns along the route vertically");
        }

        if (!world.HasWon)
        {
            throw new InvalidOperationException("The player must be able to return the flag to the base.");
        }
    }

    private static bool PathClear(GameWorld world, double x1, double y1, double x2, double y2)
    {
        var rocks = world.Rocks;
        foreach (var wall in world.Walls)
        {
            for (var i = 0; i <= 8; i++)
            {
                var px = x1 + (x2 - x1) * i / 8;
                var py = y1 + (y2 - y1) * i / 8;
                var dx = Math.Max(0, Math.Max(wall.Left - px, px - wall.Right));
                var dy = Math.Max(0, Math.Max(wall.Top - py, py - wall.Bottom));
                if (Math.Max(dx, dy) <= GameWorld.PlayerCollisionRadius + 1)
                {
                    return false;
                }
            }
        }

        var segmentX = x2 - x1;
        var segmentY = y2 - y1;
        var lengthSquared = segmentX * segmentX + segmentY * segmentY;
        foreach (var rock in rocks)
        {
            var rockY = rock.Y / GameWorld.DepthScale;
            var t = Math.Clamp(((rock.X - x1) * segmentX + (rockY - y1) * segmentY) / lengthSquared, 0, 1);
            var distanceX = x1 + t * segmentX - rock.X;
            var distanceY = y1 + t * segmentY - rockY;
            var radius = rock.Radius + GameWorld.PlayerCollisionRadius + 1;
            if (distanceX * distanceX + distanceY * distanceY <= radius * radius)
            {
                return false;
            }
        }

        return true;
    }

    private static double Distance(Rock rock, double x, double y)
    {
        var dx = rock.X - x;
        var dy = (rock.Y - y) / GameWorld.DepthScale;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static void Near(double actual, double expected, string message)
    {
        if (Math.Abs(actual - expected) > 0.0001)
        {
            throw new InvalidOperationException($"{message}: expected {expected}, got {actual}");
        }
    }
}
