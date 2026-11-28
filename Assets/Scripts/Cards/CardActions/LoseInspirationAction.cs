using ALWTTT.Enums;
using ALWTTT.Managers;
using UnityEngine;

namespace ALWTTT.Actions
{
    /// <summary>
    /// [S11 / Trompa] The audience sucks away the band's Inspiration. The loss is queued and
    /// paid at the next PlayerTurn start (GigManager.QueueInspirationDrain): the audience acts
    /// between turns, when the turn refill would otherwise erase it. The target is ignored.
    /// </summary>
    public class LoseInspirationAction : CharacterActionBase
    {
        public override CharacterActionType ActionType => CharacterActionType.LoseInspiration;

        public override string ActionName => "Lose Inspiration";

        public override void DoAction(CharacterActionParameters actionParameters)
        {
            int amount = Mathf.RoundToInt(actionParameters.Value);
            var who = actionParameters.PerformerCharacter != null
                ? actionParameters.PerformerCharacter.name : "?";
            var gm = GigManager.Instance;
            if (gm == null)
            {
                Debug.LogWarning($"[S11] {ActionName}: sin GigManager; {who} no aspira nada.");
                return;
            }
            gm.QueueInspirationDrain(amount, who);
        }
    }
}
