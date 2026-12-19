using System;
using System.Collections.Generic;
using System.Linq;

namespace Waygate
{
    /// <summary>
    /// Unity-free core logic: naming rules and destination filtering.
    /// Kept dependency-free so it can be unit tested outside the game
    /// (see tests/Waygate.Tests).
    /// </summary>
    public partial struct WaygateInfo
    {
        public string Id;       // stable id, e.g. ZDOID rendered as "userId:id"
        public string Name;     // may be empty (unnamed => inert)
        public float X;
        public float Y;
        public float Z;
        public float RotY;      // yaw degrees, for exit facing

        public bool IsNamed
        {
            get { return !string.IsNullOrWhiteSpace(Name); }
        }

        public double DistanceTo(WaygateInfo other)
        {
            double dx = X - other.X;
            double dy = Y - other.Y;
            double dz = Z - other.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }

    public static class WaygateNames
    {
        public const int MaxNameLength = 24;

        /// <summary>Trim and collapse internal whitespace runs to one space.</summary>
        public static string Normalize(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            string[] parts = name.Trim().Split(
                new[] { ' ', '\t', '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries);
            string joined = string.Join(" ", parts);
            if (joined.Length > MaxNameLength)
            {
                joined = joined.Substring(0, MaxNameLength).TrimEnd();
            }
            return joined;
        }

        /// <summary>
        /// True if some *other* waygate already uses this name
        /// (case-insensitive, after normalization). Empty names never clash:
        /// any number of unnamed waygates may exist.
        /// </summary>
        public static bool IsDuplicate(
            IEnumerable<WaygateInfo> all, string candidate, string selfId)
        {
            string normalized = Normalize(candidate);
            return normalized.Length > 0 && 
                all.Any(info => info.Id != selfId && string.Equals(
                    Normalize(info.Name),
                    normalized,
                    StringComparison.OrdinalIgnoreCase));
        }
    }

    public static class WaygateDestinations
    {
        /// <summary>
        /// Travel options from <paramref name="source"/>: every other named
        /// waygate, nearest first. Empty result means the source is inert
        /// (unnamed, or the only named waygate in the world) — same feel as
        /// a vanilla portal without a partner.
        /// </summary>
        public static List<WaygateInfo> For(
            IEnumerable<WaygateInfo> all, WaygateInfo source)
        {
            if (!source.IsNamed)
            {
                return new List<WaygateInfo>();
            }

            return all
                .Where(info => info.Id != source.Id && info.IsNamed)
                .OrderBy(info => info.DistanceTo(source))
                .ToList();
        }

        /// <summary>True when entering this waygate should do anything.</summary>
        public static bool IsActive(
            IEnumerable<WaygateInfo> all, WaygateInfo source)
        {
            return For(all, source).Any();
        }
    }
}
