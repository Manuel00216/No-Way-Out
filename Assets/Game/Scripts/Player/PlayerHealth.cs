using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] int maxHealth = 100;
        [SerializeField] int currentHealth = 100;
        PlayerInventory inventory;
        FirstPersonMotor motor;
        ExplorationHUD hud;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            motor = GetComponent<FirstPersonMotor>();
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        }
        public void ApplyDamage(int amount) => currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(0, amount));
        public void Heal(int amount) => currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.Max(0, amount));
        void Update()
        {
            if (motor != null && (motor.Paused || motor.ReadingClues)) return;
            if (Keyboard.current == null || !Keyboard.current.hKey.wasPressedThisFrame || currentHealth >= maxHealth) return;
            if (hud == null) hud = FindFirstObjectByType<ExplorationHUD>();
            if (inventory.Remove("emergency-kit")) Heal(100);
            else if (inventory.Remove("medicine")) Heal(50);
            else if (inventory.Remove("bandage")) Heal(25);
            else return;
            if (hud != null) hud.SetMessage("Health restored: " + currentHealth + "/" + maxHealth);
        }
    }
}
