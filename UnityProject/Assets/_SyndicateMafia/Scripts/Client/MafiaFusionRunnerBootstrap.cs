#if PHOTON_FUSION
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using SyndicateMafia.Core;
using SyndicateMafia.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SyndicateMafia.Client
{
    /// <summary>
    /// Host/client session bootstrap for the speakeasy scene.
    /// Host mode is suitable for controlled playtests; public release should move State Authority
    /// to a trusted dedicated server and add authenticated account identity.
    /// </summary>
    public sealed class MafiaFusionRunnerBootstrap : MonoBehaviour, INetworkRunnerCallbacks
    {
        [SerializeField] private NetworkObject authorityPrefab;
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private string roomName = "NOIR-1930";
        [SerializeField, Range(7, 16)] private int maxPlayers = 16;

        private NetworkRunner runner;
        private NetworkObject authorityObject;
        private MafiaFusionAuthority authority;
        private readonly Dictionary<PlayerRef, NetworkObject> spawnedPlayers = new Dictionary<PlayerRef, NetworkObject>();
        private readonly Dictionary<PlayerRef, int> playerIds = new Dictionary<PlayerRef, int>();
        private readonly Dictionary<PlayerRef, int> seatIndexes = new Dictionary<PlayerRef, int>();
        private int nextPlayerId = 1;
        private bool connecting;
        private string connectionStatus = "NOT CONNECTED";

        public bool IsConnected => runner != null && runner.IsRunning;
        public int MaxPlayers => maxPlayers;
        public bool IsConnecting => connecting;
        public string ConnectionStatus => connecting ? "CONNECTING..." : connectionStatus;

        public void ConfigureRoom(string requestedName, int requestedCapacity)
        {
            if (connecting || IsConnected) return;
            roomName = string.IsNullOrWhiteSpace(requestedName) ? "NOIR-1930" : requestedName.Trim();
            maxPlayers = Mathf.Clamp(requestedCapacity, MafiaRoomSettings.MinimumPlayers, MafiaRoomSettings.MaximumPlayers);
        }

        public async void StartHost()
        {
            await StartSession(GameMode.Host);
        }

        public async void JoinRoom()
        {
            await StartSession(GameMode.Client);
        }

        private async Task StartSession(GameMode mode)
        {
            if (connecting || IsConnected) return;
            if (authorityPrefab == null || playerPrefab == null)
            {
                connectionStatus = "NETWORK PREFABS NOT ASSIGNED — REBUILD SCENE";
                return;
            }

            connecting = true;
            connectionStatus = mode == GameMode.Host ? "STARTING HOST..." : "JOINING ROOM...";
            var runnerObject = new GameObject("FusionNetworkRunner");
            runner = runnerObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
            var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();

            var activeScene = SceneManager.GetActiveScene();
            var sceneRef = SceneRef.FromIndex(activeScene.buildIndex);
            var sceneInfo = new NetworkSceneInfo();
            if (sceneRef.IsValid) sceneInfo.AddSceneRef(sceneRef, LoadSceneMode.Single);

            StartGameResult result;
            try
            {
                result = await runner.StartGame(new StartGameArgs
                {
                    GameMode = mode,
                    SessionName = string.IsNullOrWhiteSpace(roomName) ? "NOIR-1930" : roomName.Trim(),
                    PlayerCount = maxPlayers,
                    Scene = sceneInfo,
                    SceneManager = sceneManager
                });
            }
            catch (Exception ex)
            {
                connectionStatus = "CONNECTION ERROR: " + ex.Message;
                connecting = false;
                if (runner != null) runner.Shutdown();
                return;
            }

            connecting = false;
            if (!result.Ok)
            {
                connectionStatus = "CONNECTION FAILED: " + result.ShutdownReason;
                if (runner != null) runner.Shutdown();
                return;
            }

            connectionStatus = (mode == GameMode.Host ? "HOSTING " : "JOINED ") + runner.SessionInfo.Name;
            if (runner.IsServer) EnsureAuthority();
        }

        private void EnsureAuthority()
        {
            if (runner == null || !runner.IsServer || authority != null) return;
            authorityObject = runner.Spawn(authorityPrefab, Vector3.zero, Quaternion.identity);
            authority = authorityObject != null ? authorityObject.GetComponent<MafiaFusionAuthority>() : null;
            if (authority == null)
            {
                Debug.LogError("MafiaFusionAuthority is missing from the authority prefab.");
                return;
            }
            authority.ServerSetSettings(new MafiaRoomSettings
            {
                MaxPlayers = maxPlayers,
                IndividualTurnSeconds = 60,
                GroupDebateSeconds = 60,
                VotingSeconds = 30,
                NightSeconds = 30,
                AllowSkipVote = true
            });
        }

        private void SpawnPlayer(NetworkRunner currentRunner, PlayerRef player)
        {
            if (!currentRunner.IsServer || spawnedPlayers.ContainsKey(player)) return;
            EnsureAuthority();
            if (authority == null)
            {
                currentRunner.Disconnect(player);
                return;
            }

            int seatIndex = FindNextSeat();
            if (seatIndex < 0)
            {
                Debug.LogWarning("Room is full: no free seat remains.");
                currentRunner.Disconnect(player);
                return;
            }

            int playerId = nextPlayerId++;
            MafiaSeatAvatar seat = FindSeat(seatIndex);
            Vector3 position = seat != null ? seat.transform.position : Vector3.zero;
            Quaternion rotation = seat != null ? seat.transform.rotation : Quaternion.identity;

            NetworkObject networkObject = currentRunner.Spawn(playerPrefab, position, rotation, player);
            if (networkObject == null) return;
            var playerObject = networkObject.GetComponent<MafiaPlayerNetworkObject>();
            if (playerObject == null ||
                !authority.ServerRegisterPlayer(player, playerId, seatIndex, playerObject))
            {
                currentRunner.Despawn(networkObject);
                currentRunner.Disconnect(player);
                return;
            }

            currentRunner.SetPlayerObject(player, networkObject);
            spawnedPlayers.Add(player, networkObject);
            playerIds.Add(player, playerId);
            seatIndexes.Add(player, seatIndex);
        }

        private int FindNextSeat()
        {
            for (int i = 0; i < maxPlayers; i++)
            {
                bool occupied = false;
                foreach (var pair in seatIndexes)
                    if (pair.Value == i) { occupied = true; break; }
                if (!occupied) return i;
            }
            return -1;
        }

        private static MafiaSeatAvatar FindSeat(int seatIndex)
        {
            var seats = FindSeatAvatars();
            foreach (var seat in seats)
                if (seat != null && seat.SeatIndex == seatIndex) return seat;
            return null;
        }

        private static MafiaSeatAvatar[] FindSeatAvatars()
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindObjectsByType<MafiaSeatAvatar>(FindObjectsSortMode.None);
#else
            return UnityEngine.Object.FindObjectsOfType<MafiaSeatAvatar>();
#endif
        }

        private void OnGUI()
        {
            // The Operations Dashboard owns both the Home and connected Lobby screens.
            if (FindObjectOfType<MafiaOperationsDashboard>() != null) return;

            if (IsConnected)
            {
                // The installed Operations Dashboard owns the connected lobby presentation.
                if (FindObjectOfType<MafiaOperationsDashboard>() == null || FindObjectOfType<MafiaFusionAuthority>() == null)
                    GUI.Box(new Rect(18, 140, 330, 58), connectionStatus);
                return;
            }

            GUI.Box(new Rect(18, 140, 350, 190), "PHOTON FUSION • ROOM CONNECTION");
            GUI.Label(new Rect(34, 174, 100, 24), "ROOM NAME");
            roomName = GUI.TextField(new Rect(130, 174, 218, 26), roomName);
            GUI.Label(new Rect(34, 206, 100, 24), "MAX PLAYERS");
            string countText = GUI.TextField(new Rect(130, 206, 218, 26), maxPlayers.ToString());
            if (int.TryParse(countText, out int parsedCount)) maxPlayers = Mathf.Clamp(parsedCount, MafiaRoomSettings.MinimumPlayers, MafiaRoomSettings.MaximumPlayers);
            if (GUI.Button(new Rect(34, 244, 148, 38), "CREATE ROOM"))
                StartHost();
            if (GUI.Button(new Rect(198, 244, 150, 38), "JOIN ROOM"))
                JoinRoom();
            GUI.Label(new Rect(34, 290, 310, 28), connecting ? "CONNECTING..." : connectionStatus);
        }

        public void OnPlayerJoined(NetworkRunner currentRunner, PlayerRef player)
        {
            if (currentRunner.IsServer) SpawnPlayer(currentRunner, player);
        }

        public void OnPlayerLeft(NetworkRunner currentRunner, PlayerRef player)
        {
            if (currentRunner.IsServer && authority != null) authority.ServerUnregisterPlayer(player);
            if (spawnedPlayers.TryGetValue(player, out var obj))
            {
                currentRunner.Despawn(obj);
                spawnedPlayers.Remove(player);
            }
            playerIds.Remove(player);
            seatIndexes.Remove(player);
        }

        public void OnShutdown(NetworkRunner currentRunner, ShutdownReason shutdownReason)
        {
            connectionStatus = "DISCONNECTED: " + shutdownReason;
            connecting = false;
            runner = null;
            authority = null;
            authorityObject = null;
            spawnedPlayers.Clear();
            playerIds.Clear();
            seatIndexes.Clear();
            if (currentRunner != null) Destroy(currentRunner.gameObject);
        }

        public void OnConnectedToServer(NetworkRunner currentRunner) { connectionStatus = "CONNECTED"; }
        public void OnConnectFailed(NetworkRunner currentRunner, NetAddress remoteAddress, NetConnectFailedReason reason) { connectionStatus = "CONNECT FAILED: " + reason; }
        public void OnConnectRequest(NetworkRunner currentRunner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { request.Accept(); }
        public void OnCustomAuthenticationResponse(NetworkRunner currentRunner, Dictionary<string, object> data) { }
        public void OnDisconnectedFromServer(NetworkRunner currentRunner, NetDisconnectReason reason) { connectionStatus = "DISCONNECTED: " + reason; }
        public void OnHostMigration(NetworkRunner currentRunner, HostMigrationToken hostMigrationToken) { connectionStatus = "HOST MIGRATION NOT CONFIGURED"; }
        public void OnInput(NetworkRunner currentRunner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner currentRunner, PlayerRef player, NetworkInput input) { }
        public void OnObjectEnterAOI(NetworkRunner currentRunner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectExitAOI(NetworkRunner currentRunner, NetworkObject obj, PlayerRef player) { }
        public void OnReliableDataProgress(NetworkRunner currentRunner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnReliableDataReceived(NetworkRunner currentRunner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnSceneLoadDone(NetworkRunner currentRunner) { }
        public void OnSceneLoadStart(NetworkRunner currentRunner) { }
        public void OnSessionListUpdated(NetworkRunner currentRunner, List<SessionInfo> sessionList) { }
        public void OnUserSimulationMessage(NetworkRunner currentRunner, SimulationMessagePtr message) { }
    }
}
#endif