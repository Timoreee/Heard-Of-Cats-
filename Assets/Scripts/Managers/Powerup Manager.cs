using System;
using UnityEngine;

public class PowerupManager : MonoBehaviour
{
    public static PowerupManager Instance {get; private set;}

    [SerializeField] private PowerupData[] _slots = new PowerupData[5];

    public event Action OnInventoryChanged;

    public int SelectedIndex {get; private set;}    
    public int SlotCount => _slots.Length;
    public PowerupData SelectedPowerup => _slots[SelectedIndex];

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (_slots == null || _slots.Length == 0) _slots = new PowerupData[5];
    }

    public PowerupData GetPowerupInSlot(int index)
    {
        bool isValidSlot = index >= 0 && index < _slots.Length;
        return isValidSlot ? _slots[index] : null;
    }
    public bool AddPowerup(PowerupData powerup)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i] != null) continue;

            _slots[i] = powerup;
            OnInventoryChanged?.Invoke();
            return true;
        }

        Debug.Log("Inventory is full.");
        return false;
    }
    
   public PowerupData RemoveSelectedPowerup()
    {
        PowerupData removed = _slots[SelectedIndex];
        if (removed == null) return null;

        _slots[SelectedIndex] = null;
        OnInventoryChanged?.Invoke();
        return removed;
    }

    public void SelectNext() => SelectSlot(SelectedIndex + 1);
    public void SelectPrevious() => SelectSlot(SelectedIndex - 1);

    private void SelectSlot(int index)
    {
        SelectedIndex = (index + _slots.Length) % _slots.Length;
        OnInventoryChanged?.Invoke();
    }

}
