using UnityEngine;
using Unity.Netcode;

public class PlayerSpectator : NetworkBehaviour
{
    private NetworkVariable<bool> Spectating =
        new NetworkVariable<bool>(false);

    [SerializeField] private MeshRenderer PlayerRenderer;

    private RigidbodyConstraints OriginalConstraints;

    private void Awake()
    {
        OriginalConstraints = GetComponent<Rigidbody>().constraints;
    }

    public override void OnNetworkSpawn()
    {
        Spectating.OnValueChanged += UpdateSpectator;

        UpdateSpectator(false, Spectating.Value);
    }

    public override void OnNetworkDespawn()
    {
        Spectating.OnValueChanged -= UpdateSpectator;
    }

    public void SetSpectating(bool State)
    {
        if (!IsServer)
            return;

        Spectating.Value = State;
    }

    private void UpdateSpectator(bool OldValue, bool NewValue)
    {
        PlayerRenderer.enabled = !NewValue;
        GetComponent<CapsuleCollider>().enabled = !NewValue;

        if (IsOwner)
        {
            FindFirstObjectByType<RoundManager>().ShowEliminated(NewValue);

            GetComponent<PlayerMovement>().enabled = !NewValue;

            if (NewValue)
            {
                GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
            }
            else
            {
                GetComponent<Rigidbody>().constraints = OriginalConstraints;
            }
        }
    }
}