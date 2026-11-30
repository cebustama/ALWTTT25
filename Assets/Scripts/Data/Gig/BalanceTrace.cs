using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ALWTTT.Data
{
    /// <summary>
    /// [BAL-1] Registro de balance de un gig: qué paga cada loop y cada canción, y si a ese
    /// ritmo el gig se gana. Escribe las líneas [BAL-1] de la consola (siempre visibles) y
    /// guarda los datos en bruto; la telemetría de Dev Mode los copia en su registro
    /// (DevTelemetry/ultimo_gig.json y gig_runs_*.jsonl), donde un script calcula indicadores.
    ///
    /// Regla: aquí se guardan HECHOS (números de la partida), no indicadores. Un indicador
    /// nuevo se añade en Tools/telemetria/resumen.py sin tocar el juego.
    ///
    /// Solo lectura: GigManager y CardBase le pasan valores; no cambia nada del juego.
    /// </summary>
    public static class BalanceTrace
    {
        public const string Tag = "[BAL-1]";

        [Serializable]
        public class MemberState
        {
            public string name;
            public int index;
            public int remaining;   // Vibe que le falta para quedar convencido
            public int max;
            public bool convinced;
            public bool blocked;    // tapado por un Alto
        }

        [Serializable]
        public class LoopTrace
        {
            public int loop;            // 1-based dentro de la parte
            public int loopsInPart;
            public bool bonus;          // loop extra (Finisher u otro)
            public int bigNumBefore;
            public int bigNumAfter;
            public int bigNumPromised;  // -1 = no había previsión
            public float hypeDelta;
            public string combos;       // manos y Capas cobradas
            public float capas;
            public int inspiration;     // ★ al acabar el loop
            public float overload;      // 1 = sin Overload
        }

        [Serializable]
        public class FinisherTrace
        {
            public string card;
            public int baseVibe;
            public float mult;
            public int perTarget;
            public int loop;
        }

        [Serializable]
        public class SongTrace
        {
            public int song;            // 1-based
            public float startHype;
            public int startBigNum;
            public List<MemberState> start = new List<MemberState>();
            public List<LoopTrace> loops = new List<LoopTrace>();
            public List<FinisherTrace> finishers = new List<FinisherTrace>();
            public List<MemberState> end = new List<MemberState>();
            public bool finished;
        }

        [Serializable]
        public class GigTrace
        {
            public string encounter;
            public int requiredSongs;
            public string state = "en curso";   // "en curso" | "ganado" | "perdido"
            public string cause;
            public List<SongTrace> songs = new List<SongTrace>();
        }

        public static GigTrace Current { get; private set; } = new GigTrace();

        /// <summary>Se dispara al cerrar cada canción y al acabar el gig (Dev Mode guarda una foto).</summary>
        public static event Action Changed;

        private static SongTrace Song => Current.songs.Count > 0 ? Current.songs[Current.songs.Count - 1] : null;
        private static int _lastLoop;

        public static void BeginGig(string encounter, int requiredSongs)
        {
            Current = new GigTrace { encounter = encounter, requiredSongs = requiredSongs };
            Debug.Log($"{Tag} Gig '{encounter}': {requiredSongs} canción(es) para convencer al público.");
        }

        public static void BeginSong(int songIndex, float startHype, int startBigNum, List<MemberState> members)
        {
            var s = Song;
            if (s != null && s.song == songIndex + 1 && !s.finished)
            {
                // La misma canción se vuelve a preparar (p. ej. reinicio): se reemplaza.
                Current.songs.RemoveAt(Current.songs.Count - 1);
            }
            Current.songs.Add(new SongTrace
            {
                song = songIndex + 1, startHype = startHype, startBigNum = startBigNum,
                start = members ?? new List<MemberState>()
            });
            _lastLoop = 0;
        }

        public static void Loop(LoopTrace t)
        {
            var s = Song;
            if (s == null || t == null) return;
            s.loops.Add(t);
            _lastLoop = t.loop;

            string promised = t.bigNumPromised < 0 ? "sin previsión"
                : t.bigNumPromised == t.bigNumAfter ? $"previsto {t.bigNumPromised} ✓"
                : $"previsto {t.bigNumPromised} ✗ DISTINTO";
            Debug.Log($"{Tag} Canción {s.song}/{Current.requiredSongs} · loop {t.loop}/{t.loopsInPart}" +
                      (t.bonus ? " (extra)" : "") +
                      $": Big Num {t.bigNumBefore} → {t.bigNumAfter} ({promised})" +
                      (string.IsNullOrEmpty(t.combos) ? " · sin combos" : $" · {t.combos}") +
                      (t.overload > 1f ? $" · Overload ×{F(t.overload)}" : "") +
                      $" · ★{t.inspiration}");
        }

        public static void Finisher(string card, int baseVibe, float mult, int perTarget)
        {
            var s = Song;
            if (s == null) return;
            s.finishers.Add(new FinisherTrace { card = card, baseVibe = baseVibe, mult = mult, perTarget = perTarget, loop = _lastLoop + 1 });
        }

        public static void EndSong(List<MemberState> members)
        {
            var s = Song;
            if (s == null || s.finished) return;
            s.end = members ?? new List<MemberState>();
            s.finished = true;

            var sb = new StringBuilder();
            sb.Append($"{Tag} Fin de la canción {s.song}/{Current.requiredSongs}:");
            foreach (var m in s.end)
            {
                int before = StartRemaining(s, m);
                int paid = Mathf.Max(0, before - m.remaining);
                sb.Append($" {m.name} +{paid}");
                sb.Append(m.convinced ? " (convencido)" : $" ({m.remaining}/{m.max} por convencer{(m.blocked ? ", tapado" : "")})");
                sb.Append(" ·");
            }
            if (sb[sb.Length - 1] == '·') sb.Length -= 2;
            sb.Append(" → ").Append(Projection());
            Debug.Log(sb.ToString());
            Changed?.Invoke();
        }

        public static void EndGig(bool won, string cause)
        {
            Current.state = won ? "ganado" : "perdido";
            Current.cause = cause;
            int songs = Current.songs.Count;
            int finishers = 0;
            foreach (var s in Current.songs) finishers += s.finishers.Count;

            var sb = new StringBuilder();
            sb.Append($"{Tag} Fin del gig '{Current.encounter}': {(won ? "GANADO" : "PERDIDO")} en la canción {songs}/{Current.requiredSongs}");
            if (!won && !string.IsNullOrEmpty(cause)) sb.Append($" ({cause})");
            sb.Append($" · Finishers jugados: {finishers}");
            var last = songs > 0 ? Current.songs[songs - 1] : null;
            var final = last != null && last.end.Count > 0 ? last.end : last?.start;
            if (final != null)
            {
                sb.Append(" · Vibe total:");
                foreach (var m in final)
                    sb.Append($" {m.name} {m.max - m.remaining}/{m.max}");
            }
            Debug.Log(sb.ToString());
            Changed?.Invoke();
        }

        /// <summary>A este ritmo (media de lo pagado por canción), ¿en qué canción cae cada uno?</summary>
        public static string Projection()
        {
            int done = 0;
            foreach (var s in Current.songs) if (s.finished) done++;
            var last = Song;
            if (last == null || done == 0) return "sin datos";

            int worst = 0;
            string worstName = null;
            bool anyLeft = false;
            foreach (var m in last.end)
            {
                if (m.convinced) continue;
                anyLeft = true;
                float perSong = (m.max - m.remaining) / (float)done;
                int falls = perSong <= 0f ? int.MaxValue : done + Mathf.CeilToInt(m.remaining / perSong);
                if (falls > worst) { worst = falls; worstName = m.name; }
            }
            if (!anyLeft) return "todos convencidos";
            if (worst == int.MaxValue) return $"a este ritmo PIERDES: {worstName} no ha recibido nada";
            return worst <= Current.requiredSongs
                ? $"a este ritmo GANAS: el último, {worstName}, cae en la canción {worst}"
                : $"a este ritmo PIERDES: {worstName} caería en la canción {worst} y hay {Current.requiredSongs}";
        }

        private static int StartRemaining(SongTrace s, MemberState m)
        {
            foreach (var x in s.start) if (x.index == m.index) return x.remaining;
            return m.remaining;
        }

        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
