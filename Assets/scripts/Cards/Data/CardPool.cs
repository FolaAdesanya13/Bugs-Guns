using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Card Pool")]
public class CardPool : ScriptableObject
{
    public List<CardDefinition> cards = new();

    private void OnValidate()
    {
        var ids = new HashSet<string>();
        if (cards == null) return;
        foreach (CardDefinition card in cards)
        {
            if (card == null)
                Debug.LogWarning($"Card pool {name} contains a missing card.", this);
            else if (!ids.Add(card.id))
                Debug.LogWarning($"Card pool {name} contains duplicate ID '{card.id}'.", this);
        }
    }
}
