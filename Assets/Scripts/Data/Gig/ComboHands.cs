using System.Collections.Generic;
using MidiGenPlay;

namespace ALWTTT.Data
{
    /// <summary>
    /// [ECON-3 / D57] Los combos de banda como «manos»: cada combinación de roles que suena
    /// tiene nombre y nivel. La mano de un loop es la combinación EXACTA de roles que suenan
    /// (no un subconjunto) y solo se cobra en un loop donde entra alguien.
    /// Vale: base por tamaño (pareja, trío, banda) + (nivel − 1) × lo que da cada nivel.
    /// Los niveles hoy son ajustes de F5 (combo.nivel.&lt;id&gt;); en el juego final los daría la run.
    /// «¡Toda la banda!» no está en la tabla de roles: es la banda completa, tenga el tamaño que tenga.
    /// </summary>
    public static class ComboHands
    {
        public sealed class Def
        {
            public string Id, Name, Title;
            public TrackRole[] Roles;
        }

        public const string FullBandId = "banda";
        public const string FullBandName = "¡TODA LA BANDA!";
        public const string FullBandTitle = "¡Toda la banda!";

        // Los nombres nuevos son provisionales (los dos primeros son los de COMBOS-1;
        // «Instrumental» y «A pulso» los puso Claudio el 1-dic).
        public static readonly Def[] All =
        {
            D("seccion_ritmica", "Sección rítmica", TrackRole.Rhythm, TrackRole.Bassline),
            D("media_luz",       "A media luz",     TrackRole.Backing, TrackRole.Melody),
            D("motor",           "El motor",        TrackRole.Rhythm, TrackRole.Backing),
            D("grito_pelado",    "A grito pelado",  TrackRole.Rhythm, TrackRole.Melody),
            D("colchon",         "El colchón",      TrackRole.Bassline, TrackRole.Backing),
            D("linea_directa",   "Línea directa",   TrackRole.Bassline, TrackRole.Melody),
            D("instrumental",    "Instrumental",    TrackRole.Rhythm, TrackRole.Bassline, TrackRole.Backing),
            D("a_pulso",         "A pulso",         TrackRole.Bassline, TrackRole.Backing, TrackRole.Melody),
            D("power_trio",      "Power trío",      TrackRole.Rhythm, TrackRole.Bassline, TrackRole.Melody),
            D("sin_red",         "Sin red",         TrackRole.Rhythm, TrackRole.Backing, TrackRole.Melody),
        };

        private static Def D(string id, string title, params TrackRole[] roles) =>
            new Def { Id = id, Title = title, Name = title.ToUpperInvariant(), Roles = roles };

        /// <summary>La mano cuyo conjunto de roles es exactamente <paramref name="roles"/> (sin repetidos), o null.</summary>
        public static Def Find(IReadOnlyList<TrackRole> roles)
        {
            if (roles == null || roles.Count < 2) return null;
            foreach (var d in All)
            {
                if (d.Roles.Length != roles.Count) continue;
                bool all = true;
                foreach (var r in d.Roles)
                {
                    bool found = false;
                    for (int i = 0; i < roles.Count; i++) if (roles[i] == r) { found = true; break; }
                    if (!found) { all = false; break; }
                }
                if (all) return d;
            }
            return null;
        }

        public static string LevelKey(string id) => DevTuning.Keys.ComboLevelPrefix + id;

        /// <summary>Nivel de la mano (1 de fábrica).</summary>
        public static int Level(string id) => System.Math.Max(1, DevTuning.Int(LevelKey(id), 1));

        /// <summary>Lo que suma la mano en Big Num: base + (nivel − 1) × porNivel. Base 0 = apagada.</summary>
        public static int Bonus(string id, int baseBonus)
        {
            if (baseBonus <= 0) return 0;
            int perLevel = System.Math.Max(0, DevTuning.Int(DevTuning.Keys.ComboPerLevel, 1));
            return baseBonus + (Level(id) - 1) * perLevel;
        }
    }
}
