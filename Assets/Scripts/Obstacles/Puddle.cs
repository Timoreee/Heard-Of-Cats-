using UnityEngine;

public class WaterPuddle : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;

        Debug.Log("The cat stepped in a puddle!", this);
    }
}
