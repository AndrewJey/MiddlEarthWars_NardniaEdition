using Middlearth.Domain;

namespace Middlearth.Presentation
{
    /// <summary>All the words shown to the players, in one place so they can be localised later.</summary>
    public static class Texts
    {
        public const string Title = "Middlearth Wars";
        public const string Subtitle = "Batalla en el bosque";
        public const string Fight = "¡A luchar!";
        public const string Attack = "Atacar";
        public const string Heal = "Sanar";
        public const string Advance = "Avanzar";
        public const string Retreat = "Retroceder";
        public const string Rematch = "Revancha";
        public const string Choose = "Elegir personajes";
        public const string Miss = "¡Falló!";
        public const string FullHealth = "Vida completa";
        public const string Draw = "¡Empate!";

        public static string Player(int side) => "Jugador " + (side + 1);

        public static string Turn(int number, int side, string fighter) => $"Turno {number}  ·  {Player(side)}: {fighter}";

        public static string Distance(int distance, int max) =>
            distance == 0 ? "Cuerpo a cuerpo" : $"Distancia {distance} de {max}";

        public static string Winner(int side, string fighter) => $"¡{Player(side)} gana con {fighter}!";

        public static string AttackHint(bool canAttack, bool ranged) =>
            canAttack ? (ranged ? "Alcanza a distancia" : "Listo para golpear") : "Fuera de alcance";

        public static string MoveHint(MoveLimit limit)
        {
            switch (limit)
            {
                case MoveLimit.FaceToFace: return "Límite: cara a cara";
                case MoveLimit.MaxDistance: return "Límite: distancia máxima";
                case MoveLimit.FieldEdge: return "Límite: fin del campo";
                default: return "1 paso";
            }
        }
    }
}
