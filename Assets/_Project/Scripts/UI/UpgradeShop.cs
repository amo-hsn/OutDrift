using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =============================================================
// UpgradeShop
// PURPOSE: The Shop panel on the Main Menu. Spends banked crystals on
//          three permanent upgrades, 3 levels each, applied by the GameManager
//          at the start of every Endless Run:
//            Hull Plating   +20 hull per level
//            Weapon Core    start each run with a faster fire rate
//            Power Cells    shields, lasers and power shots last 25% longer per level
// ATTACH TO: UI > Menu Canvas > Shop Panel (MainMenu).
// SLOTS: one Row per upgrade: its level text (optional), level pips, price text and Buy button.
//        Each Buy button's On Click calls BuyHull, BuyWeapon or BuyPowerUpTime.
// =============================================================
public class UpgradeShop : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public UpgradeType type;
        public TMP_Text levelText;
        [Tooltip("One pip per level; lit pips show the levels bought.")]
        public Image[] levelPips = new Image[0];
        public TMP_Text priceText;
        public Button buyButton;
        public int[] prices = { 50, 100, 200 };
    }

    [SerializeField] private Row[] rows = new Row[0];
    [SerializeField] private TMP_Text messageText;
    [Tooltip("Optional: shows the crystals in the bank (Shop screen).")]
    [SerializeField] private TMP_Text bankText;
    [SerializeField] private Color pipOnColor = new Color32(0xA8, 0x55, 0xF7, 0xFF);   // Electric Lavender
    [SerializeField] private Color pipOffColor = new Color32(0x34, 0x37, 0x6E, 0xFF);  // lighter indigo, visible on the row box

    void OnEnable() => Refresh();

    public void BuyHull() => Buy(UpgradeType.Hull);
    public void BuyWeapon() => Buy(UpgradeType.Weapon);
    public void BuyPowerUpTime() => Buy(UpgradeType.PowerUpTime);

    void Buy(UpgradeType type)
    {
        Row row = Find(type);
        if (row == null) return;
        int level = SaveData.GetUpgradeLevel(type);
        if (level >= row.prices.Length)
        {
            Say("Already at max level");
            return;
        }
        int price = row.prices[level];
        if (SaveData.Crystals < price)
        {
            Say("Not enough crystals");
            return;
        }
        SaveData.Crystals -= price;
        SaveData.SetUpgradeLevel(type, level + 1);
        AudioManager.Play(Sfx.PickupChime);
        Say("Upgraded!");
        Refresh();
    }

    void Refresh()
    {
        if (bankText != null) bankText.text = "CRYSTALS " + SaveData.Crystals;
        foreach (Row row in rows)
        {
            int level = SaveData.GetUpgradeLevel(row.type);
            bool maxed = level >= row.prices.Length;
            if (row.levelText != null) row.levelText.text = "LEVEL " + level + " / " + row.prices.Length;
            for (int i = 0; i < row.levelPips.Length; i++)
                if (row.levelPips[i] != null) row.levelPips[i].color = i < level ? pipOnColor : pipOffColor;
            if (row.priceText != null) row.priceText.text = maxed ? "MAX" : row.prices[level].ToString();
            if (row.buyButton != null) row.buyButton.interactable = !maxed;
        }
    }

    Row Find(UpgradeType type)
    {
        foreach (Row r in rows) if (r.type == type) return r;
        return null;
    }

    void Say(string text)
    {
        if (messageText != null) messageText.text = text;
    }
}
