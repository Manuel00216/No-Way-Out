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
        void Update()
        {
            if (motor != null && (motor.Paused || motor.ReadingClues || motor.RunEnded)) return;
            if (Keyboard.current == null || !Keyboard.current.hKey.wasPressedThisFrame || currentHealth >= maxHealth) return;
            if (hud == null) hud = FindFirstObjectByType<ExplorationHUD>();
            string used;
            if (inventory.TryConsumeSupply("emergency-kit")) { Heal(100); used = "emergency-kit"; }
            else if (inventory.TryConsumeSupply("medicine")) { Heal(50); used = "medicine"; }
            else if (inventory.TryConsumeSupply("bandage")) { Heal(25); used = "bandage"; }
            else return;
            if (LevelOneGame.Instance != null) NightmareMotion.UseSupply(used);
            if (hud != null) hud.SetMessage("Health restored: " + currentHealth + "/" + maxHealth);
            LevelOneGame.Instance?.Save();
        }
    }
}
