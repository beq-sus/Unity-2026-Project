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

    // Set by UpgradeShop: which upgrade this row buys.
    [HideInInspector] public UpgradeShop shop;
    [HideInInspector] public int index;

    private Color32 priceColor = new Color32(255, 242, 214, 255);
    private Color32 affordablePriceColor = new Color32(255, 225, 120, 255);
    private Outline affordableOutline;

    void Awake()
    {
        affordableColor = Color.white;
        tooExpensiveColor = new Color32(137, 125, 149, 255);
        maxedColor = new Color32(227, 195, 144, 255);
        ApplySimpleButton(buyButton);

        // Golden glow around the BUY button when the upgrade can be bought.
        if (buyImage != null)
        {
            affordableOutline = buyImage.gameObject.AddComponent<Outline>();
            affordableOutline.effectColor = new Color32(255, 218, 118, 165);
            affordableOutline.effectDistance = new Vector2(2f, -2f);
            affordableOutline.enabled = false;
        }

        if (coinIcon != null)
        {
            GameSceneNavigation.StyleCoin(coinIcon.GetComponent<Image>());
        }

        if (priceText != null)
        {
            priceText.color = priceColor;
            priceText.fontSizeMax = priceText.fontSize;
            priceText.fontSizeMin = priceText.fontSize * 0.68f;
            priceText.enableAutoSizing = true;
            priceText.characterSpacing = 0f;
        }
    }

    // The BUY button calls this (UpgradeShop connects it).
    public void OnBuyClicked()
    {
        if (shop != null)
        {
            shop.Buy(index);
        }
    }

    // Gives a button the simple gem look with a soft shadow.
    public static void ApplySimpleButton(Button button)
    {
        if (button == null || button.targetGraphic == null)
        {
            return;
        }
        if (button.targetGraphic.GetComponent<Image>() == null)
        {
            return;
        }

        DoomspireTypography.ApplySimpleGemButton(button);

        Shadow shadow = button.targetGraphic.GetComponent<Shadow>();
        if (shadow != null)
        {
            shadow.effectColor = new Color32(30, 14, 40, 185);
            shadow.effectDistance = new Vector2(0f, -2f);
        }
    }

    // blockedLabel: text shown instead of the price when buying is not possible (e.g. "FULL"), or null.
    public void Show(Sprite sprite, string title, string description, string level,
        int price, bool canBuy, bool maxed, string blockedLabel)
    {
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
        if (nameText != null)
        {
            nameText.text = title;
        }
        if (descriptionText != null)
        {
            descriptionText.text = description;
        }
        if (levelText != null)
        {
            levelText.text = level;
        }

        bool available = canBuy && !maxed && blockedLabel == null;
        if (affordableOutline != null)
        {
            affordableOutline.enabled = available;
        }
        if (available)
        {
            priceText.color = affordablePriceColor;
        }
        else
        {
            priceText.color = priceColor;
        }

        // Maxed or blocked: grey button with "MAX" / "FULL".
        if (maxed || blockedLabel != null)
        {
            if (maxed)
            {
                priceText.text = "MAX";
                buyImage.color = maxedColor;
            }
            else
            {
                priceText.text = blockedLabel;
                buyImage.color = tooExpensiveColor;
            }
            if (coinIcon != null)
            {
                coinIcon.SetActive(false);
            }
            buyButton.interactable = false;
            return;
        }

        if (available)
        {
            priceText.text = "BUY " + price;
        }
        else
        {
            priceText.text = price.ToString();
        }
        if (coinIcon != null)
        {
            coinIcon.SetActive(true);
        }

        buyButton.interactable = canBuy;
        if (canBuy)
        {
            buyImage.color = affordableColor;
        }
        else
        {
            buyImage.color = tooExpensiveColor;
        }
    }
}
