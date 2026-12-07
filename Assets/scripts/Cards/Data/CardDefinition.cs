using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Card")]
public class CardDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    public CardRarity rarity;
    [Min(1)] public int maxStacks = 1;
    [Min(0f)] public float weight = 1f;
    public CardEffect[] effects;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(id) || maxStacks < 1 || weight <= 0f)
        {
            Debug.LogWarning($"Card {name} requires an ID, at least one stack and a positive weight.", this);
        }

        if (effects == null || effects.Length == 0 || System.Array.Exists(effects, effect => effect == null))
        {
            Debug.LogWarning($"Card {name} requires valid effects.", this);
        }
    }
}
