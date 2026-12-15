using UnityEngine;

public class MovingLift : MonoBehaviour
{
    [SerializeField] private float liftHeight = 5f;
    [SerializeField] private float liftSpeed = 2f;
    [SerializeField] private float waitTime = 3f;

    private Rigidbody rb;

    private Vector3 bottomPosition;
    private Vector3 topPosition;
    private Vector3 targetPosition;

    private float waitTimer;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();

        bottomPosition = rb.position;
        topPosition = bottomPosition + Vector3.up * liftHeight;

        targetPosition = topPosition;
        waitTimer = waitTime;
    }

    private void FixedUpdate()
    {
        if (waitTimer > 0)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        
        rb.MovePosition(Vector3.MoveTowards(
            rb.position,
            targetPosition,
            liftSpeed * Time.fixedDeltaTime));

        
        if (Vector3.Distance(rb.position, targetPosition) < 0.01f)
        {
            // Switch the target floor
            targetPosition = targetPosition == topPosition
                ? bottomPosition
                : topPosition;

            waitTimer = waitTime;
        }
    }
}
