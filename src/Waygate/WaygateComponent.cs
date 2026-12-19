using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Waygate
{
    /// <summary>
    /// Behaviour for one placed Waygate. Replaces TeleportWorld on the
    /// cloned portal prefab, so vanilla tag pairing never sees it and the
    /// name namespace is fully separate.
    ///
    /// - Interact (E): rename (anyone may rename, vanilla-like).
    /// - Walk in: open the destination map, unless inert.
    /// - Inert when unnamed or when no other named waygate exists,
    ///   mirroring a vanilla portal without a partner: no map, no message,
    ///   swirl visuals off.
    /// </summary>
    public class WaygateComponent : MonoBehaviour, Hoverable, Interactable, TextReceiver
    {
        private ZNetView _nview;
        private ParticleSystem[] _particles;
        private Light[] _lights;
        private float _nextActiveCheck;
        private bool _activeVisual;

        // Arrival guard: don't reopen the map at the destination waygate
        // the moment the player materializes next to / inside its trigger.
        internal static float SuppressTriggerUntil;

        private ZDO ValidZdo =>
            _nview != null && _nview.IsValid() ? _nview.GetZDO() : null;

        public string GateName =>
            ValidZdo?.GetString(WaygateRegistry.NameZdoKey, string.Empty)
            ?? string.Empty;

        public WaygateInfo SelfInfo
        {
            get
            {
                Vector3 pos = transform.position;
                return new WaygateInfo
                {
                    Id = ValidZdo != null
                        ? WaygateRegistry.IdToString(ValidZdo.m_uid)
                        : string.Empty,
                    Name = GateName,
                    X = pos.x,
                    Y = pos.y,
                    Z = pos.z,
                    RotY = transform.rotation.eulerAngles.y,
                };
            }
        }

        private void Awake()
        {
            _nview = GetComponent<ZNetView>();
            _particles = GetComponentsInChildren<ParticleSystem>(true);
            _lights = GetComponentsInChildren<Light>(true);
            SetActiveVisual(false);
        }

        private void Update()
        {
            if (Time.time < _nextActiveCheck)
            {
                return;
            }
            _nextActiveCheck = Time.time + 2f;

            WaygateRegistry.RefreshCache();
            bool active = WaygateDestinations.IsActive(
                WaygateRegistry.Cached, SelfInfo);
            if (active != _activeVisual)
            {
                SetActiveVisual(active);
            }
        }

        private void SetActiveVisual(bool active)
        {
            _activeVisual = active;
            _particles.Where(ps => ps != null).ToList().ForEach(ps =>
            {
                if (active && !ps.isPlaying)
                {
                    ps.Play(true);
                }
                else if (!active)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            });
            _lights.Where(light => light != null).ToList()
                .ForEach(light => light.enabled = active);
        }

        // ---- Hoverable ---------------------------------------------------

        public string GetHoverName()
        {
            return "Waygate";
        }

        public float GetHoverOffset()
        {
            return 2f; // hover text height above the portal base
        }

        public string GetHoverText()
        {
            string name = GateName;
            string title = string.IsNullOrEmpty(name)
                ? "Waygate (unnamed)"
                : "Waygate: " + name;
            return title +
                   "\n[<color=yellow><b>E</b></color>] Rename";
        }

        // ---- Interactable ------------------------------------------------

        public bool Interact(Humanoid human, bool hold, bool alt)
        {
            if (hold)
            {
                return false;
            }
            if (TextInput.instance != null)
            {
                TextInput.instance.RequestText(
                    this, "Waygate name", WaygateNames.MaxNameLength);
            }
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item)
        {
            return false;
        }

        // ---- TextReceiver (rename) ----------------------------------------

        public string GetText()
        {
            return GateName;
        }

        public void SetText(string text)
        {
            if (ValidZdo == null)
            {
                return;
            }

            ZDOID id = ValidZdo.m_uid;
            WaygateRegistry.RequestRename(id, text, error =>
            {
                Player player = Player.m_localPlayer;
                if (player == null)
                {
                    return;
                }
                if (error != null)
                {
                    player.Message(MessageHud.MessageType.Center, error);
                }
                else
                {
                    string name = WaygateNames.Normalize(text);
                    player.Message(
                        MessageHud.MessageType.TopLeft,
                        string.IsNullOrEmpty(name)
                            ? "Waygate name cleared"
                            : "Waygate named \"" + name + "\"");
                    _nextActiveCheck = 0f;
                }
            });
        }

        // ---- Entry --------------------------------------------------------

        internal void OnPlayerEnter(Player player)
        {
            if (player == null || player != Player.m_localPlayer)
            {
                return;
            }
            if (Time.time < SuppressTriggerUntil || WaygateMap.IsOpen)
            {
                return;
            }
            if (string.IsNullOrEmpty(GateName))
            {
                return; // inert, like an unpaired vanilla portal
            }

            // Metal/ore block, checked before the map opens so the player
            // doesn't pick a destination and then get refused. Vanilla rule,
            // including the teleport-all world modifier handling inside
            // IsTeleportable.
            if (!player.IsTeleportable(false))
            {
                player.Message(
                    MessageHud.MessageType.Center,
                    "An item prevents you from teleporting");
                SuppressTriggerUntil = Time.time + 2f;
                return;
            }

            WaygateInfo source = SelfInfo;
            WaygateRegistry.RequestAll(all =>
            {
                List<WaygateInfo> destinations =
                    WaygateDestinations.For(all, source);
                if (!destinations.Any())
                {
                    return; // only waygate: inert, no map, no message
                }
                WaygateMap.Open(source, destinations);
            });
        }
    }

    /// <summary>
    /// Trigger volume inside the portal frame. Reuses the cloned vanilla
    /// TeleportWorldTrigger's GameObject (position, collider, layer) with
    /// the vanilla component stripped, so entry detection matches vanilla.
    /// </summary>
    public class WaygateTrigger : MonoBehaviour
    {
        private WaygateComponent _gate;

        private void Awake()
        {
            _gate = GetComponentInParent<WaygateComponent>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_gate == null)
            {
                _gate = GetComponentInParent<WaygateComponent>();
            }
            Player player = other.GetComponentInParent<Player>();
            if (_gate != null && player != null)
            {
                _gate.OnPlayerEnter(player);
            }
        }
    }
}
