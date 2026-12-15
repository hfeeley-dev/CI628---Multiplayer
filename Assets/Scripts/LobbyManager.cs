using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class LobbyManager : NetworkBehaviour

{
    [SerializeField] private GameObject startGameButton;
    [SerializeField] private int minPlayers = 2;
    [SerializeField] private int maxPlayers = 4;
    [SerializeField] private GameObject playerDisconnect;
    [SerializeField] private Image ReadyButtonImage;

    private NetworkVariable<bool> gameStarted = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> gamePaused = new NetworkVariable<bool>(false);
    private NetworkList<ulong> ReadyPlayers;

    public bool IsGamePaused()
    {
        return gamePaused.Value;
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
    public void StartGame () //when the start game button is pressed it ensures that the interaction is owned by the host otherwise it does not execute
    {
        if (!IsServer)
            return;
        if (!canStart())
            return;
        if (gameStarted.Value)
            return;
        gameStarted.Value = true;
        HideStartClientRpc();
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
            PlayerJoin.Approved = true;
            PlayerJoin.CreatePlayerObject = true;
        }
    }

    private void Start()
    {
        NetworkManager.Singleton.ConnectionApprovalCallback = CanJoin;
    }

    public override void OnNetworkSpawn() //Allows the host machine to be able to run functions such as allowing a player to join a lobby or the player disconnect function
    {
        ReadyPlayers.OnListChanged += ReadyPlayersChanged;
        UpdateReadyButton();
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += PlayerDisconnected;
        }
    }

    private void PlayerDisconnected(ulong PlayerID) //Detects players that have disconnected from a game session
    {
        if (!IsServer)
            return;
        playerDisconnect.SetActive(true);

        if(gameStarted.Value)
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
}
