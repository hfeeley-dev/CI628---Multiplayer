using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.UI;

public class LobbyManager : NetworkBehaviour

{
    [SerializeField] private GameObject startGameButton;
    [SerializeField] private int minPlayers = 2;
    [SerializeField] private int maxPlayers = 4;
    [SerializeField] private GameObject playerDisconnect;
    [SerializeField] private Image ReadyButtonImage;
    [SerializeField] private GameObject ResumeGameButton;
    [SerializeField] private GameObject AbortGameButton;
    [SerializeField] private Transform[] SpawnPoints;
    [SerializeField] private RoundManager roundManager;
    private Dictionary<ulong, int> PlayerSpawns = new Dictionary<ulong, int>();

    private NetworkVariable<bool> gameStarted = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> gamePaused = new NetworkVariable<bool>(false);
    private NetworkList<ulong> ReadyPlayers;

    public bool IsGamePaused()
    {
        return gamePaused.Value;
    }

    public bool IsMovementLocked() //checks if all players are connected and round has started 
    {
        return gamePaused.Value || (gameStarted.Value && !roundManager.IsRoundActive());
    }

    public bool canStart()
    {
        if (!IsServer)
            return false;

        int PlayerCount = NetworkManager.Singleton.ConnectedClients.Count;

        foreach (ulong PlayerID in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (!ReadyPlayers.Contains(PlayerID))
                return false;
        }

        return PlayerCount >= minPlayers && PlayerCount <= maxPlayers;
    }

    public void StartGame()
    {
        if (!IsServer)
            return;

        if (!canStart())
            return;

        if (gameStarted.Value)
            return;

        gameStarted.Value = true;
        HideStartClientRpc();
        roundManager.StartCountdown();
    }

    public void ResetPlayerPositions()
    {
        if (!IsServer)
            return;

        foreach (ulong PlayerID in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (PlayerSpawns.TryGetValue(PlayerID, out int SpawnIndex))
            {
                NetworkObject Player = NetworkManager.Singleton.ConnectedClients[PlayerID].PlayerObject;
                if (Player == null)
                    continue;

                Player.GetComponent<NetworkTransform>().SetState(SpawnPoints[SpawnIndex].position,teleportDisabled: false);
            }
        }
    }

    [ClientRpc] //Forces all clients to have the start game button disappear
    private void HideStartClientRpc()
    {
        startGameButton.SetActive(false);
        ReadyButtonImage.gameObject.SetActive(false);
    }

    private void Awake()
    {
        ReadyPlayers = new NetworkList<ulong>();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ReadyUpServerRpc(RpcParams rpcParams = default)
    {
        if (gameStarted.Value)
            return;

        ulong PlayerID = rpcParams.Receive.SenderClientId;

        if (ReadyPlayers.Contains(PlayerID))
        {
            ReadyPlayers.Remove(PlayerID);
        }
        else
        {
            ReadyPlayers.Add(PlayerID);
        }
    }

    public void ReadyUp()
    {
        Debug.Log("Ready button pressed");
        if (!IsSpawned)
            return;
        ReadyUpServerRpc();
    }

    private void ReadyPlayersChanged(NetworkListEvent<ulong> changeEvent)
    {
        UpdateReadyButton();
    }

    private void UpdateReadyButton()
    {
        ulong PlayerID = NetworkManager.Singleton.LocalClientId;

        if (ReadyPlayers.Contains(PlayerID))
        {
            ReadyButtonImage.color = Color.green;
        }
        else
        {
            ReadyButtonImage.color = Color.red;
        }
    }

    private void CanJoin( //Makes a players join request have to meet the requirements before letting them join. In this case if there a >4 players they can join 
    NetworkManager.ConnectionApprovalRequest request,
    NetworkManager.ConnectionApprovalResponse PlayerJoin)
    {
        bool lobbyFull = NetworkManager.Singleton.ConnectedClients.Count >= maxPlayers;

        if (gameStarted.Value || lobbyFull)
        {
            PlayerJoin.Approved = false;
        }
        else
        {
            PlayerJoin.Approved = false;

            for (int i = 0; i < SpawnPoints.Length; i++)
            {
                if (!PlayerSpawns.ContainsValue(i))
                {
                    PlayerSpawns[request.ClientNetworkId] = i;

                    PlayerJoin.Approved = true;
                    PlayerJoin.CreatePlayerObject = true;
                    PlayerJoin.Position = SpawnPoints[i].position;

                    break;
                }
            }
        }
    }

    private void Start()
    {
        NetworkManager.Singleton.ConnectionApprovalCallback = CanJoin;
    }

    public override void OnNetworkSpawn() //Allows the host machine to be able to run functions such as allowing a player to join a lobby or the player disconnect function
    {
        ResumeGameButton.SetActive(IsHost);
        AbortGameButton.SetActive(IsHost);

        ReadyPlayers.OnListChanged += ReadyPlayersChanged;
        UpdateReadyButton();

        if (IsServer)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += PlayerDisconnected;
        }
    }

    private void PlayerDisconnected(ulong PlayerID) //Removes disonnected player from the ready up list and player spawn points
    {
        if (!IsServer)
            return;

        PlayerSpawns.Remove(PlayerID);
        ReadyPlayers.Remove(PlayerID);

        if (gameStarted.Value)
        {
            gamePaused.Value = true;
            ShowDisconnectClientRpc();
        }
    }

    [ClientRpc] //Forces all clients to say that a player has disconnected
    private void ShowDisconnectClientRpc()
    {
        playerDisconnect.SetActive(true);
    }
    public void ResumeGame()
    {
        if (!IsHost || !gamePaused.Value)
            return;

        gamePaused.Value = false;
        HideDisconnectClientRpc();
    }

    [ClientRpc]
    private void HideDisconnectClientRpc()
    {
        playerDisconnect.SetActive(false);
    }

    public void AbortGame()
    {
        if (!IsHost || !gamePaused.Value)
            return;

        gamePaused.Value = false;
        gameStarted.Value = false;

        ReadyPlayers.Clear();

        roundManager.ResetGame();

        ReturnToLobbyClientRpc();
    }

    [ClientRpc]
    private void ReturnToLobbyClientRpc()
    {
        playerDisconnect.SetActive(false);

        startGameButton.SetActive(IsHost);
        ReadyButtonImage.gameObject.SetActive(true);

        UpdateReadyButton();
    }

}

