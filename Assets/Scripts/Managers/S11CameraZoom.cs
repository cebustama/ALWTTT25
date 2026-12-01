using System.Collections;
using UnityEngine;

namespace ALWTTT.Managers
{
    /// <summary>[S11 / D3=B] The moments that pull the camera onto a character.</summary>
    public enum S11ZoomMoment { Convinced, Collapse, GranFinal, FadeHit }   // FadeHit: [ETEREA-2] a faded card hurt a musician

    /// <summary>[S11 / D3=B] Zoom settings, on GigManager so they live in the scene and are
    /// edited in its Inspector. Each moment has its own switch; F12 has a master switch.</summary>
    [System.Serializable]
    public class S11ZoomSettings
    {
        [Tooltip("Un miembro del público queda convencido.")] public bool onConvinced = true;
        [Tooltip("Un músico colapsa (Stress al máximo).")] public bool onCollapse = true;
        [Tooltip("Se juega el Gran Final (Finisher): zoom al músico del solo.")] public bool onGranFinal = true;

        [Range(0.3f, 1f), Tooltip("Tamaño de la vista en el zoom respecto al normal (0,6 = 40 % más cerca).")]
        public float zoom = 0.6f;
        [Range(0f, 1f), Tooltip("Cuánto se centra en el personaje (1 = del todo; menos deja ver el escenario).")]
        public float follow = 0.7f;
        public float inSeconds = 0.4f;
        public float holdSeconds = 0.8f;
        [Tooltip("Segundos extra que el zoom se queda en el músico cuando estalla un Finisher (Claudio, 28-nov).")]
        public float finisherExtraHold = 2f;
        public float outSeconds = 0.4f;

        public bool Wants(S11ZoomMoment m) =>
            m == S11ZoomMoment.Convinced ? onConvinced :
            m == S11ZoomMoment.Collapse || m == S11ZoomMoment.FadeHit ? onCollapse : onGranFinal;
    }

    /// <summary>
    /// [S11 / D3=B] Dramatic zoom: the gig camera eases onto a character, holds, and eases
    /// back to exactly where it was. Runs on unscaled time and never pauses the game: the
    /// music and the turn go on underneath. A click during the zoom skips straight to the
    /// way back. A request while a zoom is running is dropped (song end can convince
    /// several members in the same frame: one zoom, on the first).
    /// Added to the gig camera at runtime by <see cref="GigManager.RequestZoom"/>.
    /// </summary>
    public class S11CameraZoom : MonoBehaviour
    {
        /// <summary>F12 master switch.</summary>
        public static bool Enabled = true;

        private Camera cam;
        private Coroutine running;
        private Vector3 basePos;
        private float baseSize;
        private bool skip;

        public bool Busy => running != null;

        public bool Play(Transform target, S11ZoomMoment moment, S11ZoomSettings s)
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null || target == null || s == null) return false;
            if (running != null)
            {
                Debug.Log($"[S11] Zoom: {moment} en {target.name} descartado (ya hay un zoom en marcha).");
                return false;
            }
            running = StartCoroutine(Run(target, moment, s));
            return true;
        }

        private IEnumerator Run(Transform target, S11ZoomMoment moment, S11ZoomSettings s)
        {
            basePos = cam.transform.position;
            baseSize = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
            skip = false;

            Vector3 focus = FocusPoint(target);
            Vector3 zoomPos = Vector3.Lerp(basePos, new Vector3(focus.x, focus.y, basePos.z), s.follow);
            float zoomSize = baseSize * s.zoom;
            float hold = s.holdSeconds + (moment == S11ZoomMoment.GranFinal ? s.finisherExtraHold : 0f);
            Debug.Log($"[S11] Zoom: {moment} en {target.name} ({s.inSeconds:0.0}+{hold:0.0}+{s.outSeconds:0.0} s, x{1f / s.zoom:0.00}).");

            yield return Ease(basePos, baseSize, zoomPos, zoomSize, s.inSeconds);
            for (float t = 0f; t < hold && !skip; t += Time.unscaledDeltaTime)
            {
                PollSkip();
                yield return null;
            }
            if (skip) Debug.Log("[S11] Zoom: saltado con clic.");
            yield return Ease(cam.transform.position, CurrentSize(), basePos, baseSize, skip ? s.outSeconds * 0.5f : s.outSeconds);
            Restore();
        }

        private IEnumerator Ease(Vector3 fromPos, float fromSize, Vector3 toPos, float toSize, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                PollSkip();
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                cam.transform.position = Vector3.Lerp(fromPos, toPos, k);
                SetSize(Mathf.Lerp(fromSize, toSize, k));
                if (skip && toSize < fromSize) yield break; // skipping on the way in: go back now
                yield return null;
            }
            cam.transform.position = toPos;
            SetSize(toSize);
        }

        private void PollSkip()
        {
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) skip = true;
        }

        private float CurrentSize() => cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
        private void SetSize(float v) { if (cam.orthographic) cam.orthographicSize = v; else cam.fieldOfView = v; }

        private void Restore()
        {
            cam.transform.position = basePos;
            SetSize(baseSize);
            running = null;
        }

        // The middle of what is drawn (sprite bounds), not the pivot at the feet.
        private static Vector3 FocusPoint(Transform t)
        {
            var rs = t.GetComponentsInChildren<SpriteRenderer>();
            if (rs.Length == 0) return t.position;
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b.center;
        }

        // A zoom cut short (scene unload, disable) must not leave the camera zoomed in.
        private void OnDisable()
        {
            if (running == null || cam == null) return;
            StopCoroutine(running);
            Restore();
        }
    }
}
