using UnityEngine;
using UnityEngine.Serialization;

public class PlayerPickup : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("powerupData")] private PowerupData _data;

    public PowerupData Data => _data;
}
