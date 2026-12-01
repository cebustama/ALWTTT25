using ALWTTT.Cards;
using ALWTTT.Enums;
using ALWTTT.Status;
using System;
using UnityEngine;

namespace ALWTTT.Actions
{
    /// <summary>[ETEREA-2 / D2] Where a card added by the audience lands. Explicit values:
    /// assets store the number.</summary>
    public enum AudienceCardDestination
    {
        Hand = 0,        // seen at once; hand full -> discard pile
        DrawPile = 1,    // shuffled in (StS Dazed)
        DiscardPile = 2
    }

    [Serializable]
    public class CharacterActionData
    {
        [SerializeField] private CharacterActionType cardActionType;
        [SerializeField] private ActionTargetType actionTargetType;

        // TODO Target Conditions (First Enemy, Most Stressed Musician, etc)

        [SerializeField] private float actionValue;
        [SerializeField] private float actionDelay;

        [Header("ApplyStatusEffect-only (D10=A)")]
        [Tooltip("Only read when cardActionType == ApplyStatusEffect. " +
                 "The SO to apply to the resolved target(s). " +
                 "ActionValue is reused as stacksDelta (rounded to int). " +
                 "Ignored for all other action types.")]
        [SerializeField] private StatusEffectSO statusEffect;

        [Header("AddCardToDeck-only (ETEREA-2)")]
        [Tooltip("Only read when cardActionType == AddCardToDeck. The card the audience slips into " +
                 "the player's hand or piles for this gig (it is never added to the run deck). " +
                 "ActionValue is the number of copies (rounded, min 1). Set the target to Self.")]
        [SerializeField] private CardDefinition cardToAdd;
        [Tooltip("Only read when cardActionType == AddCardToDeck. Hand: seen at once (hand full -> discard).")]
        [SerializeField] private AudienceCardDestination cardDestination = AudienceCardDestination.Hand;

        public CharacterActionType CardActionType => cardActionType;
        public ActionTargetType ActionTargetType => actionTargetType;
        public float ActionValue => actionValue;
        public float ActionDelay => actionDelay;
        public StatusEffectSO StatusEffect => statusEffect;
        public CardDefinition CardToAdd => cardToAdd;
        public AudienceCardDestination CardDestination => cardDestination;

        public string GetActionTypeText()
        {
            // TODO
            return CardActionType.ToString();
        }
    }
}
