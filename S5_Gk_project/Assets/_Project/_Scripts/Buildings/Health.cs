using UnityEngine;
using System;

public class Health : MonoBehaviour
{
    public float maxHealth = 1000f;
    private float currentHealth;

    public Action OnHealthChanged;
    public Action OnDeath;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (currentHealth <= 0) return; 

        currentHealth -= amount;
        OnHealthChanged?.Invoke();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} has been destroyed!");
        OnDeath?.Invoke();

        if (gameObject.CompareTag("TownCenter"))
        {
            GameManager.TriggerGameOver();
        }

        Destroy(gameObject);
    }

    public float GetHealthPercentage() => currentHealth / maxHealth;
}