using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace Waygate
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class WaygatePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "org.waygate.valheim";
        public const string PluginName = "Waygate";
        public const string PluginVersion = "0.1.0";

        internal static ManualLogSource Log;

        // Purple instead of vanilla portal red.
        internal static readonly Color GateColor =
            new Color(0.62f, 0.25f, 1f, 1f);

        private Harmony _harmony;
        private bool _pieceRegistered;

        private void Awake()
        {
            Log = Logger;

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();

            // Vanilla prefabs aren't loaded yet in Awake; clone on the
            // Jötunn event, then unregister so it runs once per session.
            PrefabManager.OnVanillaPrefabsAvailable += RegisterPiece;

            Log.LogInfo("Waygate loaded.");
        }

        private void Update()
        {
            WaygateRegistry.Tick();
            WaygateMap.Tick();
        }

        private void OnGUI()
        {
            WaygateMap.DrawGui();
        }

        private void RegisterPiece()
        {
            if (_pieceRegistered)
            {
                return;
            }

            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(
                WaygateRegistry.PrefabName, "portal_wood");
            if (prefab == null)
            {
                Log.LogError("Could not clone portal_wood prefab.");
                return;
            }

            StripVanillaPortalBehaviour(prefab);
            TintPurple(prefab);
            prefab.AddComponent<WaygateComponent>();

            var config = new PieceConfig
            {
                Name = "Waygate",
                Description =
                    "Step through and choose any other Waygate on the map. " +
                    "Each Waygate needs a unique name.",
                PieceTable = PieceTables.Hammer,
                Category = PieceCategories.Misc,
                CraftingStation = CraftingStations.ArtisanTable,
            };
            // Vanilla portal: 20 FineWood / 10 GreydwarfEye / 2 SurtlingCore.
            // Waygate adds Plains materials; Black Metal can't travel
            // through vanilla portals, so seeding a remote hub still costs
            // a physical haul.
            foreach ((string item, int amount) in new[]
                     {
                         ("FineWood", 20), ("GreydwarfEye", 10),
                         ("SurtlingCore", 4), ("BlackMetal", 10),
                         ("LinenThread", 10),
                     })
            {
                config.AddRequirement(item, amount);
            }

            PieceManager.Instance.AddPiece(
                new CustomPiece(prefab, false, config));

            _pieceRegistered = true;
            PrefabManager.OnVanillaPrefabsAvailable -= RegisterPiece;
            Log.LogInfo("Waygate piece registered: " +
                        WaygateRegistry.PrefabName);
        }

        /// <summary>
        /// Remove TeleportWorld (tag pairing, vanilla teleport) and swap
        /// the vanilla trigger component for ours, keeping its GameObject,
        /// collider and layer so entry detection matches vanilla.
        /// </summary>
        private static void StripVanillaPortalBehaviour(GameObject prefab)
        {
            prefab.GetComponentsInChildren<TeleportWorld>(true)
                .ToList().ForEach(DestroyImmediate);

            TeleportWorldTrigger[] triggers =
                prefab.GetComponentsInChildren<TeleportWorldTrigger>(true);
            triggers.ToList().ForEach(trigger =>
            {
                GameObject triggerObject = trigger.gameObject;
                DestroyImmediate(trigger);
                triggerObject.AddComponent<WaygateTrigger>();
            });

            if (!triggers.Any())
            {
                // Fallback if the prefab layout changes: our own volume.
                var triggerObject = new GameObject("WaygateTrigger");
                triggerObject.transform.SetParent(prefab.transform, false);
                triggerObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
                BoxCollider collider = triggerObject.AddComponent<BoxCollider>();
                collider.isTrigger = true;
                collider.size = new Vector3(1.8f, 2.6f, 0.8f);
                triggerObject.AddComponent<WaygateTrigger>();
                Log.LogWarning(
                    "portal_wood had no TeleportWorldTrigger; " +
                    "using fallback trigger volume.");
            }
        }

        private static void TintPurple(GameObject prefab)
        {
            prefab.GetComponentsInChildren<ParticleSystem>(true)
                .ToList().ForEach(ps =>
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.startColor =
                        new ParticleSystem.MinMaxGradient(GateColor);
                });

            prefab.GetComponentsInChildren<Light>(true)
                .ToList().ForEach(light => light.color = GateColor);

            prefab.GetComponentsInChildren<Renderer>(true).ToList()
                .ForEach(renderer => renderer.sharedMaterials =
                    renderer.sharedMaterials.Select(Retint).ToArray());
        }
        /// <summary>
        /// Purple clone of an emissive material (the swirl/runes);
        /// non-emissive materials (the wooden frame) pass through.
        /// Cloned so vanilla portals sharing them stay red.
        /// </summary>
        private static Material Retint(Material material)
        {
            if (material == null || !material.HasProperty("_EmissionColor") ||
                material.GetColor("_EmissionColor").maxColorComponent <= 0.01f)
            {
                return material;
            }
            var clone = new Material(material);
            clone.SetColor("_EmissionColor", GateColor * 2f);
            if (clone.HasProperty("_Color"))
            {
                clone.SetColor("_Color", GateColor);
            }
            return clone;
        }
    }
}
