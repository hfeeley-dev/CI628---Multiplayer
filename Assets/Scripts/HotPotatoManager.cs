using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class HotPotatoManager : NetworkBehaviour
{
    [SerializeField] private float MinExplosionTime = 10f;
    [SerializeField] private float MaxExplosionTime = 20f;
    [SerializeField] private float PassCooldown = 1.5f;

    private NetworkVariable<ulong> PotatoHolder =
        new NetworkVariable<ulong>(ulong.MaxValue);

    private List<ulong> AlivePlayers = new List<ulong>();

    private float ExplosionTimer;
    private float CooldownTimer;
    private bool GameActive = false;

    public void StartHotPotato()
    {
        if (!IsServer || GameActive)
            return;

        AlivePlayers.Clear();

        foreach (ulong PlayerID in NetworkManager.Singleton.ConnectedClientsIds)
        {
            AlivePlayers.Add(PlayerID);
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
}

