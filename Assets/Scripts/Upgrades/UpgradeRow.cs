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

    private static readonly Color32 PriceColor = new Color32(255, 242, 214, 255);
    private static readonly Color32 AffordablePriceColor = new Color32(255, 225, 120, 255);
    private Outline affordableOutline;

    void Awake()
    {
        affordableColor = Color.white;
        tooExpensiveColor = new Color32(137, 125, 149, 255);
        maxedColor = new Color32(227, 195, 144, 255);
        ApplySimpleButton(buyButton);
        if (buyImage != null)
        {
            affordableOutline = buyImage.gameObject.AddComponent<Outline>();
            affordableOutline.effectColor = new Color32(255, 218, 118, 165);
            affordableOutline.effectDistance = new Vector2(2f, -2f);
            affordableOutline.enabled = false;
        }
        if (coinIcon != null)
            GameSceneNavigation.StyleCoin(coinIcon.GetComponent<Image>());

        if (priceText != null)
        {
            priceText.color = PriceColor;
            priceText.fontSizeMax = priceText.fontSize;
            priceText.fontSizeMin = priceText.fontSize * 0.68f;
            priceText.enableAutoSizing = true;
            priceText.characterSpacing = 0f;
        }
    }

    internal static void ApplySimpleButton(Button button)
    {
        if (button == null || button.targetGraphic is not Image image)
            return;

        DoomspireTypography.ApplySimpleGemButton(button);

        if (image.TryGetComponent(out Shadow shadow))
        {
            shadow.effectColor = new Color32(30, 14, 40, 185);
            shadow.effectDistance = new Vector2(0f, -2f);
        }
    }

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

        bool available = canBuy && !maxed && blockedLabel == null;
        if (affordableOutline != null)
            affordableOutline.enabled = available;
        priceText.color = available ? AffordablePriceColor : PriceColor;

        if (maxed || blockedLabel != null)
        {
            priceText.text = maxed ? "MAX" : blockedLabel;
            if (coinIcon != null) coinIcon.SetActive(false);
            buyButton.interactable = false;
            buyImage.color = maxed ? maxedColor : tooExpensiveColor;
            return;
        }

        priceText.text = available ? $"BUY {price}" : price.ToString();
        if (coinIcon != null) coinIcon.SetActive(true);
        buyButton.interactable = canBuy;
        buyImage.color = canBuy ? affordableColor : tooExpensiveColor;
    }
}
