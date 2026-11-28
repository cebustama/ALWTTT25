using ALWTTT.Managers;
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ALWTTT.Cards
{
    public class ChoiceCard : MonoBehaviour, 
        IPointerEnterHandler, IPointerDownHandler, IPointerExitHandler, IPointerUpHandler
    {
        [SerializeField] private float showScaleRate = 1.15f;
        [SerializeField, Tooltip("[S11] Text size on the reward face, over the hand face " +
            "(Claudio 26-nov: unreadable at reward size).")]
        private float rewardTextScale = 1.5f;
        private CardBase cardBase;
        private Vector3 initalScale;
        public Action OnCardChose;
        public GameManager GameManager => GameManager.Instance;
        public UIManager UIManager => UIManager.Instance;

        public void BuildReward(CardDefinition cardData)
        {
            cardBase = GetComponent<CardBase>();
            initalScale = transform.localScale;
            cardBase.SetCard(cardData);
            ScaleText();
            //cardBase.UpdateCardText();
        }

        private bool chosen;

        private void OnChoice()
        {
            // [S11] The art screen keeps the chosen card on screen: a second click must not
            // grant it again.
            if (chosen) return;
            chosen = true;

            // [S5h / D4] Route through the provenance-aware grant; the previous
            // direct CurrentActionCards.Add mis-filed composition cards.
            GameManager.PersistentGameplayData.GrantRewardCard(cardBase.CardDefinition);
            UIManager.RewardCanvas.ChoicePanel.DisablePanel();
            OnCardChose?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            transform.localScale = initalScale * showScaleRate;
        }

        public void OnPointerDown(PointerEventData eventData)
        {

        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.localScale = initalScale;
        }

        /// <summary>[S11] Bigger text on every TMP of the face. Auto-sized fields grow their
        /// ceiling instead, so a long name still shrinks to fit.</summary>
        private void ScaleText()
        {
            if (rewardTextScale <= 0f || Mathf.Approximately(rewardTextScale, 1f)) return;
            int n = 0;
            foreach (var t in GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (t.enableAutoSizing) t.fontSizeMax *= rewardTextScale;
                else t.fontSize *= rewardTextScale;
                n++;
            }
            Debug.Log($"[S11] Recompensa: texto x{rewardTextScale:0.0} en {n} campos de «{cardBase.CardDefinition?.DisplayName}».");
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // [S11] Right click opens the card detail (CardBase handles it); only the left
            // button chooses.
            if (eventData.button != PointerEventData.InputButton.Left) return;
            OnChoice();

        }
    }
}

