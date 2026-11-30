using UnityEngine;

[CreateAssetMenu(fileName = "NewPowerup", menuName = "Powerups/Powerup Data")]
public class PowerupData : ScriptableObject
{
        public string powerupName;
        [TextArea] 
        public string description;
        public Sprite icon; 
        public GameObject prefab;
}
