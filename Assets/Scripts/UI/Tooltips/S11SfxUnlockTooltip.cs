using ALWTTT.Managers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ALWTTT.Tooltips
{
    /// <summary>
    /// [S11] Hover on the reward screen's «Desbloqueado para el próximo gig: …» line: what a
    /// venue effect is and what this one gives. Basic for now (Claudio, 26-nov); later each
    /// effect will carry its own rule (a Hype multiplier, a status on the whole audience…).
    /// Numbers come from the gig's GigPresentationSO, the same source the gig uses.
    /// Text is ✦ IA, pending Claudio's review in «Textos pendientes».
    /// </summary>
    public class S11SfxUnlockTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private int stage;

        public void Init(int sfxStage) => stage = sfxStage;

        public static string StageName(int s) =>
            s == 1 ? "luces" : s == 2 ? "humo" : s == 3 ? "fuego" : $"efecto {s}";

        public void OnPointerEnter(PointerEventData eventData)
        {
            var tm = TooltipManager.Instance;
            if (tm == null || stage < 1) return;

            var pres = GigManager.Instance != null ? GigManager.Instance.Presentation : null;
            string when = "cuando el <link=hype>Hype</link> de la canción sube lo bastante";
            string gain = "todo el público gana <link=vibe>Vibe</link>";
            if (pres != null)
            {
                float t = stage == 1 ? pres.SongHypeStage1Threshold
                        : stage == 2 ? pres.SongHypeStage2Threshold
                        : pres.SongHypeStage3Threshold;
                int vibe = Mathf.RoundToInt(pres.GetSfxBonusVibe(stage));
                when = $"cuando el <link=hype>Hype</link> de la canción llega a {t:0.##}";
                if (vibe > 0) gain = $"todo el público gana +{vibe} de <link=vibe>Vibe</link>";
            }

            string header = $"Efecto del local: {StageName(stage)}";
            string fx = stage == 1 ? "se encienden las luces" : stage == 2 ? "sale el humo"
                      : stage == 3 ? "salta el fuego" : "se activa el efecto";
            string body = $"El local se suma al concierto: {when}, {fx} y {gain}. " +
                          "Funciona desde el próximo gig.";

            tm.ShowTooltip(body, header, transform, cam: null);
        }

        public void OnPointerExit(PointerEventData eventData) => TooltipManager.Instance?.HideTooltip();
        private void OnDisable() => TooltipManager.Instance?.HideTooltip();
    }
}
