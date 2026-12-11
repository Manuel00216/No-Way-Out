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
        public void RestoreHealth(int amount) => currentHealth = Mathf.Clamp(amount, 1, maxHealth);
        // Uses one healing supply of this kind. False when there is none or health is full.
        public bool Use(string kind)
        {
            if (currentHealth >= maxHealth || !inventory.TryConsumeSupply(kind)) return false;
            Heal(kind == "emergency-kit" ? 100 : kind == "medicine" ? 50 : 25);
            if (LevelOneGame.Instance != null) NightmareMotion.UseSupply(kind);
            if (hud == null) hud = FindFirstObjectByType<ExplorationHUD>();
            if (hud != null) hud.SetMessage("Health restored: " + currentHealth + "/" + maxHealth);
            LevelOneGame.Instance?.Save();
            return true;
        }
        void Update()
        {
            if (motor != null && (motor.Paused || motor.ReadingClues || motor.RunEnded)) return;
            if (Keyboard.current == null || !Keyboard.current.hKey.wasPressedThisFrame || currentHealth >= maxHealth) return;
            if (!Use("emergency-kit") && !Use("medicine")) Use("bandage");
        }
    }
}
