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
            config.AddRequirement("FineWood", 20);
            config.AddRequirement("GreydwarfEye", 10);
            config.AddRequirement("SurtlingCore", 4);
            config.AddRequirement("BlackMetal", 10);
            config.AddRequirement("LinenThread", 10);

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
            foreach (TeleportWorld tw in
                     prefab.GetComponentsInChildren<TeleportWorld>(true))
            {
                DestroyImmediate(tw);
            }

            bool triggerPlaced = false;
            foreach (TeleportWorldTrigger trigger in
                     prefab.GetComponentsInChildren<TeleportWorldTrigger>(true))
            {
                GameObject triggerObject = trigger.gameObject;
                DestroyImmediate(trigger);
                triggerObject.AddComponent<WaygateTrigger>();
                triggerPlaced = true;
            }

            if (!triggerPlaced)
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
            foreach (ParticleSystem ps in
                     prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor =
                    new ParticleSystem.MinMaxGradient(GateColor);
            }

            foreach (Light light in prefab.GetComponentsInChildren<Light>(true))
            {
                light.color = GateColor;
            }

            // Only retint emissive materials (the swirl/runes), not the
            // wooden frame. Materials are cloned first so vanilla portals
            // sharing them stay red.
            foreach (Renderer renderer in
                     prefab.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null || !material.HasProperty("_EmissionColor"))
                    {
                        continue;
                    }
                    Color emission = material.GetColor("_EmissionColor");
                    if (emission.maxColorComponent <= 0.01f)
                    {
                        continue;
                    }
                    var clone = new Material(material);
                    clone.SetColor("_EmissionColor", GateColor * 2f);
                    if (clone.HasProperty("_Color"))
                    {
                        clone.SetColor("_Color", GateColor);
                    }
                    materials[i] = clone;
                }
                renderer.sharedMaterials = materials;
            }
        }
    }
}
