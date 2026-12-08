using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One line of the upgrade panel: icon, name, "now → next" text, level, and a BUY button with the price.
// UpgradeShop clones the template row once per UpgradeDefinition.
public class UpgradeRow : MonoBehaviour
{
    public Image icon;
    public TMP_Text nameText;
    public TMP_Text descriptionText;
    public TMP_Text levelText;
    public Button buyButton;
    public Image buyImage;
    public TMP_Text priceText;
    public GameObject coinIcon;

    [Header("Buy button colours")]
    public Color affordableColor = new Color(0.37f, 0.72f, 0.25f);
    public Color tooExpensiveColor = new Color(0.33f, 0.27f, 0.36f);
    public Color maxedColor = new Color(0.78f, 0.5f, 0.15f);

    public void Show(Sprite sprite, string title, string description, string level,
        int price, bool canBuy, bool maxed, string blockedLabel = null)
    {
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
        if (nameText != null) nameText.text = title;
        if (descriptionText != null) descriptionText.text = description;
        if (levelText != null) levelText.text = level;

        if (maxed || blockedLabel != null)
        {
            priceText.text = maxed ? "MAX" : blockedLabel;
            if (coinIcon != null) coinIcon.SetActive(false);
            buyButton.interactable = false;
            buyImage.color = maxed ? maxedColor : tooExpensiveColor;
            return;
        }

        priceText.text = price.ToString();
        if (coinIcon != null) coinIcon.SetActive(true);
        buyButton.interactable = canBuy;
        buyImage.color = canBuy ? affordableColor : tooExpensiveColor;
    }
}
