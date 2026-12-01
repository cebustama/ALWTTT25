// S11 / «El público se hace notar» (2026-11-26, D18=A, D19=A).
// Repo path: Assets/Scripts/Characters/S11AudienceJuice.cs
// Code-only presentation for the audience, valid for any drawing (no Animator, no new art):
// anticipation (squash + hop toward the stage), a big ability banner, hit shake, default SFX
// per action type, and the per-loop reaction during the song. Presentation only: it never
// changes a number. Every motion restores the exact transform it started from.

using System.Collections;
using System.Collections.Generic;
using ALWTTT.Characters.Audience;
using ALWTTT.Enums;
using TMPro;
using UnityEngine;

namespace ALWTTT.Characters
{
    public static class S11AudienceJuice
    {
        // ---- Tuning (one place) ------------------------------------------------------------
        public const float AnticipationSeconds = 0.45f;
        public const float BannerSeconds = 1.5f;
        public const float FocusDim = 0.45f;          // brightness of the members who are NOT acting
        public const float HitShakeSeconds = 0.25f;
        public const float HitShakeAmplitude = 0.12f;

        // ---- Focus: who is acting now (read by AudienceCharacterBase.RefreshSpriteTint) -----
        public static AudienceCharacterBase Focused { get; private set; }

        public static void SetFocus(AudienceCharacterBase actor, IList<AudienceCharacterBase> all)
        {
            Focused = actor;
            if (all == null) return;
            foreach (var a in all) if (a != null) a.S11RefreshTint();
        }

        // ---- Anticipation: crouch, then hop toward the stage, then settle ------------------
        public static IEnumerator Anticipate(Transform body, float stageDirX = -1f)
        {
            if (body == null) yield break;
            Vector3 p0 = body.localPosition, s0 = body.localScale;
            float t = 0f, crouch = AnticipationSeconds * 0.4f, hop = AnticipationSeconds * 0.6f;
            while (t < crouch)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / crouch);
                body.localScale = Vector3.Scale(s0, new Vector3(1f + 0.12f * k, 1f - 0.16f * k, 1f));
                t += Time.deltaTime; yield return null;
            }
            t = 0f;
            while (t < hop)
            {
                float u = t / hop;
                float arc = Mathf.Sin(u * Mathf.PI);                 // up and back down
                float stretch = Mathf.Sin(Mathf.Min(1f, u * 2f) * Mathf.PI); // stretch early
                body.localScale = Vector3.Scale(s0, new Vector3(1f - 0.08f * stretch, 1f + 0.18f * stretch, 1f));
                body.localPosition = p0 + new Vector3(stageDirX * 0.25f * arc, 0.35f * arc, 0f);
                t += Time.deltaTime; yield return null;
            }
            body.localPosition = p0; body.localScale = s0;
        }

        // ---- Hit: a short decaying shake on whoever receives the action --------------------
        public static IEnumerator Shake(Transform body, float amplitude = HitShakeAmplitude,
            float seconds = HitShakeSeconds)
        {
            if (body == null) yield break;
            Vector3 p0 = body.localPosition;
            float t = 0f;
            while (t < seconds && body != null)
            {
                float k = 1f - t / seconds;
                body.localPosition = p0 + new Vector3(
                    Mathf.Sin(t * 90f) * amplitude * k, Mathf.Cos(t * 70f) * amplitude * 0.4f * k, 0f);
                t += Time.deltaTime; yield return null;
            }
            if (body != null) body.localPosition = p0;
        }

        // ---- Banner: the ability name, big, outlined, rising and fading --------------------
        public static void Banner(MonoBehaviour host, Vector3 worldPos, string text, Color color,
            float size = 6f, float seconds = BannerSeconds)
        {
            if (host == null || string.IsNullOrWhiteSpace(text)) return;
            var go = new GameObject("S11_Banner");
            go.transform.position = worldPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.enableWordWrapping = false;
            tmp.outlineWidth = 0.28f;
            tmp.outlineColor = new Color32(18, 10, 32, 255);
            tmp.sortingOrder = 520;   // above the shout bubbles (500)
            host.StartCoroutine(BannerRoutine(go, tmp, seconds));
        }

        private static IEnumerator BannerRoutine(GameObject go, TextMeshPro tmp, float seconds)
        {
            Vector3 p0 = go.transform.position;
            Color c0 = tmp.color;
            float t = 0f;
            while (t < seconds && go != null)
            {
                float u = t / seconds;
                float pop = u < 0.12f ? Mathf.Lerp(0.4f, 1.15f, u / 0.12f)
                          : u < 0.22f ? Mathf.Lerp(1.15f, 1f, (u - 0.12f) / 0.1f) : 1f;
                go.transform.localScale = Vector3.one * pop;
                go.transform.position = p0 + Vector3.up * (0.5f * u);
                tmp.color = new Color(c0.r, c0.g, c0.b, u < 0.7f ? 1f : 1f - (u - 0.7f) / 0.3f);
                t += Time.deltaTime; yield return null;
            }
            if (go != null) Object.Destroy(go);
        }

        // ---- Generic lines (✦ IA, to «Textos pendientes») ----------------------------------
        // Used when a member has no own lines (glossary shout ids react_pos / react_neg).
        private static bool English =>
            ALWTTT.Tooltips.GameText.Glossary != null &&
            ALWTTT.Tooltips.GameText.Glossary.name.EndsWith("_EN");

        private static readonly string[] PosEs = { "¡Eso!", "¡Otra vez!", "¡Así sí!", "¡Me encanta!", "¡Sube eso!" };
        private static readonly string[] PosEn = { "Yeah!", "Again!", "That's it!", "Love it!", "Turn it up!" };
        private static readonly string[] NegEs = { "Meh…", "¿Y esto?", "¡Buuu!", "Qué aburrido…", "¡Otra cosa!" };
        private static readonly string[] NegEn = { "Meh…", "What is this?", "Booo!", "So boring…", "Play something else!" };

        public static string LoopLine(int impression)
        {
            var pool = impression > 0 ? (English ? PosEn : PosEs) : (English ? NegEn : NegEs);
            return pool[Random.Range(0, pool.Length)];
        }

        public static string ConvincedText() => English ? "WON OVER!" : "¡CONVENCIDO!";

        // [KO-1] Floaters over a musician knocked out by a collapse.
        public static string KoText(int loops) => English ? $"KO · {loops}" : $"KO · {loops}";
        public static string KoBackText() => English ? "BACK!" : "¡DE VUELTA!";

        // [INDIF-1] Floater over a member whose Indifference ate a Vibe hit (was a grey "INDIFFERENT").
        public static string BlockedText() => English ? "BLOCKED!" : "¡BLOQUEADO!";
        public static readonly Color BlockedColor = new Color(1f, 0.62f, 0.2f);

        // ---- Colour and default sound per action type --------------------------------------
        public static Color ColorFor(CharacterActionType type) => type switch
        {
            CharacterActionType.AddStress => new Color(1f, 0.36f, 0.36f),
            CharacterActionType.ApplyStatusEffect => new Color(1f, 0.55f, 0.85f),
            CharacterActionType.BlockVibe => new Color(0.55f, 0.85f, 1f),
            CharacterActionType.LoseInspiration => new Color(1f, 0.84f, 0.29f),
            CharacterActionType.MoveToFront => new Color(0.75f, 1f, 0.55f),
            CharacterActionType.AddCardToDeck => new Color(0.72f, 0.66f, 0.95f),   // [ETEREA-2]
            _ => Color.white,
        };

        private static readonly Dictionary<string, AudioClip> _clips = new();

        public static AudioClip DefaultSfx(CharacterActionType type)
        {
            string name = type switch
            {
                CharacterActionType.AddStress => "CardSFX-AddStress",
                CharacterActionType.ApplyStatusEffect => "StageSFX-Lights",
                CharacterActionType.BlockVibe => "CardSFX-HealVibe",
                CharacterActionType.LoseInspiration => "PauseSFX-ScratchBack",
                CharacterActionType.MoveToFront => "Sensory-ReactionNegative",   // [BAL-1] era CrowdJeer (11,5 s, el de perder el gig)
                CharacterActionType.AddCardToDeck => "Sensory-ReactionNegative",  // [ETEREA-2]
                _ => null,
            };
            return Clip(name);
        }

        public static AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/SFXs/" + name);
            if (c == null) Debug.LogWarning($"[S11] Público: no encuentro el sonido Audio/SFXs/{name}.");
            _clips[name] = c;
            return c;
        }
    }
}
