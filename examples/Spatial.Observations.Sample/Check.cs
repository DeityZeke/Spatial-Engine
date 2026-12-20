using static Measures;
using static Workshop;
using System.Text.Json;

internal static class Check
{
    public static void Require(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0,
        [System.Runtime.CompilerServices.CallerFilePath] string file = "")
    {
        if (!ok) throw new Exception($"{file}:{line}");
    }

    private static void Reject(Action f)
    {
        try { f(); } catch (ArgumentException) { return; } catch (OverflowException) { return; }
        throw new Exception("Expected rejection");
    }

    public static void Run()
    {
        Action[] groups = [QuickStart.Run, Requests, Overlap, Representations, Geometry, Updates, Restore,
            new Openings().Changes, new Openings().Coverage, new Openings().Pipe,
            () => Replay(341), () => Replay(19391), Concurrent];
        foreach (var test in groups) test();
        Console.WriteLine($"{groups.Length} observation groups passed");
    }

    private static void Requests()
    {
        var w = new Workshop();
        var a = w.Air;
        Require(a.Check(w.View, null, Wind, 0, 0) == Status.Missing);
        Require(a.Check(w.View, a, Wind with { Unit = "mph" }, 0, 0) == Status.Unsupported);
        Require(a.Check(w.View, a, Wind, 1, 0) == Status.Expired);
        Require(a.Check(w.View, a, Wind, 5, 5) == Status.Available);
        Require(a.Check(w.View, a, Wind, 0, 0, 125) == Status.Incompatible);
        Require(a.Check(new Workshop().View, a, Wind, 0, 0) == Status.Incompatible);
        Reject(() => _ = new Point(long.MaxValue, 0, 0).Bounds);
        Reject(() => _ = new Tank(double.NaN));
        Reject(() => _ = new Observation<Vector3>(w.View, w.Building, Wind, 99, Guid.NewGuid(), 1, 0, a.Field));
        var output = new Reading<Vector3>[1];
        Reject(() => a.Read([Probe, Still], output));
        Require(output[0].Status == Status.Missing);
        try { _ = output[0].Value; throw new Exception(); } catch (InvalidOperationException) { }
        Reject(() => _ = new Region<Vector3>(a, Slice, 250, 1023));
        Reject(() => _ = new Region<Vector3>(a, Slice, 0, 0));
        Reject(() => _ = new Region<Vector3>(a, Slice with { X = -11999 }, 250, 1024));
        Require(a.Read(new Point(-12000, 0, -14000)).Value.X == 3);
        Require(a.Read(new Point(-4000, 0, -14000)).Status == Status.Outside);
        Require(a.Read(new Point(-13000, 0, -14000)).Status == Status.Outside);
        Require(At(w.View, w.Air, Wind, default, 0, 0).Status == Status.Missing);
    }

    private static void Overlap()
    {
        var w = new Workshop();
        var t = (Tank)w.Water.Field;
        Require(t.Submerged(Probe).Value && !t.Submerged(Probe with { Y = 1250 }).Value);
        Require(t.Read(Probe with { X = -7000 }).Status == Status.Outside);
        Require(new Tank(0).Read(Probe).Value == 0 && !new Tank(0).Submerged(Probe).Value);
        var other = w.Registry.Register(99, Basin);
        w.Registry.SetChannel(other, Depth.Channel, 34);
        w.Registry.SetChannel(w.Room, new(99), 13);
        var v = w.Registry.Publish();
        Require(w.Water.Check(v, w.Water, Depth, 0, 0) == Status.Available);
        var second = new Observation<double>(v, other, Depth, 34, Guid.NewGuid(), 1, 0, new Tank(6000));
        Require(At(v, w.Water, Depth, Probe, 0, 0).Status == Status.Ambiguous);
        var ids = new VolumeId[v.Query(Probe.Bounds, [], Depth.Channel)];
        Require(v.Query(Probe.Bounds, ids, Depth.Channel) == 2);
        var owners = new[] { second, w.Water };
        var depths = QuickStart.Resolve(v, Probe, Depth, owners, 0, 0).Select(o => o.Read(Probe).Value).ToArray();
        Require(depths.Length == 2);
        Require(depths[0] == 1.25 && depths.Max() == 1.5); // first registration vs greatest depth
        w.Registry.Detach(w.Room, Depth.Channel);
        Require(w.Water.Check(w.Registry.Publish(), w.Water, Depth, 0, 0) == Status.Incompatible);
        Require(second.Check(w.View, second, Depth, 0, 0) == Status.Available);
        Require(w.Temperature.Check(w.View, w.Temperature, Heat, 0, 0) == Status.Available);
    }

    private static void Representations()
    {
        var w = new Workshop();
        var uniform = new Observation<double>(w.View, w.Room, Heat, 22, Guid.NewGuid(), 1, 0, new Constant<double>(296));
        Require(At(w.View, uniform, Heat, Probe, 0, 0).Value == 296);
        Require(At(w.View, w.Temperature, Heat, Probe, 0, 0).Value == 293.3);
        Require(new Layers(296, 296).Read(Probe).Value == uniform.Read(Probe).Value);
        var page = new Region<Vector3>(w.Air, Slice, 250, 1024);
        Require(page.Read(Still).Value == Vector3.Zero && page.Read(Still, 125).Status == Status.Incompatible);
        var slab = Slice with { EndY = 1500 };
        Reject(() => _ = new Region<Vector3>(w.Air, slab, 500, 256));
        var coarse = new Region<Vector3>(w.Air, slab, 500, 256, true);
        Require(coarse.Read(Still).Status == Status.Incompatible && coarse.Read(Still, 500, true).Value.X == 4);
        Require(coarse.Read(Still, 250, true).Status == Status.Incompatible);
        double total = 0, worst = 0;
        for (int i = 0; i < 1024; i++)
        {
            Point p = new(-11875 + i % 32 * 250, 1125, -13875 + i / 32 * 250);
            double error = Vector3.Distance(page.Read(p).Value, coarse.Read(p, 500, true).Value);
            total += error;
            worst = Math.Max(worst, error);
        }
        Require(worst > 4 && total / 1024 < .07);
        Console.WriteLine($"Wind centre error over 1024 points, mean {total/1024:F6}, max {worst:F6} m/s");
        var tiles = new Tiles(w.Air, 1, true);
        Require(tiles.Read(Still).Value == Vector3.Zero && tiles.Read(Probe).Value == w.Air.Read(Probe).Value);
        tiles.Retire();
        Require(tiles.Read(Still, out int work).Value == Vector3.Zero && work == 16);
        for (int i = 0; i < 1024; i++)
        {
            var p = new Point(-12000 + i % 32 * 250, 1100, -14000 + i / 32 * 250);
            var expected = p.In(Breeze.Calm) ? Vector3.Zero : new Vector3(p.In(Breeze.Local) ? 4 : 3, 0, .25f);
            Require(page.Read(p).Value == expected && w.Air.Read(p).Value == expected);
        }
    }

    private static void Geometry()
    {
        var w = new Workshop();
        var p = new Point(-6000, 1100, -11000);
        var flue = (Flue)w.MaterialAt.Field;
        Require(!flue.Clear(p, 500) && flue.Clear(p, 250) && flue.Clear(p, 125));
        Require(w.MaterialAt.Read(p).Value == Material.Air && !flue.Clear(p with { X = -5500 }, 125));
        Require((flue with { Verified = false }).Read(p).Status == Status.Unverified);
        var wall = p with { X = -5600 };
        Require(flue.Read(wall).Value == Material.Stone);
        var before = w.View;
        w.Registry.SetGeometry(w.Chimney, [new(42, 2)]);
        w.Registry.SetGeometry(w.Building, [new(41, 1), new(42, 2)]);
        Require(w.MaterialAt.Check(w.Registry.Publish(), w.MaterialAt, Surface, 0, 0) == Status.Incompatible);
        var wood = new Observation<Material>(w.View, w.Chimney, Surface, 44, w.MaterialAt.Lifetime, 2, 0,
            flue with { Wall = Material.Wood });
        Require(wood.Read(wall).Value == Material.Wood && before != w.View);
        // A wear-only edit leaves material and structural stamps alone.
        w.Registry.SetGeometry(w.Chimney, [new(42, 2)]);
        Require(wood.Check(w.Registry.Publish(), wood, Surface, 0, 0) == Status.Available);
        w.Registry.SetGeometry(w.Chimney, []);
        w.Registry.SetGeometry(w.Building, [new(41, 1)]);
        Require(w.Registry.Publish().TryGet(w.Chimney, out var c) && c.Geometry.IsEmpty);
    }

    private static void Updates()
    {
        var w = new Workshop();
        var view = w.View;
        var old = w.Air;
        for (int i = 2; i <= 101; i++)
        {
            w.Air = w.PublishWind(new(i, 2), i, i);
            w.Temperature = new(view, w.Room, Heat, 22, w.Temperature.Lifetime, i, i, new Constant<double>(290+i));
            w.Water = new(view, w.Room, Depth, 33, w.Water.Lifetime, i, i, new Tank(i * 40));
            Require(w.Air.Read(Probe).Value.X == i + 2 && w.Air.Read(Still).Value == Vector3.Zero);
            Require(w.Water.Read(Probe).Value == i / 100d && w.Temperature.Read(Probe).Value == 290 + i);
        }
        Require(view == w.View && old.Read(Probe).Value.X == 4 && w.Air.Read(Probe).Value.X == 103);
        var replacement = w.PublishWind(new(8), 1, 0, Guid.NewGuid());
        Require(old.Check(view, replacement, Wind, 0, 0) == Status.Incompatible);
        Require(At(view, null, Wind, Probe, 0, 0).Status == Status.Missing);
        Require(At(view, replacement, Wind, Probe, 0, 0).Value.X == 9);
    }

    private sealed record SavedTank(Guid SaveId, Guid History, long ViewRevision, VolumeId Owner, long Key,
        Guid Lifetime, long Revision, long Ms, double Litres)
    {
        public Observation<double> Bind(VolumeView view, Guid saveId)
        {
            if (SaveId == Guid.Empty || saveId != SaveId || History != view.History ||
                ViewRevision != view.Revision) throw new ArgumentException("Wrong save");
            return new(view, Owner, Depth, Key, Lifetime, Revision, Ms, new Tank(Litres));
        }
    }

    private static void Restore()
    {
        var w = new Workshop();
        var s = w.Water;
        var archive = (Id: Guid.NewGuid(), Structure: VolumeRegistry.Save(w.View));
        var external = JsonSerializer.SerializeToUtf8Bytes(new SavedTank(archive.Id, w.View.History, w.View.Revision,
            w.Room, s.Resource, s.Lifetime, s.Revision, s.SourceMs, ((Tank)s.Field).Litres));
        var saved = JsonSerializer.Deserialize<SavedTank>(external)!;
        var future = new Observation<double>(w.View, w.Room, Depth, 33, s.Lifetime, 2, 10, new Tank(2000));
        var a = VolumeRegistry.Load(archive.Structure).Acquire();
        var b = VolumeRegistry.Load(archive.Structure).Acquire();
        var restored = saved.Bind(a, archive.Id);
        Require(restored.Read(Probe).Value == 1.25 && future.Read(Probe).Value == .5 && a.History == b.History);
        Require(future.Check(a, future, Depth, 10, 0) == Status.Incompatible);
        Require(restored.Check(b, restored, Depth, 0, 0) == Status.Incompatible);
        Reject(() => saved.Bind(new Workshop().View, archive.Id));
        Reject(() => saved.Bind(a, Guid.NewGuid()));
        Reject(() => (saved with { Key = 22 }).Bind(a, archive.Id));
        static Reading<double> History(Observation<double>? retained) =>
            retained?.Read(Probe) ?? Reading<double>.Absent(Status.HistoryUnavailable);
        Require(History(null).Status == Status.HistoryUnavailable && History(s).Value == 1.25);
        var rebuilt = new Region<double>(restored, Basin, 500, 64, true);
        Require(rebuilt.Read(Probe, 500, true).Value == 1.25);
    }

    private static void Replay(int seed)
    {
        var w = new Workshop();
        var random = new Random(seed);
        Region<Vector3>? page = null;
        int speed = 3;
        for (int i = 2; i < 1002; i++)
        {
            switch (random.Next(7))
            {
                case 0: w.Edit(i); w.Registry.Publish(); goto case 1;
                case 1: speed = random.Next(1, 40); w.Air = w.PublishWind(new(speed), i, i); break;
                case 2: w.Registry.SetGeometry(w.Island, [new(91, i)]); w.Registry.Publish(); break;
                case 3: page = null; break;
                case 4:
                    w.Registry.Detach(w.Building, Wind.Channel);
                    Require(w.Air.Check(w.Registry.Publish(), w.Air, Wind, i, i) == Status.Incompatible);
                    w.Registry.SetChannel(w.Building, Wind.Channel, 11);
                    w.Registry.Publish();
                    goto case 1;
            }
            if (page?.Source.Check(w.View, w.Air, Wind, i, i) != Status.Available)
                page = new(w.Air, Slice, 250, 1024);
            Point p = new(random.Next(-12000,-4000), random.Next(1000,1250), random.Next(-14000,-6000));
            var expected = p.In(Breeze.Calm) ? Vector3.Zero : new Vector3(speed + (p.In(Breeze.Local) ? 1 : 0), 0, .25f);
            Require(page.Read(p).Value == expected && w.Air.Read(p).Value == expected);
        }
    }

    private sealed record Pair(VolumeView View, Region<Vector3> Page);

    private static void Concurrent()
    {
        var w = new Workshop();
        Pair pair = new(w.View, new(w.Air, Slice, 250, 1024));
        var retained = pair;
        using var barrier = new Barrier(4);
        var readers = Enumerable.Range(0, 3).Select(_ => Task.Run(() =>
        {
            for (int i = 0; i < 64; i++)
            {
                Require(barrier.SignalAndWait(TimeSpan.FromSeconds(10)));
                var copy = Volatile.Read(ref pair);
                var s = copy.Page.Source;
                Require(s.Check(copy.View, s, Wind, s.SourceMs, 0) == Status.Available);
                Require(copy.Page.Read(Probe).Value.X == s.Revision + 3 && s.Read(Still).Value == Vector3.Zero);
                Require(barrier.SignalAndWait(TimeSpan.FromSeconds(10)));
            }
        })).ToArray();
        for (int i = 2; i <= 65; i++)
        {
            if (i % 3 == 0) { w.Edit(i); w.Registry.Publish(); }
            if (i % 8 == 0) w.Air = w.PublishWind(new(i+2), i, i, Guid.NewGuid());
            else w.Air = w.PublishWind(new(i+2), i, i, w.Air.Lifetime);
            var next = new Pair(w.View, new(w.Air, Slice, 250, 1024));
            Require(barrier.SignalAndWait(TimeSpan.FromSeconds(10)));
            Volatile.Write(ref pair, next);
            Require(barrier.SignalAndWait(TimeSpan.FromSeconds(10)));
        }
        Task.WaitAll(readers);
        Require(retained.Page.Read(Probe).Value.X == 4 && pair.Page.Read(Probe).Value.X == 68);
    }
}
