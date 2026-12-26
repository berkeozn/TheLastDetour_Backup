using UnityEngine;
using System;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    public bool IsFullHealth => CurrentHealth >= maxHealth;

    public event Action OnPlayerDied;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - damage, 0);

        Debug.Log("Kalan can: " + CurrentHealth);

        if (CurrentHealth <= 0)
        {
            IsDead = true;

            Debug.Log("Oyuncu öldü!");

            OnPlayerDied?.Invoke();
        }
    }

    public void HealFull()
    {
        if (IsDead || IsFullHealth)
            return;

        CurrentHealth = maxHealth;

        Debug.Log("Can tamamen yenilendi: " + CurrentHealth);
    }

    public void Revive()
    {
        CurrentHealth = maxHealth;
        IsDead = false;

        Debug.Log("Oyuncu yeniden doğdu!");
    }

    [ContextMenu("TEST - 50 Hasar Al")]
    private void TestDamage()
    {
        if (Application.isPlaying)
            TakeDamage(50);
    }

    [ContextMenu("TEST - Oyuncuyu Öldür")]
    private void TestDeath()
    {
        if (Application.isPlaying)
            TakeDamage(maxHealth);
    }
    public void LoadHealth(int savedHealth)
{
    CurrentHealth = Mathf.Clamp(savedHealth, 1, maxHealth);
    IsDead = false;
}
}