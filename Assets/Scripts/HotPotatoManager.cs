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
}