using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Waygate
{
    /// <summary>
    /// Source of truth for "which waygates exist".
    ///
    /// Why this is not just a local ZDO query: on a dedicated server a client
    /// is only sent ZDOs near its own position, so distant waygates simply
    /// do not exist in the client's ZDOMan. The server therefore owns the
    /// registry and answers list requests over routed RPC. In single player
    /// / as host, the local ZDOMan is complete and no RPC is needed.
    ///
    /// Rename also goes through the server so name uniqueness is validated
    /// against the full registry, not the client's partial view.
    /// </summary>
    internal static class WaygateRegistry
    {
        public const string PrefabName = "piece_waygate";
        public const string NameZdoKey = "waygate_name";

        private const string RpcRequestList = "Waygate_RequestList";
        private const string RpcList = "Waygate_List";
        private const string RpcRenameRequest = "Waygate_RenameRequest";
        private const string RpcRenameResult = "Waygate_RenameResult";

        private static readonly List<WaygateInfo> Cache = new List<WaygateInfo>();
        private static bool _rpcRegistered;
        private static Action<List<WaygateInfo>> _pendingListCallback;
        private static float _pendingListDeadline;

        public static IReadOnlyList<WaygateInfo> Cached
        {
            get { return Cache; }
        }

        private static bool IsServer
        {
            get { return ZNet.instance != null && ZNet.instance.IsServer(); }
        }

        /// <summary>Call from plugin Update; registers RPCs once per session.</summary>
        public static void Tick()
        {
            if (ZRoutedRpc.instance == null)
            {
                _rpcRegistered = false;
                return;
            }

            if (!_rpcRegistered)
            {
                ZRoutedRpc.instance.Register(RpcRequestList,
                    new Action<long>(OnRequestList));
                ZRoutedRpc.instance.Register<ZPackage>(RpcList,
                    new Action<long, ZPackage>(OnList));
                ZRoutedRpc.instance.Register<ZPackage>(RpcRenameRequest,
                    new Action<long, ZPackage>(OnRenameRequest));
                ZRoutedRpc.instance.Register<string>(RpcRenameResult,
                    new Action<long, string>(OnRenameResult));
                _rpcRegistered = true;
                WaygatePlugin.Log.LogInfo("Waygate RPCs registered.");
            }

            if (_pendingListCallback != null && Time.time > _pendingListDeadline)
            {
                // Server never answered (mod missing server-side, etc.).
                // Fall back to whatever we already know rather than hang.
                WaygatePlugin.Log.LogWarning(
                    "Waygate list request timed out; using cached registry.");
                Action<List<WaygateInfo>> callback = _pendingListCallback;
                _pendingListCallback = null;
                callback(new List<WaygateInfo>(Cache));
            }
        }

        /// <summary>
        /// Get the full registry. Synchronous on host/single player;
        /// RPC round-trip on a client. Callback always fires exactly once.
        /// </summary>
        public static void RequestAll(Action<List<WaygateInfo>> callback)
        {
            if (IsServer || ZNet.instance == null)
            {
                List<WaygateInfo> all = CollectFromZdoMan();
                ReplaceCache(all);
                callback(all);
                return;
            }

            _pendingListCallback = callback;
            _pendingListDeadline = Time.time + 5f;
            // Targetless overload routes to the server.
            ZRoutedRpc.instance.InvokeRoutedRPC(RpcRequestList);
        }

        /// <summary>Best-effort refresh of the cache for hover/active checks.</summary>
        public static void RefreshCache()
        {
            if (IsServer)
            {
                ReplaceCache(CollectFromZdoMan());
            }
            // Clients refresh on demand (RequestAll) to avoid RPC spam;
            // hover text may briefly use a stale destination count.
        }

        public static void RequestRename(
            ZDOID id, string newName, Action<string> onResult)
        {
            string normalized = WaygateNames.Normalize(newName);

            if (IsServer || ZNet.instance == null)
            {
                string error = ApplyRename(id, normalized);
                onResult(error);
                return;
            }

            _pendingRenameCallback = onResult;
            var pkg = new ZPackage();
            pkg.Write(id.UserID);
            pkg.Write(id.ID);
            pkg.Write(normalized);
            ZRoutedRpc.instance.InvokeRoutedRPC(RpcRenameRequest, pkg);
        }

        private static Action<string> _pendingRenameCallback;

        // ---- server side -------------------------------------------------

        private static void OnRequestList(long sender)
        {
            if (!IsServer)
            {
                return;
            }

            List<WaygateInfo> all = CollectFromZdoMan();
            ReplaceCache(all);

            var pkg = new ZPackage();
            pkg.Write(all.Count);
            foreach (WaygateInfo info in all)
            {
                pkg.Write(info.Id);
                pkg.Write(info.Name ?? string.Empty);
                pkg.Write(info.X);
                pkg.Write(info.Y);
                pkg.Write(info.Z);
                pkg.Write(info.RotY);
            }
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, RpcList, pkg);
        }

        private static void OnRenameRequest(long sender, ZPackage pkg)
        {
            if (!IsServer || pkg == null)
            {
                return;
            }

            long userId = pkg.ReadLong();
            uint id = pkg.ReadUInt();
            string newName = pkg.ReadString();
            string error = ApplyRename(new ZDOID(userId, id), newName);
            ZRoutedRpc.instance.InvokeRoutedRPC(
                sender, RpcRenameResult, error ?? string.Empty);
        }

        /// <summary>Returns null on success, error message otherwise.</summary>
        private static string ApplyRename(ZDOID id, string newName)
        {
            List<WaygateInfo> all = CollectFromZdoMan();
            string selfId = IdToString(id);

            if (WaygateNames.IsDuplicate(all, newName, selfId))
            {
                return "A Waygate named \"" + newName + "\" already exists.";
            }

            ZDO zdo = ZDOMan.instance != null
                ? ZDOMan.instance.GetZDO(id)
                : null;
            if (zdo == null)
            {
                return "That Waygate no longer exists.";
            }

            zdo.Set(NameZdoKey, newName);
            ForceSend(zdo);
            RefreshCache();
            return null;
        }

        // ---- client side -------------------------------------------------

        private static void OnList(long sender, ZPackage pkg)
        {
            if (pkg == null || sender != ZRoutedRpc.instance.GetServerPeerID())
            {
                return;
            }

            int count = pkg.ReadInt();
            var all = new List<WaygateInfo>(count);
            for (int i = 0; i < count; i++)
            {
                all.Add(new WaygateInfo
                {
                    Id = pkg.ReadString(),
                    Name = pkg.ReadString(),
                    X = pkg.ReadSingle(),
                    Y = pkg.ReadSingle(),
                    Z = pkg.ReadSingle(),
                    RotY = pkg.ReadSingle(),
                });
            }
            ReplaceCache(all);

            if (_pendingListCallback != null)
            {
                Action<List<WaygateInfo>> callback = _pendingListCallback;
                _pendingListCallback = null;
                callback(all);
            }
        }

        private static void OnRenameResult(long sender, string error)
        {
            if (_pendingRenameCallback == null)
            {
                return;
            }
            Action<string> callback = _pendingRenameCallback;
            _pendingRenameCallback = null;
            callback(string.IsNullOrEmpty(error) ? null : error);
        }

        // ---- ZDO collection ----------------------------------------------

        public static string IdToString(ZDOID id)
        {
            return id.UserID + ":" + id.ID;
        }

        /// <summary>
        /// Enumerate every waygate ZDO known to this peer. Complete on the
        /// server/host; partial (nearby only) on a client — which is why
        /// clients ask the server instead of calling this directly.
        ///
        /// Verified against Valheim 1.0.22 reference assemblies:
        /// ZDOMan.m_objectsByID holds every ZDO; GetAllZDOsWithPrefab no
        /// longer exists (only an iterative variant).
        /// </summary>
        public static List<WaygateInfo> CollectFromZdoMan()
        {
            var result = new List<WaygateInfo>();
            if (ZDOMan.instance == null)
            {
                return result;
            }

            int prefabHash = PrefabName.GetStableHashCode();
            foreach (ZDO zdo in EnumerateZdos(prefabHash))
            {
                Vector3 pos = zdo.GetPosition();
                result.Add(new WaygateInfo
                {
                    Id = IdToString(zdo.m_uid),
                    Name = zdo.GetString(NameZdoKey, string.Empty),
                    X = pos.x,
                    Y = pos.y,
                    Z = pos.z,
                    RotY = zdo.GetRotation().eulerAngles.y,
                });
            }
            return result;
        }

        private static IEnumerable<ZDO> EnumerateZdos(int prefabHash)
        {
            // Scan the id->ZDO dictionary (m_objectsByID) via reflection so
            // field visibility doesn't matter. Complete on server/host.
            FieldInfo field = typeof(ZDOMan).GetField(
                "m_objectsByID",
                BindingFlags.NonPublic | BindingFlags.Public |
                BindingFlags.Instance);
            if (field?.GetValue(ZDOMan.instance) is IDictionary dict)
            {
                foreach (DictionaryEntry entry in dict)
                {
                    if (entry.Value is ZDO zdo && zdo.GetPrefab() == prefabHash)
                    {
                        yield return zdo;
                    }
                }
            }
        }

        private static void ForceSend(ZDO zdo)
        {
            // ZDO.Set marks the object dirty for its owner; when the server
            // edits a client-owned ZDO we nudge replication explicitly if
            // the API is present.
            MethodInfo force = typeof(ZDOMan).GetMethod(
                "ForceSendZDO",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(ZDOID) },
                null);
            force?.Invoke(ZDOMan.instance, new object[] { zdo.m_uid });
        }

        private static void ReplaceCache(List<WaygateInfo> all)
        {
            Cache.Clear();
            Cache.AddRange(all);
        }
    }
}
