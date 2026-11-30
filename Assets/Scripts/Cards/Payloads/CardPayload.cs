using System.Collections.Generic;
using UnityEngine;
using ALWTTT.Status;
using ALWTTT.Cards.Effects;

namespace ALWTTT.Cards
{
    public abstract class CardPayload : ScriptableObject
    {
        public abstract CardDomain Domain { get; }

        [Header("Card Effects (New)")]
        [SerializeReference] private List<CardEffectSpec> effects = new();
        public IReadOnlyList<CardEffectSpec> Effects => effects;

        // [ETEREA-1 / D4=A] What an ETHEREAL card does when it fades unplayed (song end), apart
        // from its play effects: an audience card is defused by playing it and punishes when
        // left in hand. Nobody plays it, so targets must need no choice (D5=A): All*, Random*,
        // AudienceTall, or Self (= the card's fixed musician). Waits (delay) are ignored.
        [Header("On fade (ETEREA-1): only for Ethereal cards")]
        [SerializeReference] private List<CardEffectSpec> fadeEffects = new();
        public IReadOnlyList<CardEffectSpec> FadeEffects => fadeEffects;
    }
}
