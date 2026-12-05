using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

// Keeps track of the health. It can take damage and heal, tells other scripts when the health changes
// and destroys the object when health hits 0.
public class Health : MonoBehaviour
{
    // the delegate decides what info gets sent: who sent it, the health before and the health after
    // the event is what other scripts like the health bar can listen to, so they know when it changes
    public delegate void HealthChangedHandler(object source, float oldHealth, float newHealth);
    public event HealthChangedHandler OnHealthChanged;

    public event Action OnDeath; // for other scripts that need to know i died

    [Header("Health")]
    public float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Events (optional, wire up in the Inspector)")]
    [SerializeField] private UnityEvent onDeath; // like OnDeath but i can set it up in the inspector

    // => makes these read only, so other scripts can see the values but cant change them by mistake
    public float CurrentHealth => currentHealth;
    public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f; // health as a number from 0 to 1
    public bool IsDead { get; private set; }

    // start with full health
    private void Awake()
    {
        currentHealth = maxHealth;
    }

    // All healing and damage goes through here. A plus number heals, a minus number damages.
    public void ChangeHealth(float amount)
    {
        if (IsDead) return; // dead things cant be healed or hurt

        float oldHealth = currentHealth;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth); // Clamp stops it going under 0 or over max

        // only tell the others if the health actually changed, like healing at full health does nothing
        // Approximately is used because floats can be a tiny bit off
        if (!Mathf.Approximately(oldHealth, currentHealth))
            OnHealthChanged?.Invoke(this, oldHealth, currentHealth); // ?. means only do it if someone is listening

        if (currentHealth <= 0f)
            Die();
    }

    // Abs makes the number positive first, then damage puts a minus in front
    // so if i write -5 or 5 by mistake it still does the right thing
    public void TakeDamage(float amount) => ChangeHealth(-Mathf.Abs(amount));
    public void Heal(float amount) => ChangeHealth(Mathf.Abs(amount));

    // Gives full health again and makes it not dead.
    public void ResetHealth()
    {
        IsDead = false;
        float oldHealth = currentHealth;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(this, oldHealth, currentHealth);
    }

    // Runs once when health hits 0.
    private void Die()
    {
        if (IsDead) return; // so you cant die twice
        IsDead = true;

        // tell everyone that is listening
        OnDeath?.Invoke();
        onDeath?.Invoke();

        Destroy(gameObject, 2f); // wait 2 seconds so the death animation can play, then remove the object
    }

    // runs in the editor when i change values in the inspector
    // makes sure max health is at least 1 and current health is between 0 and max
    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

}