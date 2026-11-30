using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


public class InventoryUI : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("slotIcons")] private Image[] _slotIcons;
    [SerializeField, FormerlySerializedAs("slotBackgrounds")] private Image[] _slotBackgrounds;
    [SerializeField, FormerlySerializedAs("normalColor")] private Color _normalColor = new Color(1f, 1f, 1f, 0.4f);
    [SerializeField, FormerlySerializedAs("selectedColor")] private Color _selectedColor = new Color(1f, 0.85f, 0.2f, 1f);
    private void Start()
    {
        if (PowerupManager.Instance != null) PowerupManager.Instance.OnInventoryChanged += UpdateUI;
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (PowerupManager.Instance != null) PowerupManager.Instance.OnInventoryChanged -= UpdateUI;
    }

        private void UpdateUI()
    {
        PowerupManager manager = PowerupManager.Instance;
        if (manager == null) return;

        for (int i = 0; i < _slotIcons.Length; i++)
        {
            PowerupData powerup = manager.GetPowerupInSlot(i);
            bool hasPowerup = powerup != null;

            _slotIcons[i].sprite = hasPowerup ? powerup.icon : null;
            _slotIcons[i].enabled = hasPowerup;

            if (i < _slotBackgrounds.Length)
            {
                _slotBackgrounds[i].color = i == manager.SelectedIndex ? _selectedColor : _normalColor;
            }
        }
    }
}
