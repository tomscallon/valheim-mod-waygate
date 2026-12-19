using System;
using System.Collections.Generic;
using Waygate;

// Dependency-free checks for the core rules. Run: dotnet run --project tests/Waygate.Tests
internal static class Program
{
    private static int _failures;

    private static void Check(bool condition, string label)
    {
        Console.WriteLine((condition ? "PASS " : "FAIL ") + label);
        if (!condition)
        {
            _failures++;
        }
    }

    private static WaygateInfo Gate(string id, string name, float x, float z)
    {
        return new WaygateInfo { Id = id, Name = name, X = x, Y = 0, Z = z };
    }

    private static int Main()
    {
        // Normalization
        Check(WaygateNames.Normalize("  Home   Base ") == "Home Base",
            "normalize trims and collapses whitespace");
        Check(WaygateNames.Normalize("") == "", "empty stays empty");
        Check(WaygateNames.Normalize(null) == "", "null becomes empty");
        Check(WaygateNames.Normalize(new string('a', 40)).Length ==
              WaygateNames.MaxNameLength, "name length capped");

        var home = Gate("1:1", "Home", 0, 0);
        var plains = Gate("1:2", "Plains Farm", 3000, 0);
        var swamp = Gate("1:3", "Swamp", 500, 0);
        var unnamed = Gate("1:4", "", 100, 0);
        var all = new List<WaygateInfo> { home, plains, swamp, unnamed };

        // Uniqueness
        Check(WaygateNames.IsDuplicate(all, "home", "1:9"),
            "duplicate name rejected case-insensitively");
        Check(WaygateNames.IsDuplicate(all, "  Home ", "1:9"),
            "duplicate check normalizes first");
        Check(!WaygateNames.IsDuplicate(all, "Home", "1:1"),
            "renaming to own name is fine");
        Check(!WaygateNames.IsDuplicate(all, "", "1:9"),
            "unnamed never clashes");
        Check(!WaygateNames.IsDuplicate(all, "Mistlands", "1:9"),
            "fresh name allowed");

        // Destinations
        List<WaygateInfo> dests = WaygateDestinations.For(all, home);
        Check(dests.Count == 2, "unnamed and self excluded");
        Check(dests[0].Name == "Swamp" && dests[1].Name == "Plains Farm",
            "destinations sorted nearest first");

        // Inert cases
        Check(!WaygateDestinations.IsActive(
                new List<WaygateInfo> { home }, home),
            "only waygate is inert");
        Check(!WaygateDestinations.IsActive(all, unnamed),
            "unnamed waygate is inert");
        Check(WaygateDestinations.IsActive(all, home),
            "named waygate with peers is active");

        Console.WriteLine(_failures == 0
            ? "All checks passed."
            : _failures + " check(s) failed.");
        return _failures == 0 ? 0 : 1;
    }
}
