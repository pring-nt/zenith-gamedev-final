using UnityEngine;

public class MovableObject : MonoBehaviour
{
    public Vector3 openOffset = new Vector3(0f, 4f, 0f);
    public float speed = 5f;
    public bool startOpen = false;

    private Vector3 closedLocalPos;
    private Vector3 currentLocalPos;
    private bool isOpen;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        closedLocalPos = transform.localPosition;
        isOpen = startOpen;
        currentLocalPos = isOpen ? closedLocalPos + openOffset : closedLocalPos;
        transform.localPosition = currentLocalPos;
    }

    private void Update()
    {
        if (rb == null || !rb.isKinematic)
            StepMove(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (rb != null && rb.isKinematic)
            StepMove(Time.fixedDeltaTime);
    }

    private void StepMove(float dt)
    {
        Vector3 targetLocalPos = isOpen ? closedLocalPos + openOffset : closedLocalPos;
        if ((currentLocalPos - targetLocalPos).sqrMagnitude < 1e-6f)
            return;

        currentLocalPos = Vector3.MoveTowards(currentLocalPos, targetLocalPos, speed * dt);

        if (rb != null && rb.isKinematic)
        {
            Vector3 worldPos = transform.parent != null
                ? transform.parent.TransformPoint(currentLocalPos)
                : currentLocalPos;
            rb.MovePosition(worldPos);
        }
        else
        {
            transform.localPosition = currentLocalPos;
        }
    }

    public void Open() => SetOpen(true);
    public void Close() => SetOpen(false);
    public void Toggle() => SetOpen(!isOpen);
    public void SetOpen(bool open) => isOpen = open;
}