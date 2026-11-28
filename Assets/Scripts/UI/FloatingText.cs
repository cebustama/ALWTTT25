using System.Collections;
using TMPro;
using UnityEngine;

namespace ALWTTT.UI
{
    public class FloatingText : MonoBehaviour
    {
        [SerializeField] private float duration = 1;
        [SerializeField] private AnimationCurve scaleCurve;
        [SerializeField] private AnimationCurve yCurve;
        [SerializeField] private AnimationCurve xCurve;
        [SerializeField] private TextMeshProUGUI textField;

        public void PlayText(string text, int xDir, int yDir = -1)
        {
            PlayText(text, xDir, yDir, Color.white);
        }

        public void PlayText(string text, int xDir, int yDir, Color color)
        {
            textField.text = text;
            textField.color = color;
            StartCoroutine(TextRoutine(xDir, yDir));
        }

        public void PlayText(string text, Vector2 dir, Color color)
        {
            textField.text = text;
            textField.color = color;
            StartCoroutine(TextRoutineVec(dir));
        }


        // [S11 / D26=A] Punch variant for Vibe numbers (FxManager.SpawnVibeNumber).
        [SerializeField, Tooltip("[S11] Segundos de más que dura un número de Vibe respecto al texto normal.")]
        private float punchExtraSeconds = 0.5f;

        public void PlayPunch(string text, Vector2 dir, Color color, float sizeMul)
        {
            textField.text = text;
            textField.color = color;
            textField.fontStyle |= FontStyles.Bold;
            textField.overflowMode = TextOverflowModes.Overflow;
            textField.textWrappingMode = TextWrappingModes.NoWrap;
            StartCoroutine(PunchRoutine(dir, Mathf.Max(0.5f, sizeMul)));
        }

        private IEnumerator PunchRoutine(Vector2 dir, float sizeMul)
        {
            const float popIn = 0.12f, settle = 0.14f, fade = 0.35f;
            var baseScale = transform.localScale * sizeMul;
            var d = (dir.sqrMagnitude > 0.0001f) ? dir.normalized : Vector2.up;
            float total = duration + punchExtraSeconds;
            float tilt = Random.Range(-10f, 10f);
            float t = 0f;

            while (t <= total)
            {
                t += Time.deltaTime;
                float s = t < popIn ? Mathf.Lerp(0.2f, 1.4f, t / popIn)
                        : t < popIn + settle ? Mathf.Lerp(1.4f, 1f, (t - popIn) / settle)
                        : 1f;
                transform.localScale = baseScale * s;
                transform.rotation = Quaternion.Euler(0f, 0f, tilt * (1f - Mathf.Clamp01(t / (popIn + settle))));

                // Same drift as the other floating texts, slowed so the number stays readable.
                float u = Mathf.Clamp01(t / total);
                var pos = transform.position;
                pos.x += xCurve.Evaluate(u) * d.x * Time.deltaTime * 0.6f;
                pos.y += yCurve.Evaluate(u) * d.y * Time.deltaTime * 0.6f;
                transform.position = pos;

                textField.alpha = t > total - fade ? Mathf.Clamp01((total - t) / fade) : 1f;
                yield return null;
            }
            Destroy(gameObject);
        }

        private IEnumerator TextRoutine(int xDir, int yDir)
        {
            var waitFrame = new WaitForEndOfFrame();
            var timer = 0f;
            var initalScale = transform.localScale;

            while (timer <= duration)
            {
                timer += Time.deltaTime;
                transform.localScale = scaleCurve.Evaluate(timer / duration) * initalScale;
                var pos = transform.position;
                pos.x += xCurve.Evaluate(timer / duration) * xDir * Time.deltaTime;
                pos.y += yCurve.Evaluate(timer / duration) * yDir * Time.deltaTime;
                transform.position = pos;
                yield return waitFrame;
            }
            Destroy(gameObject);
        }

        private IEnumerator TextRoutineVec(Vector2 dir)
        {
            var waitFrame = new WaitForEndOfFrame();
            var timer = 0f;
            var initalScale = transform.localScale;
            var d = (dir.sqrMagnitude > 0.0001f) ? dir.normalized : Vector2.up;

            while (timer <= duration)
            {
                timer += Time.deltaTime;
                transform.localScale = scaleCurve.Evaluate(timer / duration) * initalScale;
                var pos = transform.position;
                pos.x += xCurve.Evaluate(timer / duration) * d.x * Time.deltaTime;
                pos.y += yCurve.Evaluate(timer / duration) * d.y * Time.deltaTime;
                transform.position = pos;
                yield return waitFrame;
            }
            Destroy(gameObject);
        }
    }
}