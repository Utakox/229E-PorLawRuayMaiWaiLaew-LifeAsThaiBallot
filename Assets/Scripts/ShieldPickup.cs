using UnityEngine;

public class ShieldPickup : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float shieldDuration = 5f;
    private bool collected;

private void OnTriggerEnter2D(Collider2D other)
    {
        BallotController ballot = other.GetComponentInParent<BallotController>();
        if (collected || ballot == null)
            return;

        collected = true;
        ballot.ActivateShield(shieldDuration);
        Destroy(gameObject);
    }
}
