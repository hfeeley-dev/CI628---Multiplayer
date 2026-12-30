using Unity.Netcode;
using UnityEngine;
using TMPro;

public class RoundManager : NetworkBehaviour
{
    [SerializeField] private int RoundsToWin = 3;
    [SerializeField] private TMP_Text CountdownText;
    [SerializeField] private int CountdownDuration = 3;
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private GameObject Eliminated;

    private NetworkVariable<int> CountdownValue = new NetworkVariable<int>(-1);

    private float CountdownTimer;
    private bool CountingDown = false;
    private NetworkVariable<bool> GameWon = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> RoundActive = new NetworkVariable<bool>(false);
    private NetworkList<int> PlayerWins;
    private NetworkList<ulong> PlayerInfo;

    public void ShowEliminated(bool State)
    {
        Eliminated.SetActive(State);
    }

    public enum Minigame
    {
        HotPotato,
        ShrinkingArena,
        Minigame3
    }

    [SerializeField] private HotPotatoManager hotPotatoManager;

    private Minigame SelectedMinigame;

    private void SelectMinigame()
{
    SelectedMinigame = Minigame.HotPotato;

    Debug.Log("Selected Minigame: " + SelectedMinigame);
}

    private void Awake()
    {
        PlayerWins = new NetworkList<int>();
        PlayerInfo = new NetworkList<ulong>();

    }

    public override void OnNetworkSpawn()
    {
        CountdownValue.OnValueChanged += UpdateCountdownText;

        if (!IsServer)
            return;

        foreach (ulong PlayerID in NetworkManager.Singleton.ConnectedClientsIds)
        {
            PlayerInfo.Add(PlayerID);
            PlayerWins.Add(0);
        }

        NetworkManager.Singleton.OnClientConnectedCallback += PlayerConnected;
    }

    private void PlayerConnected(ulong PlayerID) // Sets new join players round wins to 0
    {
        if (!IsServer)
            return;

        if (PlayerInfo.Contains(PlayerID))
            return;

        PlayerInfo.Add(PlayerID);
        PlayerWins.Add(0);
    }

    public void RoundWon(ulong PlayerID)
    {
        if (!IsServer || GameWon.Value || !RoundActive.Value)
            return;

        for (int i = 0; i < PlayerInfo.Count; i++)
        {
            if (PlayerInfo[i] == PlayerID)
            {
                RoundActive.Value = false;

                PlayerWins[i]++;

                Debug.Log("Player " + PlayerID + " has " + PlayerWins[i] + " wins");

                if (PlayerWins[i] >= RoundsToWin)
                {
                    GameWon.Value = true;

                    Debug.Log("Player " + PlayerID + " has won the game!");

                    return;
                }

                StartCountdown();

                return;
            }
        }
    }

    public bool IsGameWon() // Checks if the game has been won
    {
        return GameWon.Value;
    }

    public bool IsRoundActive() //This allows the other scripts to see if the round is active
    {
        return RoundActive.Value;
    }

    public void StartRound()
    {
        if (!IsServer || GameWon.Value || RoundActive.Value)
            return;

        RoundActive.Value = true;

        switch (SelectedMinigame)
        {
            case Minigame.HotPotato:
                hotPotatoManager.StartHotPotato();
                break;
        }
    }

    public void StartCountdown()
    {
        if (!IsServer || CountingDown || RoundActive.Value || GameWon.Value)
            return;

        lobbyManager.ResetPlayerPositions();

        SelectMinigame();

        CountdownTimer = CountdownDuration;
        CountdownValue.Value = CountdownDuration;
        CountingDown = true;
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned || lobbyManager.IsGamePaused())
            return;
        if (CountingDown)
        {
            CountdownTimer -= Time.deltaTime;

            CountdownValue.Value = Mathf.Max(0, Mathf.CeilToInt(CountdownTimer));

            if (CountdownTimer <= 0)
            {
                CountingDown = false;
                CountdownTimer = 1f;
                StartRound();
            }
        }
        else if (CountdownValue.Value == 0)
        {
            CountdownTimer -= Time.deltaTime;

            if (CountdownTimer <= 0)
            {
                CountdownValue.Value = -1;
            }
        }
    }

    private void UpdateCountdownText(int OldValue, int NewValue)
    {
        CountdownText.gameObject.SetActive(NewValue >= 0);

        if (NewValue == 0)
        {
            CountdownText.text = "GO!";
        }
        else
        {
            CountdownText.text = NewValue.ToString();
        }
    }

    public void ResetGame() // Resets the match when the host aborts
    {
        if (!IsServer)
            return;

        GameWon.Value = false;
        RoundActive.Value = false;
        CountingDown = false;
        CountdownTimer = 0f;
        CountdownValue.Value = -1;

        PlayerWins.Clear();
        PlayerInfo.Clear();

        foreach (ulong PlayerID in NetworkManager.Singleton.ConnectedClientsIds)
        {
            PlayerConnected(PlayerID);
        }
    }
}


