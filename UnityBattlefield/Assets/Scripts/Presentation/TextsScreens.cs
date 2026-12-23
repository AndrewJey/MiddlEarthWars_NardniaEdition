using System;
using System.Collections.Generic;
using System.Globalization;
using Middlearth.Domain;

namespace Middlearth.Presentation
{
    /// <summary>The words of the menus, lists, rules and credits.</summary>
    public static partial class Texts
    {
        public const string Title = "Middlearth Wars";
        public const string Edition = "Nardnia Edition";

        public static string Subtitle => Say("Batalla por turnos en el bosque", "Turn-based battle in the forest", "Batalha em turnos na floresta", "森のターン制バトル");
        public static string NewGame => Say("Nueva partida", "New match", "Nova partida", "新しい対戦");
        public static string Continue => Say("Continuar partida guardada", "Continue saved battle", "Continuar partida salva", "保存した対戦を再開");
        public static string Stats => Say("Estadísticas", "Stats", "Estatísticas", "統計");
        public static string Rules => Say("Reglas y documentación", "Rules & docs", "Regras e documentação", "ルールとドキュメント");
        public static string Credits => Say("Créditos", "Credits", "Créditos", "クレジット");
        public static string NightMode => Say("Modo nocturno", "Night mode", "Modo noturno", "ナイトモード");
        public static string Menu => Say("Menú", "Menu", "Menu", "メニュー");
        public static string Back => Say("Volver", "Back", "Voltar", "戻る");
        public static string Accept => Say("Aceptar", "OK", "OK", "OK");
        public static string Cancel => Say("Cancelar", "Cancel", "Cancelar", "キャンセル");

        public static string SetUp => Say("Configurar partida", "Set up match", "Configurar partida", "対戦設定");
        public static string LoadBattle => Say("Cargar partida", "Load battle", "Carregar partida", "対戦を読み込む");
        public static string MissingData => Say("Datos incompletos", "Incomplete data", "Dados incompletos", "未入力のデータ");

        public static string MissingNames => Say(
            "Escribe el nombre de los dos jugadores.",
            "Enter the names of both players.",
            "Informe o nome dos dois jogadores.",
            "両プレイヤーの名前を入力してください。");

        public static string NameHint(int side) => Say(
            $"Nombre del jugador {side + 1}", $"Player {side + 1} name", $"Nome do jogador {side + 1}", $"プレイヤー{side + 1}の名前");

        public static string Save => Say("Guardar", "Save", "Salvar", "保存");
        public static string SaveAccept => Save;

        public static string SaveQuestion => Say(
            "Ingresa un nombre para esta partida guardada.",
            "Enter a name for this saved battle.",
            "Informe um nome para esta partida salva.",
            "セーブデータの名前を入力してください。");

        public static string Saved => Say("Partida guardada correctamente.", "Battle saved successfully.", "Partida salva com sucesso.", "対戦を保存しました。");
        public static string NotSaved => Say("No se pudo guardar la partida.", "Unable to save the battle.", "Não foi possível salvar a partida.", "対戦を保存できませんでした。");
        public static string NotLoaded => Say("No se pudo cargar la partida.", "The battle could not be loaded.", "Não foi possível carregar a partida.", "対戦を読み込めませんでした。");
        public static string ChooseSaved => Say("Selecciona una partida guardada", "Select a saved battle", "Selecione uma partida salva", "セーブデータを選択");
        public static string NoSaved => Say("Aún no hay partidas guardadas.", "No saved battles yet.", "Ainda não há partidas salvas.", "セーブデータがまだありません。");
        public static string Leave => Say("Salir", "Leave", "Sair", "終了");

        public static string LeaveQuestion => Say(
            "¿Volver al menú? Se pierde lo que no hayas guardado.",
            "Back to the menu? Anything you have not saved is lost.",
            "Voltar ao menu? O que não foi salvo será perdido.",
            "メニューに戻りますか？保存していない内容は失われます。");

        public static string LoadQuestion(string name) => Say($"¿Deseas cargar \"{name}\"?", $"Load \"{name}\"?", $"Deseja carregar \"{name}\"?", $"「{name}」を読み込みますか？");

        public static string SaveName(Battle battle) =>
            $"{battle.FighterAt(0).Name} vs {battle.FighterAt(1).Name} - {TurnNumber(battle.TurnNumber)}";

        public static string SavedDetails(SavedBattle saved) =>
            $"{saved.Fighters[0].Name} vs {saved.Fighters[1].Name}  ·  {TurnNumber(saved.TurnNumber)}  ·  {Date(saved.SavedAt)}";

        public static string ViewStats => Say("Ver estadísticas", "View stats", "Ver estatísticas", "統計を見る");
        public static string BackToMenu => Say("Volver al menú", "Back to the menu", "Voltar ao menu", "メニューへ戻る");

        public static string Remaining(Fighter fighter) =>
            $"{fighter.Name}  ·  {RaceAndWeapon(fighter.Class)}  ·  {Say("Vida restante", "Remaining HP", "Vida restante", "残りHP")}: {fighter.Health}/{fighter.MaxHealth}";

        public static string PlayerStats => Say("Estadísticas de jugadores", "Player statistics", "Estatísticas dos jogadores", "プレイヤー統計");
        public static string NoMatches => Say("Aún no hay partidas terminadas.", "No finished matches yet.", "Ainda não há partidas terminadas.", "終了した対戦はまだありません。");

        public static string Record(PlayerRecord player) =>
            $"{Say("Ganadas", "Wins", "Vitórias", "勝利")}: {player.Wins}   " +
            $"{Say("Perdidas", "Losses", "Derrotas", "敗北")}: {player.Losses}   " +
            $"{Say("Empates", "Draws", "Empates", "引き分け")}: {player.Draws}\n" +
            $"{Say("Último personaje", "Last fighter", "Último personagem", "最後のキャラクター")}: {RaceAndWeapon(player.LastClass)}";

        public static string History(int shown, int total)
        {
            var title = Say("Historial de partidas", "Match history", "Histórico de partidas", "対戦履歴");
            return shown == total ? title : $"{title} ({shown} / {total})";
        }

        public static string MatchWinner(MatchRecord match) => match.Winner == MatchRecord.Draw
            ? Say("Empate", "Draw", "Empate", "引き分け")
            : $"{Say("Ganador", "Winner", "Vencedor", "勝者")}: {match.Names[match.Winner]}";

        public static string MatchDetails(MatchRecord match) =>
            $"{Date(match.PlayedAt)}\n{MatchPlayer(match, 0)}\n{MatchPlayer(match, 1)}";

        public static string RaceAndWeapon(FighterClass fighter)
        {
            switch (fighter)
            {
                case FighterClass.HumanSword: return Say("Humano (Espada)", "Human (Sword)", "Humano (Espada)", "人間（剣）");
                case FighterClass.HumanSniper: return Say("Humano (Rifle francotirador)", "Human (Sniper rifle)", "Humano (Rifle de precisão)", "人間（スナイパーライフル）");
                case FighterClass.ElfFire: return Say("Elfo (Fuego)", "Elf (Fire)", "Elfo (Fogo)", "エルフ（火）");
                case FighterClass.ElfEarth: return Say("Elfo (Tierra)", "Elf (Earth)", "Elfo (Terra)", "エルフ（土）");
                case FighterClass.ElfAir: return Say("Elfo (Aire)", "Elf (Air)", "Elfo (Ar)", "エルフ（風）");
                case FighterClass.ElfWater: return Say("Elfo (Agua)", "Elf (Water)", "Elfo (Água)", "エルフ（水）");
                case FighterClass.OrcAxe: return Say("Orco (Hacha)", "Orc (Axe)", "Orc (Machado)", "オーク（斧）");
                case FighterClass.OrcHammer: return Say("Orco (Martillo)", "Orc (Hammer)", "Orc (Martelo)", "オーク（ハンマー）");
                case FighterClass.BeastFists: return Say("Bestia (Puños)", "Beast (Fists)", "Fera (Punhos)", "ビースト（拳）");
                case FighterClass.BeastSword: return Say("Bestia (Espada)", "Beast (Sword)", "Fera (Espada)", "ビースト（剣）");
                default: return fighter.ToString();
            }
        }

        public static string FilesPlace => Say(
            "Las estadísticas y las partidas guardadas están en esta carpeta:",
            "Stats and saved battles are in this folder:",
            "As estatísticas e as partidas salvas estão nesta pasta:",
            "統計とセーブデータの保存先:");

        public static string CopyLog => Say("Copiar ruta del registro de errores", "Copy the path of the error log", "Copiar caminho do log de erros", "エラーログのパスをコピー");
        public static string Copied => Say("Ruta copiada al portapapeles.", "Path copied to the clipboard.", "Caminho copiado para a área de transferência.", "パスをクリップボードにコピーしました。");

        public static IEnumerable<(string Heading, string Body)> RulesPage
        {
            get
            {
                yield return (Say("Cómo se juega", "How to play", "Como se joga", "遊び方"), Say(
                    "• Dos jugadores comparten el dispositivo y se turnan.\n• Cada uno escribe su nombre y elige raza y arma o elemento.\n• Todos comienzan con 100 HP, excepto los elfos de agua, con 115 HP.",
                    "• Two players share the device and take turns.\n• Each one enters a name and picks a race and a weapon or element.\n• Everyone starts with 100 HP, except water elves, with 115 HP.",
                    "• Dois jogadores compartilham o dispositivo e se revezam.\n• Cada um informa seu nome e escolhe raça e arma ou elemento.\n• Todos começam com 100 HP, exceto os elfos da água, com 115 HP.",
                    "• 1台の端末を2人で交代しながら遊びます。\n• 名前を入力し、種族と武器または属性を選びます。\n• 基本HPは100、水のエルフだけ115です。"));
                yield return (Say("Humanos", "Humans", "Humanos", "人間"), Say(
                    "• Espada: daño base 1–5 con +20% adicional.\n• Rifle francotirador: 1–5 cuerpo a cuerpo, 10–20 a distancia.\n• Sanación: comer recupera 42%–48% de la vida perdida.",
                    "• Sword: base damage 1–5 with a +20% bonus.\n• Sniper rifle: 1–5 in melee, 10–20 at range.\n• Healing: eating restores 42%–48% of the lost HP.",
                    "• Espada: dano 1–5 com bônus de 20%.\n• Rifle de precisão: 1–5 no corpo a corpo, 10–20 à distância.\n• Cura: comer recupera 42%–48% da vida perdida.",
                    "• 剣: 基本ダメージ1〜5に20%追加。\n• スナイパーライフル: 近接1〜5、遠距離10〜20。\n• 回復: 食事で失ったHPの42〜48%を回復。"));
                yield return (Say("Elfos", "Elves", "Elfos", "エルフ"), Say(
                    "• Fuego: daño base con +40%.\n• Tierra: +1 de daño y mayor precisión.\n• Aire: ataca a distancia, con más daño, y esquiva mejor.\n• Agua: 115 HP iniciales y mejor curación.\n• Sanación: un hechizo recupera 65% de la vida perdida (75%–90% con agua).",
                    "• Fire: +40% damage.\n• Earth: +1 damage and higher accuracy.\n• Air: attacks from afar, for more damage, and dodges better.\n• Water: starts at 115 HP and heals more.\n• Healing: a spell restores 65% of the lost HP (75%–90% with water).",
                    "• Fogo: +40% de dano.\n• Terra: +1 de dano e mais precisão.\n• Ar: ataca à distância, com mais dano, e esquiva melhor.\n• Água: 115 HP iniciais e cura superior.\n• Cura: uma magia recupera 65% da vida perdida (75%–90% com água).",
                    "• 火: ダメージ+40%。\n• 土: ダメージ+1と命中率向上。\n• 風: 遠距離攻撃と火力アップ、回避力も高い。\n• 水: 初期HP115で回復量が多い。\n• 回復: 魔法で失ったHPの65%を回復（水は75〜90%）。"));
                yield return (Say("Orcos", "Orcs", "Orcs", "オーク"), Say(
                    "• Hacha: 1–5 de daño y sangrado (-3 HP por 2 turnos).\n• Martillo: 2–7 de daño.\n• Sanación: una poción recupera 25%–45% ahora y 5%–25% en el próximo turno.",
                    "• Axe: 1–5 damage plus bleeding (-3 HP for 2 turns).\n• Hammer: 2–7 damage.\n• Healing: a potion restores 25%–45% now and 5%–25% next turn.",
                    "• Machado: 1–5 de dano e sangramento (-3 HP por 2 turnos).\n• Martelo: 2–7 de dano.\n• Cura: uma poção recupera 25%–45% agora e 5%–25% no próximo turno.",
                    "• 斧: ダメージ1〜5と2ターンの出血（-3 HP）。\n• ハンマー: ダメージ2〜7。\n• 回復: ポーションで25〜45%、次のターンにさらに5〜25%回復。"));
                yield return (Say("Bestias", "Beasts", "Feras", "ビースト"), Say(
                    "• Puños: 20–30 de daño, pero quien ataca pierde 10 HP.\n• Espada: 1–10 de daño.\n• Sanación: dormir recupera 50% de la vida perdida.",
                    "• Fists: 20–30 damage, but the attacker loses 10 HP.\n• Sword: 1–10 damage.\n• Healing: sleeping restores 50% of the lost HP.",
                    "• Punhos: 20–30 de dano, mas quem ataca perde 10 HP.\n• Espada: 1–10 de dano.\n• Cura: dormir recupera 50% da vida perdida.",
                    "• 拳: ダメージ20〜30、ただし自分も10ダメージ。\n• 剣: ダメージ1〜10。\n• 回復: 眠ると失ったHPの50%を回復。"));
                yield return (Say("Distancia y turnos", "Distance & turns", "Distância e turnos", "距離とターン"), Say(
                    "• La distancia inicia en 2; 0 es cuerpo a cuerpo y 3 es la máxima.\n• A distancia solo atacan el rifle francotirador y la magia de aire.\n• En cada turno puedes atacar, sanar, avanzar o retroceder.\n• Si fallas un ataque, pierdes el turno.\n• El campo tiene final: quien llega al borde no puede retroceder más.",
                    "• Distance starts at 2; 0 is melee and 3 is the maximum.\n• From afar only the sniper rifle and air magic can attack.\n• Each turn you may attack, heal, advance or retreat.\n• If you miss an attack, you lose the turn.\n• The field has an end: whoever reaches the edge cannot retreat any further.",
                    "• A distância começa em 2; 0 é corpo a corpo e 3 é a máxima.\n• À distância só atacam o rifle de precisão e a magia de ar.\n• Em cada turno você pode atacar, curar, avançar ou recuar.\n• Se errar um ataque, você perde o turno.\n• O campo tem fim: quem chega à borda não pode recuar mais.",
                    "• 距離は2から始まり、0が近接、3が最大です。\n• 離れているときに攻撃できるのはスナイパーライフルと風魔法だけです。\n• 各ターンに攻撃、回復、前進、後退のどれかを選びます。\n• 攻撃を外すとターンを失います。\n• 戦場には端があり、それ以上は後退できません。"));
                yield return (Say("Victoria", "Victory", "Vitória", "勝利条件"), Say(
                    "• Si un jugador llega a 0 HP, gana el otro.\n• Si ambos llegan a 0 HP a la vez, es empate.",
                    "• If a player drops to 0 HP, the other one wins.\n• If both reach 0 HP at once, it's a draw.",
                    "• Se um jogador chega a 0 HP, o outro vence.\n• Se ambos chegam a 0 HP ao mesmo tempo, é empate.",
                    "• どちらかのHPが0になれば相手の勝ちです。\n• 同時に0になれば引き分けです。"));
                yield return (Say("Teclas", "Keys", "Teclas", "キー操作"), Say(
                    "• A y D, o las flechas: mover.\n• Espacio: atacar.\n• H: sanar.\n• Esc: volver.",
                    "• A and D, or the arrows: move.\n• Space: attack.\n• H: heal.\n• Esc: back.",
                    "• A e D, ou as setas: mover.\n• Espaço: atacar.\n• H: curar.\n• Esc: voltar.",
                    "• AとD、または矢印: 移動。\n• スペース: 攻撃。\n• H: 回復。\n• Esc: 戻る。"));
                yield return (Say("Cómo está hecho", "How it is made", "Como é feito", "しくみ"), Say(
                    "• Reglas (Battle, Arena, CombatRules): turnos, distancia, daño y curación.\n• Presentación (BattleDirector, Navigator, pantallas): dibuja lo que las reglas deciden.\n• Datos (Storage): al terminar cada combate guarda el resultado y las estadísticas de ambos jugadores.",
                    "• Rules (Battle, Arena, CombatRules): turns, distance, damage and healing.\n• Presentation (BattleDirector, Navigator, screens): draws what the rules decide.\n• Data (Storage): when a battle ends it saves the result and the stats of both players.",
                    "• Regras (Battle, Arena, CombatRules): turnos, distância, dano e cura.\n• Apresentação (BattleDirector, Navigator, telas): desenha o que as regras decidem.\n• Dados (Storage): ao fim de cada combate salva o resultado e as estatísticas dos dois jogadores.",
                    "• ルール（Battle、Arena、CombatRules）: ターン、距離、ダメージ、回復。\n• 表示（BattleDirector、Navigator、各画面）: ルールの結果を描きます。\n• データ（Storage）: 対戦が終わるたびに結果と両プレイヤーの統計を保存します。"));
            }
        }

        public static IEnumerable<(string Heading, string Body)> CreditsPage
        {
            get
            {
                yield return (Say("Integrantes del proyecto", "Project team", "Integrantes do projeto", "プロジェクトメンバー"), Say(
                    "• High GPT-5.1-Codex Plus de AndrewJey – Programación y lógica del juego\n• Chat GTP-5.1 Extended Thinking Plus con Sora – Diseño de UI / Imágenes\n• Andrés J. Jiménez Leandro, DBA – Bases de datos / Persistencia\n• BMAD Claude Agent – Pruebas / Documentación",
                    "• High GPT-5.1-Codex Plus by AndrewJey – Programming & game logic\n• Chat GTP-5.1 Extended Thinking Plus with Sora – UI / Art design\n• Andrés J. Jiménez Leandro, DBA – Databases / Persistence\n• BMAD Claude Agent – Testing / Documentation",
                    "• High GPT-5.1-Codex Plus de AndrewJey – Programação e lógica do jogo\n• Chat GTP-5.1 Extended Thinking Plus com Sora – Design de UI / Imagens\n• Andrés J. Jiménez Leandro, DBA – Banco de dados / Persistência\n• BMAD Claude Agent – Testes / Documentação",
                    "• High GPT-5.1-Codex Plus（AndrewJey）– プログラミング／ゲームロジック\n• Chat GTP-5.1 Extended Thinking Plus（Sora）– UI／画像デザイン\n• Andrés J. Jiménez Leandro, DBA – データベース／永続化\n• BMAD Claude Agent – テスト／ドキュメント"));
                yield return (Say("Tecnologías utilizadas", "Technologies", "Tecnologias", "使用技術"), Say(
                    "• Esta versión: Unity 6 (C#) para Windows y Android, con archivos JSON para guardar los datos.\n• Juego original: .NET MAUI (C#), SQLite, Visual Studio Code y Visual Studio 2022 Community.",
                    "• This version: Unity 6 (C#) for Windows and Android, with JSON files to keep the data.\n• Original game: .NET MAUI (C#), SQLite, Visual Studio Code and Visual Studio 2022 Community.",
                    "• Esta versão: Unity 6 (C#) para Windows e Android, com arquivos JSON para guardar os dados.\n• Jogo original: .NET MAUI (C#), SQLite, Visual Studio Code e Visual Studio 2022 Community.",
                    "• このバージョン: Unity 6（C#）、Windows と Android、データは JSON ファイルに保存。\n• オリジナル: .NET MAUI（C#）、SQLite、Visual Studio Code、Visual Studio 2022 Community。"));
                yield return (Say("Imágenes", "Images", "Imagens", "画像"), Say(
                    "Las imágenes de personajes han sido generadas por IA, a solicitud del encargado del proyecto, AndrewJey.",
                    "Character images were generated by AI at the request of project lead AndrewJey.",
                    "As imagens dos personagens foram geradas por IA a pedido do responsável pelo projeto, AndrewJey.",
                    "キャラクター画像は、プロジェクト担当AndrewJeyの依頼でAI生成されています。"));
            }
        }

        private static string TurnNumber(int number) => Say("Turno ", "Turn ", "Turno ", "ターン") + number;

        private static string MatchPlayer(MatchRecord match, int side) =>
            $"{Player(side)}: {match.Names[side]} - {RaceAndWeapon(match.Classes[side])} - {match.Health[side]} HP";

        private static string RaceAndWeapon(string savedClass) =>
            FighterClassExtensions.TryRead(savedClass, out var fighter) ? RaceAndWeapon(fighter) : Say("N/D", "N/A", "N/D", "不明");

        private static string Date(string stamp)
        {
            var moment = Records.When(stamp);
            return moment.HasValue
                ? moment.Value.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo(Say("es", "en", "pt", "ja")))
                : Say("N/D", "N/A", "N/D", "不明");
        }
    }
}
