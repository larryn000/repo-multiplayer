namespace MorePlayers
{
    using BepInEx;
    using BepInEx.Configuration;
    using BepInEx.Logging;
    using HarmonyLib;
    using Photon.Pun;
    using Photon.Realtime;
    using Steamworks.Data;
    using Steamworks;
    using UnityEngine;
    using System.Collections;
    using System.Threading.Tasks;

    [BepInPlugin(modGUID, modName, modVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string modGUID = "zelofi.MorePlayers";
        public const string modName = "MorePlayers";
        public const string modVersion = "1.0.2";

        private readonly Harmony harmony = new Harmony(modGUID);

        public static ConfigEntry<int> configMaxPlayers;

        public static ManualLogSource mls;

        // Tracks whether the room was open last tick so we can detect the
        // lobby→game transition (IsOpen flips false when host starts the run).
        private static bool wasRoomOpen = false;

        void Awake()
        {
            mls = BepInEx.Logging.Logger.CreateLogSource(modGUID);
            mls.LogInfo($"{modGUID} is now awake!");

            configMaxPlayers = Config.Bind(
                "General",
                "MaxPlayers",
                10,
                "The max amount of players allowed in a server"
            );

            harmony.PatchAll(typeof(TryJoiningRoomPatch));
            harmony.PatchAll(typeof(HostLobbyPatch));

            // Start background monitor that shrinks MaxPlayers to the actual
            // player count the moment the host starts the run. This fixes the
            // infinite loading screen regression introduced in the July 2025
            // R.E.P.O. update (game waits for all MaxPlayers slots to connect
            // before advancing the loading screen).
            StartCoroutine(MonitorRoom());
        }

        // ─── Coroutine: watch for lobby→game transition ────────────────────────

        private static IEnumerator MonitorRoom()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.5f);

                if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient)
                {
                    wasRoomOpen = false;
                    continue;
                }

                bool isOpenNow = PhotonNetwork.CurrentRoom.IsOpen;

                if (wasRoomOpen && !isOpenNow)
                {
                    // Room just closed — host started the run.
                    mls.LogInfo("Room closed (run started). Shrinking MaxPlayers to actual player count.");
                    TryShrinkToCurrentPlayers();
                }

                wasRoomOpen = isOpenNow;
            }
        }

        // ─── Helper: reduce room capacity to actual connected players ───────────

        private static void TryShrinkToCurrentPlayers()
        {
            if (!PhotonNetwork.IsMasterClient)
                return;

            var room = PhotonNetwork.CurrentRoom;
            if (room == null)
                return;

            int actual = room.PlayerCount;
            int newMax = Mathf.Clamp(actual, 1, 255);

            if (newMax < room.MaxPlayers)
            {
                mls.LogInfo($"Adjusting MaxPlayers: {room.MaxPlayers} → {newMax} (actual players: {actual})");
                room.MaxPlayers = newMax;
            }
        }

        // ─── Patch 1: Override room creation with configured MaxPlayers ─────────

        [HarmonyPatch(typeof(NetworkConnect), "TryJoiningRoom")]
        public class TryJoiningRoomPatch
        {
            static bool Prefix(ref string ___RoomName)
            {
                if (string.IsNullOrEmpty(___RoomName))
                {
                    mls.LogError("RoomName is null or empty, using previous method!");
                    return true;
                }

                if (configMaxPlayers.Value == 0)
                {
                    mls.LogError("The MaxPlayers config is 0, using previous method!");
                    return true;
                }

                if (NetworkConnect.instance == null)
                {
                    mls.LogError("NetworkConnect instance is null, using previous method!");
                    return true;
                }

                PhotonNetwork.JoinOrCreateRoom(
                    ___RoomName,
                    new RoomOptions { MaxPlayers = configMaxPlayers.Value },
                    TypedLobby.Default,
                    null
                );

                return false;
            }
        }

        // ─── Patch 2: Override Steam lobby creation with configured MaxPlayers ──

        [HarmonyPatch(typeof(SteamManager), "HostLobby")]
        public class HostLobbyPatch
        {
            static bool Prefix()
            {
                HostLobbyAsync();
                return false;
            }

            static async void HostLobbyAsync()
            {
                Debug.Log("Steam: Hosting lobby...");
                Lobby? lobby = await SteamMatchmaking.CreateLobbyAsync(configMaxPlayers.Value);

                if (!lobby.HasValue)
                {
                    Debug.LogError("Lobby created but not correctly instantiated.");
                    return;
                }

                lobby.Value.SetPublic();
                // Keep joinable=true during pre-game so players can join normally.
                // (v1.0.1 incorrectly set this to false, preventing late joins.)
                lobby.Value.SetJoinable(b: true);
            }
        }
    }
}
