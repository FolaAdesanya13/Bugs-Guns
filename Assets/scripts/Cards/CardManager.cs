using System;
using System.Collections.Generic;
using UnityEngine;

public class CardManager : MonoBehaviour
{
    [SerializeField] private CardPool pool;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private PlayerHitEffects hitEffects;
    [SerializeField, Min(1)] private int offerSize = 3;

    // Track how many times each card has been acquired.
    private readonly Dictionary<CardDefinition, int> owned = new();

    // Store the cards currently available for selection.
    private readonly List<CardDefinition> currentOffer = new();

    // Provide card effects with access to the player's stats
    // and effects that activate when shooting an enemy.
    private CardContext context;

    // Events allow the card system to communicate with the UI
    // and WaveManager without directly controlling either system.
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

        // Prevent multiple card offers from being active at once.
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

        // Build a list of eligible cards before performing
        // weighted random selection.
        var eligible = new List<CardDefinition>();
        var ids = new HashSet<string>();

        foreach (CardDefinition card in pool.cards)
        {
            // Validate card definitions, weights, and effects
            // before including them in the selection process.
            if (card == null || string.IsNullOrWhiteSpace(card.id) || card.maxStacks < 1 ||
                card.weight <= 0f || float.IsNaN(card.weight) || float.IsInfinity(card.weight) ||
                card.effects == null || card.effects.Length == 0 || Array.Exists(card.effects, effect => effect == null))
            {
                Debug.LogError("Card pool contains an invalid card, weight or effect.", pool);
                return false;
            }

            // A HashSet ensures every card has a unique ID.
            if (!ids.Add(card.id))
            {
                Debug.LogError($"Card pool contains duplicate ID '{card.id}'.", pool);
                return false;
            }

            // Exclude cards that have reached their maximum stack count.
            // This prevents upgrades from being acquired indefinitely.
            if (GetStacks(card) < card.maxStacks) eligible.Add(card);
        }

        // Select cards using weighted random sampling without replacement.
        // Continue until the offer is full or no eligible cards remain.
        while (eligible.Count > 0 && currentOffer.Count < offerSize)
        {
            // Calculate the combined weight of all remaining cards.
            double totalWeight = 0;
            foreach (CardDefinition card in eligible) totalWeight += card.weight;

            // Generate a random value across the combined weight.
            // A card's selection probability is proportional to
            // its weight divided by the total eligible weight.
            double roll = UnityEngine.Random.value * totalWeight;

            // Default to the final card if the roll reaches
            // the upper boundary of the weight range.
            int index = eligible.Count - 1;

            // Each card occupies a portion of the total weight range.
            // Subtract weights until the random value falls within
            // the range corresponding to a particular card.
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

            // Remove the selected card from the eligible list
            // so duplicate cards cannot appear in the same offer.
            eligible.RemoveAt(index);
        }

        // If all cards have reached their stack limits,
        // return false so gameplay can continue without an offer.
        if (currentOffer.Count == 0) return false;

        // Notify the UI and provide a read-only list of available cards.
        OfferReady.Invoke(currentOffer.AsReadOnly());
        return true;
    }

    public void Pick(CardDefinition card)
    {
        // Only allow the player to select a card
        // that belongs to the current offer.
        if (card == null || !currentOffer.Contains(card)) return;

        currentOffer.Clear();

        // Use polymorphism to apply different types of card effects.
        // Each subclass of CardEffect implements its own Apply method,
        // allowing stat modifiers and on-hit effects to share an interface
        // without requiring CardManager to handle them separately.
        foreach (CardEffect effect in card.effects) effect.Apply(context);

        // Update the number of times the selected card has been acquired.
        owned[card] = GetStacks(card) + 1;

        // Notify the WaveManager that selection is complete
        // so the player can continue exploring.
        CardPicked?.Invoke(card);

        AudioManager.Instance?.PlayLevelUp();
    }

    // Return the number of owned copies, or zero if the
    // player has not previously acquired the card.
    public int GetStacks(CardDefinition card)
    {
        return card != null && owned.TryGetValue(card, out int count) ? count : 0;
    }
}