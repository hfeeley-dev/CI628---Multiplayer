using UnityEngine;
using Unity.Netcode;

public class PotatoIndicator : NetworkBehaviour
{
    [SerializeField] private GameObject Indicator;

    private HotPotatoManager PotatoManager;

    public override void OnNetworkSpawn()
    {
        PotatoManager = FindFirstObjectByType<HotPotatoManager>();
        Indicator.SetActive(false);
    }

    private void Update()
    {
        if (!IsSpawned || PotatoManager == null)
            return;

        Indicator.SetActive(PotatoManager.HasPotato(OwnerClientId));
    }
}