using UnityEngine;
using UnityEngine.UI;

public class TowerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public RectTransform hpFill;
    public Image hpFillImage;

    private float currentHealth;
    private float fullWidth;

    public float CurrentHealth => currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;

        if (hpFill != null)
            fullWidth = hpFill.rect.width;

        UpdateHealthBar();
    }

    public void TakeDamage(float damage)
    {
        if (currentHealth <= 0f)
            return;

        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0f);
        UpdateHealthBar();

        if (currentHealth <= 0f)
        {
            Debug.Log("GAME OVER! Tower destroyed!");

            if (GameManager.Instance != null)
                GameManager.Instance.LoseGame();
        }
    }

    private void UpdateHealthBar()
    {
        if (hpFill == null)
            return;

        float percentage = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        hpFill.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            fullWidth * percentage
        );

        if (hpFillImage != null)
        {
            if (percentage > 0.5f)
                hpFillImage.color = Color.green;
            else if (percentage > 0.2f)
                hpFillImage.color = Color.yellow;
            else
                hpFillImage.color = Color.red;
        }
    }
}
