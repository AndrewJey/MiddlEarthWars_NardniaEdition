using Middlearth.Domain;

namespace Middlearth.Presentation
{
    /// <summary>All the words shown to the players. Every text takes one wording per language, so none can be forgotten.</summary>
    public static partial class Texts
    {
        public static Language Language { get; set; }

        public static string Fight => Say("¡A luchar!", "Fight!", "À luta!", "バトル開始！");
        public static string Attack => Say("Atacar", "Attack", "Atacar", "攻撃");
        public static string Heal => Say("Sanar", "Heal", "Curar", "回復");
        public static string Advance => Say("Avanzar", "Advance", "Avançar", "前進");
        public static string Retreat => Say("Retroceder", "Retreat", "Recuar", "後退");
        public static string Rematch => Say("Revancha", "Rematch", "Revanche", "再戦");
        public static string Choose => Say("Elegir personajes", "Choose fighters", "Escolher personagens", "キャラクター選択");
        public static string Miss => Say("¡Falló!", "Missed!", "Errou!", "ミス！");
        public static string Bleeding => Say("Sangrando", "Bleeding", "Sangrando", "出血中");
        public static string Draw => Say("¡Empate!", "Draw!", "Empate!", "引き分け！");

        public static string Player(int side) =>
            Say("Jugador ", "Player ", "Jogador ", "プレイヤー") + (side + 1);

        public static string Turn(int number, string player) =>
            TurnNumber(number) + "  ·  " + Say($"Juega {player}", $"{player}'s move", $"Vez de {player}", $"{player}の手番");

        public static string Distance(int distance, int max) => distance == 0
            ? Say("Cuerpo a cuerpo", "Melee", "Corpo a corpo", "近接")
            : Say($"Distancia {distance} de {max}", $"Distance {distance} of {max}", $"Distância {distance} de {max}", $"距離 {distance} / {max}");

        public static string Winner(Fighter winner) => Say(
            $"¡{winner.Name} gana!", $"{winner.Name} wins!", $"{winner.Name} vence!", $"{winner.Name}の勝ち！");

        /// <summary>What an attack did, in words.</summary>
        public static string Attacked(string player, AttackResult result)
        {
            if (result.Outcome == AttackOutcome.Missed)
            {
                return Say($"{player} falló el ataque y pierde el turno.", $"{player} missed the attack and loses the turn.", $"{player} errou o ataque e perde o turno.", $"{player} は攻撃を外し、ターンを失った。");
            }

            var news = Say($"{player} causó {result.Damage} de daño.", $"{player} dealt {result.Damage} damage.", $"{player} causou {result.Damage} de dano.", $"{player} は {result.Damage} ダメージを与えた。");
            if (result.BleedApplied)
            {
                news += " " + Say(
                    $"El rival sangra por {CombatRules.BleedTurns} turnos (-{CombatRules.BleedDamage} HP cada uno).",
                    $"The opponent bleeds for {CombatRules.BleedTurns} turns (-{CombatRules.BleedDamage} HP each).",
                    $"O rival sangra por {CombatRules.BleedTurns} turnos (-{CombatRules.BleedDamage} HP cada).",
                    $"相手は{CombatRules.BleedTurns}ターン出血（各ターン -{CombatRules.BleedDamage} HP）。");
            }

            if (result.SelfDamage > 0)
            {
                news += " " + Say(
                    $"El ataque brutal también le cuesta {result.SelfDamage} HP.",
                    $"The brutal strike also costs {result.SelfDamage} HP.",
                    $"O ataque brutal também lhe custa {result.SelfDamage} HP.",
                    $"猛攻の反動で {result.SelfDamage} ダメージを受けた。");
            }

            return news;
        }

        /// <summary>Humans eat, elves cast a spell, orcs drink a potion and beasts sleep.</summary>
        public static string Healed(Fighter fighter, int health)
        {
            var player = fighter.Name;
            if (fighter.Class.IsHuman())
            {
                return Say($"{player} come y recupera {health} HP.", $"{player} eats and recovers {health} HP.", $"{player} come e recupera {health} HP.", $"{player} は食事をして {health} HP 回復した。");
            }

            if (fighter.Class.IsElf())
            {
                return Say($"{player} lanza un hechizo de sanación y recupera {health} HP.", $"{player} casts a healing spell and recovers {health} HP.", $"{player} lança uma magia de cura e recupera {health} HP.", $"{player} は回復魔法を唱え {health} HP 回復した。");
            }

            return fighter.Class.IsOrc()
                ? Say($"{player} bebe una poción: recupera {health} HP ahora y algo más en su próximo turno.", $"{player} drinks a potion: recovers {health} HP now and some more next turn.", $"{player} bebe uma poção: recupera {health} HP agora e mais um pouco no próximo turno.", $"{player} はポーションで {health} HP 回復。次のターンにも追加で回復する。")
                : Say($"{player} duerme y recupera {health} HP.", $"{player} sleeps and recovers {health} HP.", $"{player} dorme e recupera {health} HP.", $"{player} は眠って {health} HP 回復した。");
        }

        public static string Moved(string player, bool forward) => forward
            ? Say($"{player} avanza.", $"{player} advances.", $"{player} avança.", $"{player} が前進した。")
            : Say($"{player} retrocede.", $"{player} retreats.", $"{player} recua.", $"{player} が後退した。");

        public static string HealHint(bool hurt) => hurt
            ? Say("Recupera vida", "Restores health", "Recupera vida", "HPを回復")
            : Say("Vida completa", "Full health", "Vida cheia", "全快");

        public static string AttackHint(bool canAttack, bool ranged)
        {
            if (!canAttack)
            {
                return Say("Fuera de alcance", "Out of range", "Fora de alcance", "射程外");
            }

            return ranged
                ? Say("Alcanza a distancia", "Hits from afar", "Atinge à distância", "遠距離攻撃")
                : Say("Listo para golpear", "Ready to strike", "Pronto para golpear", "攻撃可能");
        }

        public static string MoveHint(MoveLimit limit)
        {
            switch (limit)
            {
                case MoveLimit.FaceToFace: return Say("Límite: cara a cara", "Limit: face to face", "Limite: cara a cara", "限界: 目の前");
                case MoveLimit.MaxDistance: return Say("Límite: distancia máxima", "Limit: maximum distance", "Limite: distância máxima", "限界: 最大距離");
                case MoveLimit.FieldEdge: return Say("Límite: fin del campo", "Limit: edge of the field", "Limite: fim do campo", "限界: 戦場の端");
                default: return Say("1 paso", "1 step", "1 passo", "1歩");
            }
        }

        public static string Fighter(FighterClass fighter)
        {
            switch (fighter)
            {
                case FighterClass.HumanSword: return Say("Caballero", "Knight", "Cavaleiro", "騎士");
                case FighterClass.HumanSniper: return Say("Francotiradora", "Sniper", "Franco-atiradora", "スナイパー");
                case FighterClass.ElfFire: return Say("Elfo de fuego", "Fire Elf", "Elfo do fogo", "火のエルフ");
                case FighterClass.ElfEarth: return Say("Elfa de tierra", "Earth Elf", "Elfa da terra", "土のエルフ");
                case FighterClass.ElfAir: return Say("Elfo de aire", "Air Elf", "Elfo do ar", "風のエルフ");
                case FighterClass.ElfWater: return Say("Elfa de agua", "Water Elf", "Elfa da água", "水のエルフ");
                case FighterClass.OrcAxe: return Say("Orca del hacha", "Axe Orc", "Orc do machado", "斧のオーク");
                case FighterClass.OrcHammer: return Say("Orco del martillo", "Hammer Orc", "Orc do martelo", "ハンマーのオーク");
                case FighterClass.BeastFists: return Say("Tigre", "Tiger", "Tigre", "トラ");
                case FighterClass.BeastSword: return Say("Coneja espadachina", "Sword Rabbit", "Coelha espadachim", "剣士ウサギ");
                default: return fighter.ToString();
            }
        }

        private static string Say(string spanish, string english, string portuguese, string japanese)
        {
            switch (Language)
            {
                case Language.English: return english;
                case Language.Portuguese: return portuguese;
                case Language.Japanese: return japanese;
                default: return spanish;
            }
        }
    }
}
