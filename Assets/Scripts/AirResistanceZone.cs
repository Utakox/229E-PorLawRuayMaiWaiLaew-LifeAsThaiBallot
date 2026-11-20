using UnityEngine;

public class AirResistanceZone : MonoBehaviour
{
    [Tooltip("Positive values add air resistance. Negative values reduce it.")]
    public float zoneDragCoefficient = 3f;
    [Min(0f)]
    public float forwardSpeed;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            BallotController bc = other.GetComponent<BallotController>();
            if (bc != null) bc.EnterZone(zoneDragCoefficient, forwardSpeed);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            BallotController bc = other.GetComponent<BallotController>();
            if (bc != null) bc.ExitZone();
        }
    }
}
