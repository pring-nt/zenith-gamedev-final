using UnityEngine;

public class SwordPickup : MonoBehaviour
{
    public SwordController player;
    public GameObject prompt;
    public float pickupRange = 2.5f;

    private PlayerInput input;

    private void Start()
    {
        input = player.GetComponent<PlayerInput>();

        if (prompt != null)
            prompt.SetActive(false);
    }

    private void Update()
    {
        float sqrDistance = (player.transform.position - transform.position).sqrMagnitude;
        bool inRange = sqrDistance <= pickupRange * pickupRange;

        if (prompt != null)
            prompt.SetActive(inRange);

        if (inRange && input.InteractPressed)
        {
            player.Equip();
            gameObject.SetActive(false);
        }
    }
}