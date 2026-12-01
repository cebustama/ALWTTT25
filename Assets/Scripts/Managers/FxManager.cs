using ALWTTT.Enums;
using ALWTTT.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ALWTTT.Managers
{
    public class FxManager : MonoBehaviour
    {
        public FxManager() { }

        public static FxManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private List<FxBundle> fxList;

        [Header("Floating Text")]
        [SerializeField] private FloatingText floatingTextPrefab;

        public Dictionary<FxType, GameObject> FxDict { get; private set; } =
            new Dictionary<FxType, GameObject>();
        public List<FxBundle> FxList => fxList;

        #region Setup
        private void Awake()
        {
            if (Instance)
            {
                Destroy(gameObject);
                return;
            }
            else
            {
                transform.parent = null;
                Instance = this;
                DontDestroyOnLoad(gameObject);
                for (int i = 0; i < Enum.GetValues(typeof(FxType)).Length; i++)
                {
                    FxDict.Add(
                        (FxType)i,
                        FxList.FirstOrDefault(x => x.FxType == (FxType)i)?.FxPrefab
                    );
                }
            }
        }
        #endregion

        public void SpawnFloatingText(
            Transform targetTransform, string text, int xDir = 0, int yDir = -1)
        {
            SpawnFloatingText(targetTransform, text, xDir, yDir, Color.white);
        }

        public void SpawnFloatingText(
            Transform targetTransform, string text, int xDir, int yDir, Color color)
        {
            var cloneText = Instantiate(
                floatingTextPrefab, targetTransform.position, Quaternion.identity);

            if (xDir == 0) xDir = Random.value >= 0.5f ? 1 : -1;

            cloneText.PlayText(text, xDir, yDir, color);
        }

        public void SpawnFloatingText(Transform tr, string text, Vector2 dir, Color color)
        {
            var ft = Instantiate(floatingTextPrefab, tr.position, Quaternion.identity);

            ft.PlayText(text, dir, color);
        }

        /// <summary>[ETEREA-1 / D7=B] Punch text drawn by another camera: the hand camera only
        /// renders the card layer, so the text takes that layer (all children) and sorts on top.</summary>
        public void SpawnPunchTextOnLayer(Vector3 pos, string text, Color color, float sizeMul, int layer, int sortingOrder)
        {
            if (floatingTextPrefab == null) return;
            var ft = Instantiate(floatingTextPrefab, pos, Quaternion.identity);
            foreach (var t in ft.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            foreach (var c in ft.GetComponentsInChildren<Canvas>(true)) { c.overrideSorting = true; c.sortingOrder = sortingOrder; }
            ft.PlayPunch(text, Vector2.up, color, sizeMul);
        }

        /// <summary>[S11 / D26=A] Vibe number with a punch: pops in tilted and oversized,
        /// settles, drifts like the other floating texts and fades. Size grows with the hit.</summary>
        public void SpawnVibeNumber(Transform tr, string text, Vector2 dir, Color color, float sizeMul)
            => SpawnVibeNumberAt(tr.position, text, dir, color, sizeMul);

        public void SpawnVibeNumberAt(Vector3 pos, string text, Vector2 dir, Color color, float sizeMul)
        {
            var ft = Instantiate(floatingTextPrefab, pos, Quaternion.identity);
            ft.PlayPunch(text, dir, color, sizeMul);
        }

        public void PlayFx(Transform targetTransform, FxType targetFx)
        {
            Instantiate(FxDict[targetFx], targetTransform);
        }
    }

    [Serializable]
    public class FxBundle
    {
        [SerializeField] private FxType fxType;
        [SerializeField] private GameObject fxPrefab;

        public FxType FxType => fxType;
        public GameObject FxPrefab => fxPrefab;
    }
}