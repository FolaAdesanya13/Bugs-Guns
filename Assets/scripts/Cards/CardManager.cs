using System;
using System.Collections.Generic;
using UnityEngine;

public class CardManager : MonoBehaviour
{
    [SerializeField] private CardPool pool;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private PlayerHitEffects hitEffects;
    [SerializeField, Min(1)] private int offerSize = 3;

    private readonly Dictionary<CardDefinition, int> owned = new();
    private readonly List<CardDefinition> currentOffer = new();
    private CardContext context;
    public event Action<IReadOnlyList<CardDefinition>> OfferReady;
    public event Action<CardDefinition> CardPicked;

    private void Awake()
    {
        if (pool == null || stats == null || hitEffects == null)
        {
            Debug.LogError("CardManager requires a card pool, PlayerStats and PlayerHitEffects.", this);
            enabled = false;
            return;
        }
        context = new CardContext(stats, hitEffects);
    }

    public bool RequestOffer()
    {
        if (!enabled || context == null)
        {
            Debug.LogError("CardManager is not configured.", this);
            return false;
        }
        if (currentOffer.Count != 0)
        {
            Debug.LogWarning("A card offer is already active.", this);
            return false;
        }
        if (OfferReady == null)
        {
            Debug.LogError("CardManager has no enabled CardSelectionUI to display the offer.", this);
            return false;
        }
        if (offerSize < 1 || pool.cards == null)
        {
            Debug.LogError("CardManager requires a positive offer size and a valid pool.", this);
            return false;
        }

        var eligible = new List<CardDefinition>();
        var ids = new HashSet<string>();
        foreach (CardDefinition card in pool.cards)
        {
            if (card == null || string.IsNullOrWhiteSpace(card.id) || card.maxStacks < 1 ||
                card.weight <= 0f || float.IsNaN(card.weight) || float.IsInfinity(card.weight) ||
                card.effects == null || card.effects.Length == 0 || Array.Exists(card.effects, effect => effect == null))
            {
                Debug.LogError("Card pool contains an invalid card, weight or effect.", pool);
                return false;
            }
            if (!ids.Add(card.id))
            {
                Debug.LogError($"Card pool contains duplicate ID '{card.id}'.", pool);
                return false;
            }
            if (GetStacks(card) < card.maxStacks) eligible.Add(card);
        }

        while (eligible.Count > 0 && currentOffer.Count < offerSize)
        {
            double totalWeight = 0;
            foreach (CardDefinition card in eligible) totalWeight += card.weight;
            double roll = UnityEngine.Random.value * totalWeight;
            int index = eligible.Count - 1;
            for (int i = 0; i < eligible.Count; i++)
            {
                roll -= eligible[i].weight;
                if (roll < 0)
                {
                    index = i;
                    break;
                }
            }
            currentOffer.Add(eligible[index]);
            eligible.RemoveAt(index);
        }

        if (currentOffer.Count == 0) return false;
        OfferReady.Invoke(currentOffer.AsReadOnly());
        return true;
    }

    public void Pick(CardDefinition card)
    {
        if (card == null || !currentOffer.Contains(card)) return;
        currentOffer.Clear();
        foreach (CardEffect effect in card.effects) effect.Apply(context);
        owned[card] = GetStacks(card) + 1;
        CardPicked?.Invoke(card);
        AudioManager.Instance?.PlayLevelUp();
    }

    public int GetStacks(CardDefinition card)
    {
        return card != null && owned.TryGetValue(card, out int count) ? count : 0;
    }
}
