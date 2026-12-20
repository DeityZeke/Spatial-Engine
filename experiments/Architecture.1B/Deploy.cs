#if ONLY_MATH
Console.WriteLine(Boundary.Ops.CheckedEnd(-1,125));
#elif ONLY_NEXT
Console.WriteLine(new Spatial.Next.OccupancyWorld().Acquire().Mask(new(-16,0,0)));
#elif ONLY_CORE
Console.WriteLine(new SpatialLab.OccupancyWorld(new(5,5,5,5)).Acquire().GetCell(new(-16,0,0)));
#else
Console.WriteLine(new Spatial.Next.OccupancyWorld().Acquire().Mask(new(-16,0,0)));
Console.WriteLine(new SpatialLab.OccupancyWorld(new(5,5,5,5)).Acquire().GetCell(new(-16,0,0)));
#endif
