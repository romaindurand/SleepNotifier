using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.Rendering;

namespace SleepNotifier
{
    [BepInPlugin(Guid, "SleepNotifier", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "fr.romaindurand.sleepnotifier";
        private const string Version = "1.0.0";
        private const string SnapshotRpc = Guid + ".sleepers.v1";
        private const float SampleInterval = 0.2f;

        private readonly SleepTracker<ZDOID> _tracker = new SleepTracker<ZDOID>();
        private readonly Dictionary<ZDOID, string> _sleepers = new Dictionary<ZDOID, string>();
        private ZNet _network;
        private ZRpc _serverRpc;
        private Player _player;
        private SEMan _statusOwner;
        private SleepStatusEffect _statusTemplate;
        private float _nextSample;

        private void Awake()
        {
            Logger.LogInfo($"SleepNotifier {Info.Metadata.Version} loaded ({Info.Metadata.GUID}).");
        }

        private void Update()
        {
            ZNet network = ZNet.instance;
            if (!ReferenceEquals(network, _network))
            {
                SetServerRpc(null);
                _tracker.Reset();
                _nextSample = 0;
                _network = network;
            }

            Player player = Player.m_localPlayer;
            if (!ReferenceEquals(player, _player))
            {
                ClearStatus();
                _player = player;
            }

            if (!network)
                return;

            if (!network.IsServer())
            {
                SetServerRpc(network.GetServerPeer()?.m_rpc);
                return;
            }

            ZDOMan objects = ZDOMan.instance;
            if (objects == null || Time.unscaledTime < _nextSample)
                return;

            _nextSample = Time.unscaledTime + SampleInterval;
            SampleServer(network, objects);
        }

        private void SampleServer(ZNet network, ZDOMan objects)
        {
            _sleepers.Clear();
            int total = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ? 0 : 1;
            if (_player && _player.InBed())
                _sleepers[_player.GetZDOID()] = _player.GetPlayerName();

            List<ZNetPeer> peers = network.GetConnectedPeers();
            foreach (ZNetPeer peer in peers)
            {
                if (!peer.IsReady())
                    continue;

                total++;
                ZDO character = objects.GetZDO(peer.m_characterID);
                if (character != null && character.GetBool(ZDOVars.s_inBed))
                    _sleepers[peer.m_characterID] = peer.m_playerName;
            }

            if (!_tracker.Update(_sleepers.Keys))
                return;

            var snapshot = new ZPackage();
            snapshot.Write(total);
            snapshot.Write(_sleepers.Count);
            foreach (KeyValuePair<ZDOID, string> sleeper in _sleepers)
            {
                snapshot.Write(sleeper.Key);
                snapshot.Write(_tracker.JustEntered(sleeper.Key));
                snapshot.Write(sleeper.Value ?? "");
            }

            foreach (ZNetPeer peer in peers)
            {
                if (peer.IsReady())
                    peer.m_rpc.Invoke(SnapshotRpc, snapshot);
            }

            // A listen host has no server connection of its own.
            snapshot.SetPos(0);
            ShowSnapshot(snapshot);
        }

        private void SetServerRpc(ZRpc rpc)
        {
            if (ReferenceEquals(rpc, _serverRpc))
                return;

            _serverRpc?.Unregister(SnapshotRpc);
            _serverRpc = rpc;
            _serverRpc?.Register<ZPackage>(SnapshotRpc, ReceiveSnapshot);
            ClearStatus();
        }

        private void ReceiveSnapshot(ZRpc rpc, ZPackage snapshot)
        {
            if (ReferenceEquals(rpc, _serverRpc))
                ShowSnapshot(snapshot);
        }

        private void ShowSnapshot(ZPackage snapshot)
        {
            Player player = Player.m_localPlayer;
            MessageHud hud = MessageHud.instance;
            if (!player || !hud || !ReferenceEquals(player, _player))
                return;

            ZDOID local = player.GetZDOID();
            if (local.IsNone())
                return;

            int total = snapshot.ReadInt();
            int waiting = snapshot.ReadInt();
            if (waiting < 0 || waiting > total)
                return;

            bool anotherPlayerInBed = false;
            string fraction = string.Format(CultureInfo.InvariantCulture, "{0}/{1}", waiting, total);
            for (int i = 0; i < waiting; i++)
            {
                ZDOID sleeper = snapshot.ReadZDOID();
                bool justEntered = snapshot.ReadBool();
                string playerName = snapshot.ReadString();
                if (sleeper == local)
                    continue;

                anotherPlayerInBed = true;
                if (!justEntered)
                    continue;

                SleepStatusEffect appearance = GetStatusTemplate();
                string name = DisplayName(playerName);
                hud.ShowMessage(MessageHud.MessageType.TopLeft,
                    $"{name} just got into bed. Waiting to sleep ({fraction}).", 0, appearance.m_icon);

                _statusOwner = player.GetSEMan();
                var effect = (SleepStatusEffect)(_statusOwner.GetStatusEffect(appearance)
                    ?? _statusOwner.AddStatusEffect(appearance));
                if (effect)
                    effect.Fraction = fraction;
            }

            if (!anotherPlayerInBed)
                ClearStatus();
        }

        private static string DisplayName(string name)
        {
            // The native message path localizes dollar keys and renders rich text.
            name = name.Replace("<", "").Replace(">", "").Replace("$", "")
                .Replace('\r', ' ').Replace('\n', ' ').Trim();
            return name.Length == 0 ? "A player" : name;
        }

        private SleepStatusEffect GetStatusTemplate()
        {
            if (_statusTemplate)
                return _statusTemplate;

            using (Stream image = typeof(Plugin).Assembly.GetManifestResourceStream("SleepNotifier.sleep-status.png"))
            using (var buffer = new MemoryStream())
            {
                image.CopyTo(buffer);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                // Select the byte[] overload explicitly for .NET Framework and Unity 6.
                var loadImage = typeof(ImageConversion).GetMethod(nameof(ImageConversion.LoadImage),
                    new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                loadImage.Invoke(null, new object[] { texture, buffer.ToArray(), true });
                _statusTemplate = ScriptableObject.CreateInstance<SleepStatusEffect>();
                _statusTemplate.name = Guid;
                _statusTemplate.m_name = "Sleep";
                _statusTemplate.m_icon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }

            return _statusTemplate;
        }

        private void ClearStatus()
        {
            if (_statusOwner != null && _statusTemplate)
                _statusOwner.RemoveStatusEffect(_statusTemplate, true);

            _statusOwner = null;
        }

        private void OnDestroy()
        {
            SetServerRpc(null);
            ClearStatus();
            if (!_statusTemplate)
                return;

            Destroy(_statusTemplate.m_icon.texture);
            Destroy(_statusTemplate.m_icon);
            Destroy(_statusTemplate);
        }
    }
}
