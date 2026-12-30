using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class HotPotatoManager : NetworkBehaviour
{
    [SerializeField] private float MinExplosionTime = 10f;
    [SerializeField] private float MaxExplosionTime = 20f;
    [SerializeField] private float PassCooldown = 1.5f;
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private RoundManager roundManager;

    private NetworkVariable<ulong> PotatoHolder = new NetworkVariable<ulong>(ulong.MaxValue);

    private List<ulong> AlivePlayers = new List<ulong>();

    private float ExplosionTimer;
    private float CooldownTimer;
    private bool GameActive = false;

    public void StartHotPotato()
    {
        if (!IsServer || GameActive)
            return;

        AlivePlayers.Clear();

        foreach (ulong PlayerID in NetworkManager.ConnectedClientsIds)
{
    AlivePlayers.Add(PlayerID);

    if (NetworkManager.ConnectedClients.TryGetValue(PlayerID, out NetworkClient Client))
    {
        Client.PlayerObject.GetComponent<PlayerSpectator>().SetSpectating(false);
    }
}

        if (AlivePlayers.Count < 2)
            return;

        SelectPotatoHolder();

        GameActive = true;
    }

    private void SelectPotatoHolder()
    {
        int RandomPlayer = Random.Range(0, AlivePlayers.Count);

        PotatoHolder.Value = AlivePlayers[RandomPlayer];

        ExplosionTimer = Random.Range(MinExplosionTime, MaxExplosionTime);

        CooldownTimer = PassCooldown;

        Debug.Log("Player " + PotatoHolder.Value + " has the potato");
    }

    public bool HasPotato(ulong PlayerID)
    {
        return PotatoHolder.Value == PlayerID;
    }

    private void FixedUpdate()
    {
        if (!IsServer || !IsSpawned || !GameActive)
            return;

        if (lobbyManager.IsGamePaused())
            return;

        ExplosionTimer -= Time.fixedDeltaTime;

        if (ExplosionTimer <= 0)
        {
            ExplodePotato();
            return;
        }

        if (CooldownTimer > 0)
        {
            CooldownTimer -= Time.fixedDeltaTime;
            return;
        }

        CheckPlayerContact();
    }

    private void ExplodePotato()
    {
        ulong EliminatedPlayer = PotatoHolder.Value;

        AlivePlayers.Remove(EliminatedPlayer);

        if (NetworkManager.ConnectedClients.TryGetValue(EliminatedPlayer, out NetworkClient Client))
        {
            if (Client.PlayerObject != null)
            {
                Client.PlayerObject.GetComponent<PlayerSpectator>().SetSpectating(true);
            }
        }

        Debug.Log("Player " + EliminatedPlayer + " has been eliminated");

        PotatoHolder.Value = ulong.MaxValue;

        if (AlivePlayers.Count == 1)
        {
            GameActive = false;

            Debug.Log("Player " + AlivePlayers[0] + " wins the round!");

            roundManager.RoundWon(AlivePlayers[0]);

            return;
        }

        if (AlivePlayers.Count > 1)
        {
            SelectPotatoHolder();
        }
    }

    private void CheckPlayerContact()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(
            PotatoHolder.Value, out NetworkClient Holder))
            return;

        if (Holder.PlayerObject == null)
            return;

        CapsuleCollider Capsule =
            Holder.PlayerObject.GetComponent<CapsuleCollider>();

        if (Capsule == null)
            return;

        Vector3 Centre = Capsule.bounds.center;
        float Radius = Capsule.bounds.extents.x;
        float Height = Capsule.bounds.extents.y - Radius;

        Vector3 Top = Centre + Vector3.up * Height;
        Vector3 Bottom = Centre - Vector3.up * Height;

        Collider[] Contacts = Physics.OverlapCapsule(
            Top, Bottom, Radius + 0.05f);

        foreach (Collider Contact in Contacts)
        {
            PlayerMovement OtherPlayer =
                Contact.GetComponentInParent<PlayerMovement>();

            if (OtherPlayer == null)
                continue;

            ulong PlayerID = OtherPlayer.OwnerClientId;

            if (PlayerID == PotatoHolder.Value)
                continue;

            if (!AlivePlayers.Contains(PlayerID))
                continue;

            PassPotato(PlayerID);
            break;
        }
    }

    private void PassPotato(ulong PlayerID)
    {
        PotatoHolder.Value = PlayerID;

        CooldownTimer = PassCooldown;

        Debug.Log("Potato passed to Player " + PlayerID);
    }
}

