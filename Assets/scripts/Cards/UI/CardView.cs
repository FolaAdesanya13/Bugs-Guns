using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private Image border;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text ownedText;
    [SerializeField] private Color[] rarityColors = { Color.white, Color.cyan, new Color(0.7f, 0.3f, 1f) };

    public Button Button => button;
    public bool IsConfigured => button != null && nameText != null && descriptionText != null && ownedText != null;

    public void Bind(CardDefinition card, int stacks, Action<CardDefinition> onClicked)
    {
        nameText.text = card.displayName;
        descriptionText.text = card.description;
        ownedText.text = $"Owned: {stacks}/{card.maxStacks}";
        if (icon != null)
        {
            icon.sprite = card.icon;
            icon.enabled = card.icon != null;
        }
        int rarity = (int)card.rarity;
        if (border != null && rarityColors != null && rarity >= 0 && rarity < rarityColors.Length)
            border.color = rarityColors[rarity];
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClicked(card));
    }
}
