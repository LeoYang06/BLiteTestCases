using BLite.Core;

namespace DropOrphanCollectionsDataLossIssue;

internal static class Program
{
    private static async Task<int> Main()
    {
        Console.WriteLine($"BLite.Core Version: {typeof(DocumentDbContext).Assembly.GetName().Version}");
        Console.WriteLine($"Runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
        Console.WriteLine();

        var anyBugReproduced = false;

        anyBugReproduced |= await RunScenario1_SubsetContextSilentlyDropsCollectionsAsync();
        anyBugReproduced |= await RunScenario2_ModularContextsDestroyEachOtherAsync();

        Console.WriteLine();
        if (anyBugReproduced)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("RESULT: Issue reproduced — DocumentDbContext.DropOrphanCollections() silently dropped unregistered collections on open.");
            Console.ResetColor();
            return 1;
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("RESULT: All scenarios passed — unregistered collections were preserved.");
        Console.ResetColor();
        return 0;
    }

    private static async Task<bool> RunScenario1_SubsetContextSilentlyDropsCollectionsAsync()
    {
        Console.WriteLine("======================================================================");
        Console.WriteLine(" SCENARIO 1: Older/Subset DbContext Opens Existing DB (Read-Only)");
        Console.WriteLine("======================================================================");

        var dbPath = CreateTempDbPath("s1");
        try
        {
            await using (var full = new FullSchemaDbContext(dbPath))
            {
                await full.Photos.InsertAsync(new Photo { Id = "p1", FileName = "IMG_0001.jpg", FaceScanned = true });
                await full.Photos.InsertAsync(new Photo { Id = "p2", FileName = "IMG_0002.jpg", FaceScanned = true });
                await full.Photos.InsertAsync(new Photo { Id = "p3", FileName = "IMG_0003.jpg", FaceScanned = true });

                await full.People.InsertAsync(new Person { Id = "person_1", DisplayName = "Alice" });
                await full.People.InsertAsync(new Person { Id = "person_2", DisplayName = "Bob" });

                await full.FaceInstances.InsertAsync(new FaceInstance { Id = "f1", PhotoId = "p1", PersonId = "person_1" });
                await full.FaceInstances.InsertAsync(new FaceInstance { Id = "f2", PhotoId = "p2", PersonId = "person_1" });
                await full.FaceInstances.InsertAsync(new FaceInstance { Id = "f3", PhotoId = "p2", PersonId = "person_2" });
                await full.FaceInstances.InsertAsync(new FaceInstance { Id = "f4", PhotoId = "p3", PersonId = "person_2" });

                Console.WriteLine($"[Step 1 - FullSchemaDbContext]   Photos={await full.Photos.CountAsync()}, People={await full.People.CountAsync()}, FaceInstances={await full.FaceInstances.CountAsync()}");
            }

            // Open the same DB with a subset context (e.g., older app version or read-only diagnostic tool)
            await using (var subset = new SubsetSchemaDbContext(dbPath))
            {
                var photoCount = await subset.Photos.CountAsync();
                Console.WriteLine($"[Step 2 - SubsetSchemaDbContext] Read-only query: Photos={photoCount}");
            }

            // Reopen with the full schema context
            await using (var reopened = new FullSchemaDbContext(dbPath))
            {
                var photos = await reopened.Photos.CountAsync();
                var people = await reopened.People.CountAsync();
                var faces = await reopened.FaceInstances.CountAsync();

                var lost = people != 2 || faces != 4;
                Console.ForegroundColor = lost ? ConsoleColor.Red : ConsoleColor.Green;
                Console.WriteLine($"[Step 3 - FullSchemaDbContext]   Photos={photos} (Expected: 3), People={people} (Expected: 2), FaceInstances={faces} (Expected: 4)");
                Console.ResetColor();
                return lost;
            }
        }
        finally
        {
            CleanupDbFiles(dbPath);
        }
    }

    private static async Task<bool> RunScenario2_ModularContextsDestroyEachOtherAsync()
    {
        Console.WriteLine();
        Console.WriteLine("======================================================================");
        Console.WriteLine(" SCENARIO 2: Two Modular DbContexts Sharing One Database File");
        Console.WriteLine("======================================================================");

        var dbPath = CreateTempDbPath("s2");
        try
        {
            await using (var peopleCtx = new PeopleModuleDbContext(dbPath))
            {
                await peopleCtx.People.InsertAsync(new Person { Id = "person_1", DisplayName = "Alice" });
                await peopleCtx.People.InsertAsync(new Person { Id = "person_2", DisplayName = "Bob" });
                Console.WriteLine($"[Step 1 - PeopleModuleDbContext] Inserted People={await peopleCtx.People.CountAsync()}");
            }

            await using (var photosCtx = new SubsetSchemaDbContext(dbPath))
            {
                await photosCtx.Photos.InsertAsync(new Photo { Id = "p1", FileName = "IMG_0001.jpg", FaceScanned = false });
                Console.WriteLine($"[Step 2 - SubsetSchemaDbContext] Inserted Photos={await photosCtx.Photos.CountAsync()}");
            }

            await using (var peopleCtxAgain = new PeopleModuleDbContext(dbPath))
            {
                var people = await peopleCtxAgain.People.CountAsync();
                var lost = people != 2;
                Console.ForegroundColor = lost ? ConsoleColor.Red : ConsoleColor.Green;
                Console.WriteLine($"[Step 3 - PeopleModuleDbContext] Reopened People={people} (Expected: 2)");
                Console.ResetColor();
                return lost;
            }
        }
        finally
        {
            CleanupDbFiles(dbPath);
        }
    }

    private static string CreateTempDbPath(string prefix)
        => Path.Combine(Path.GetTempPath(), $"blite_orphan_{prefix}_{Guid.NewGuid():N}.db");

    private static void CleanupDbFiles(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        var baseName = Path.GetFileNameWithoutExtension(dbPath);
        if (dir is null) return;

        foreach (var file in Directory.GetFiles(dir, $"{baseName}.*"))
        {
            try { File.Delete(file); } catch { /* ignore cleanup failure */ }
        }
    }
}
