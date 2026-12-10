using UnityEngine;

public class SwordPickup : MonoBehaviour
{
    public SwordController player;
    public GameObject prompt;
    public string promptMessage = "[E] Pick Up Sword";
    public float pickupRange = 2.5f;

    private PlayerInput input;

    private void Start()
    {
        if (player == null)
            player = FindAnyObjectByType<SwordController>();

        if (player != null)
            input = player.GetComponent<PlayerInput>();

        if (prompt != null)
            prompt.SetActive(false);
    }

    private void OnDisable()
    {
        InteractPromptUI.Hide(this);
    }

    private void Update()
    {
        if (player == null || input == null) return;

        float sqrDistance = (player.transform.position - transform.position).sqrMagnitude;
        bool inRange = sqrDistance <= pickupRange * pickupRange;

        if (prompt != null)
            prompt.SetActive(inRange);

        if (inRange)
            InteractPromptUI.Show(this, promptMessage);
        else
            InteractPromptUI.Hide(this);

        if (inRange && input.InteractPressed)
        {
            InteractPromptUI.Hide(this);
            player.Equip();
            gameObject.SetActive(false);
        }
    }
}