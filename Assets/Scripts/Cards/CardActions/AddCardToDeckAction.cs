using ALWTTT.Enums;
using ALWTTT.Managers;
using UnityEngine;

namespace ALWTTT.Actions
{
    /// <summary>
    /// [ETEREA-2 / D3] The audience slips a card into the player's hand or piles (StS Dazed /
    /// Wound). One generic action: the card, how many and where come from CharacterActionData
    /// (CardToAdd, ActionValue, CardDestination). The card lives in DeckManager's piles only,
    /// never in the run deck, so it is gone when the gig ends (the piles are rebuilt from
    /// PersistentGameplayData at every gig start).
    /// </summary>
    public class AddCardToDeckAction : CharacterActionBase
    {
        public override CharacterActionType ActionType => CharacterActionType.AddCardToDeck;

        public override string ActionName => "Add Card To Deck";

        public override void DoAction(CharacterActionParameters p)
        {
            var card = p.CardToAdd;
            string who = p.PerformerCharacter != null ? p.PerformerCharacter.name : "?";
            if (card == null)
            {
                Debug.LogWarning($"[ETEREA-2] '{who}': AddCardToDeck sin carta (CharacterActionData.CardToAdd). " +
                                 "Error de autoría: la acción no hace nada.");
                return;
            }

            var dm = DeckManager;
            if (dm == null)
            {
                Debug.LogWarning($"[ETEREA-2] '{who}': no hay DeckManager; '{card.Id}' no se añade.");
                return;
            }

            int count = Mathf.Max(1, Mathf.RoundToInt(p.Value));
            dm.AddAudienceCard(card, count, p.CardDestination, p.PerformerCharacter);
        }
    }
}
