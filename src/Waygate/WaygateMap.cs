using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Waygate
{
    /// <summary>
    /// Destination selection.
    ///
    /// Opens the large map centered on the source waygate and drops a named
    /// pin on every destination — including in unexplored fog, same as
    /// travelling through a regular portal to somewhere you've never been.
    /// Pins are unsaved (save: false) and removed on close.
    ///
    /// Selection in this scaffold is a clickable list overlay (nearest
    /// first). Milestone 2 replaces it with clicking the pins themselves;
    /// that needs Minimap click internals verified against the current
    /// game version, so it is deliberately not guessed at here.
    /// </summary>
    internal static class WaygateMap
    {
        private static readonly List<Minimap.PinData> Pins =
            new List<Minimap.PinData>();
        private static List<WaygateInfo> _destinations;
        private static WaygateInfo _source;

        public static bool IsOpen { get; private set; }

        public static void Open(WaygateInfo source, List<WaygateInfo> destinations)
        {
            if (Minimap.instance == null || destinations.Count == 0)
            {
                return;
            }

            Close(); // clear any stale state
            _source = source;
            _destinations = destinations;
            IsOpen = true;

            Pins.AddRange(destinations
                .Select(dest => Minimap.instance.AddPin(
                    Pos(dest),
                    Minimap.PinType.Icon3,
                    dest.Name,
                    false,  // save: never persist these pins
                    false)) // isChecked
                .Where(pin => pin != null));

            // ShowPointOnMap opens the large map; temporarily clear the
            // no-map flag so waygates still work in nomap worlds, matching
            // how other portal-map mods handle it.
            bool noMap = Game.m_noMap;
            Game.m_noMap = false;
            Minimap.instance.ShowPointOnMap(Pos(source));
            Game.m_noMap = noMap;
        }

        /// <summary>Call from plugin Update: map closed => cancel.</summary>
        public static void Tick()
        {
            if (IsOpen && Minimap.instance != null && !Minimap.IsOpen())
            {
                Close();
            }
        }

        private static Vector3 Pos(WaygateInfo info) =>
            new Vector3(info.X, info.Y, info.Z);

        /// <summary>IMGUI destination list; call from plugin OnGUI.</summary>
        public static void DrawGui()
        {
            if (!IsOpen || _destinations == null)
            {
                return;
            }

            const float width = 280f;
            float height = 64f + _destinations.Count * 34f;
            var rect = new Rect(
                (Screen.width - width) / 2f,
                Screen.height * 0.18f,
                width,
                height);

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label("Travel to…");
            foreach (WaygateInfo dest in _destinations)
            {
                double distance = dest.DistanceTo(_source);
                if (GUILayout.Button(
                        dest.Name + "  (" + distance.ToString("0") + "m)"))
                {
                    Travel(dest);
                    break;
                }
            }
            if (GUILayout.Button("Cancel"))
            {
                CloseAndShrinkMap();
            }
            GUILayout.EndArea();
        }

        private static void Travel(WaygateInfo dest)
        {
            Player player = Player.m_localPlayer;
            CloseAndShrinkMap();
            if (player == null)
            {
                return;
            }

            Quaternion rot = Quaternion.Euler(0f, dest.RotY, 0f);
            Vector3 pos = Pos(dest)
                          + rot * Vector3.forward * 2f
                          + Vector3.up * 0.5f;

            // Don't let the destination trigger reopen the map on arrival.
            WaygateComponent.SuppressTriggerUntil = Time.time + 3f;
            player.TeleportTo(pos, rot, true);
            WaygatePlugin.Log.LogInfo(
                "Waygate travel: " + _source.Name + " -> " + dest.Name);
        }

        private static void CloseAndShrinkMap()
        {
            Close();
            Minimap.instance?.SetMapMode(Minimap.MapMode.Small);
        }

        private static void Close()
        {
            if (Minimap.instance != null)
            {
                Pins.ForEach(Minimap.instance.RemovePin);
            }
            Pins.Clear();
            _destinations = null;
            IsOpen = false;
        }
    }
}
