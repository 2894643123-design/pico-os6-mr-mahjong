#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
// First line is a heading. The tablet scrolls subsequent lines verbatim.
// English uses at most 34 ASCII characters per line, Japanese at most 18.
public static class SoloGuideText {
    public static string[] Sections(int lang,int chapter){
        return lang==1?English[chapter]:lang==2?Japanese[chapter]:SoloGuide.Pages[chapter];
    }

    const string EnFour=
        "Four-player riichi\n"+
        "Start as East with 25,000 points.\n"+
        "136 tiles, 13 in hand, 14 in the\n"+
        "dead wall. Flip the top tile of\n"+
        "its third stack for the indicator.\n"+
        "Aim for four sets and a pair.\n"+
        "You need at least one yaku.\n"+
        "You can call chi, pon or kan.\n"+
        "No swap discards after chi or pon.\n"+
        "If the wall runs out, players not\n"+
        "in tenpai split a 3,000-point\n"+
        "payment among those in tenpai.\n"+
        "No payment if all or none qualify.";
    const string JaFour=
        "四人打ちの基本\n"+
        "東家から開始。持ち点は25000点。\n"+
        "全136枚、手牌13枚、王牌14枚。\n"+
        "王牌の3幢目の上段をめくると\n"+
        "ドラ表示牌になります。\n"+
        "基本形は4面子と1雀頭。\n"+
        "アガリには1つ以上の役が必要です。\n"+
        "チー・ポン・カンができます。\n"+
        "チー・ポン直後の喰い替えは禁止。\n"+
        "流局時はノーテンの人から\n"+
        "テンパイの人に合計3000点を精算。\n"+
        "全員テンパイか全員ノーテンなら\n"+
        "点の移動はありません。";

    const string EnThree=
        "Three-player riichi\n"+
        "Start as East with 35,000 points.\n"+
        "The standard 108-tile set leaves\n"+
        "out 2 through 8 of Characters.\n"+
        "The dead wall has 18 tiles. Set\n"+
        "North tiles aside on the left.\n"+
        "Start with 13 tiles. Aim for four\n"+
        "sets and a pair, with a yaku.\n"+
        "Pon and kan are allowed. No chi.\n"+
        "Only the two opponents at the\n"+
        "table pay for a self-drawn win.\n"+
        "At a draw, players not in tenpai\n"+
        "pay a total of 2,000 points to\n"+
        "those in tenpai. No payment if\n"+
        "all or none are in tenpai.";
    const string JaThree=
        "三人打ちの基本\n"+
        "東家から開始。持ち点は35000点。\n"+
        "標準は二萬から八萬を除く108枚。\n"+
        "王牌は18枚。抜いた北は左側へ。\n"+
        "手牌13枚。基本形は4面子と1雀頭。\n"+
        "アガリには1つ以上の役が必要です。\n"+
        "ポンとカンは可。チーはできません。\n"+
        "ツモアガリの支払いは他の2人のみ。\n"+
        "流局時はノーテンの人から\n"+
        "テンパイの人に合計2000点を精算。\n"+
        "全員テンパイか全員ノーテンなら\n"+
        "点の移動はありません。";

    const string EnFormat=
        "Match length and repeats\n"+
        "One hand ends after a single deal.\n"+
        "A draw refunds all riichi bets.\n"+
        "East-only lasts one round.\n"+
        "A hanchan covers East and South.\n"+
        "The dealer stays after winning or\n"+
        "ending a draw in tenpai.\n"+
        "Add one honba when the dealer\n"+
        "stays or the hand ends in a draw.\n"+
        "Each honba adds 100 points\n"+
        "per payer on tsumo, or 300 from\n"+
        "the discarder on ron.\n"+
        "In a match, riichi sticks carry\n"+
        "over at a draw to the next winner.\n"+
        "The match ends if the last dealer\n"+
        "can repeat and is in first place,\n"+
        "or if anyone falls below zero.\n"+
        "First place takes leftover sticks.";
    const string JaFormat=
        "対局の長さと連荘\n"+
        "一局戦は1局のみ。流局なら\n"+
        "リーチ棒を出した人に返します。\n"+
        "東風戦は東場、半荘戦は東場と南場。\n"+
        "親のアガリか流局時の親テンパイで\n"+
        "連荘になります。\n"+
        "連荘または流局の次は1本場増加。\n"+
        "1本場につき、ツモは各家が100点、\n"+
        "ロンは放銃者が300点を追加します。\n"+
        "東風戦と半荘戦では流局時の供託を\n"+
        "次にアガった人が受け取ります。\n"+
        "オーラスで連荘できる親がトップ、\n"+
        "または誰かがマイナスになると終局。\n"+
        "残った供託はトップの人が取ります。";

    const string EnTable=
        "Drawing and discarding\n"+
        "Pinch both ends of the row.\n"+
        "Roll it forward and up.\n"+
        "Draw at the gold marker and turn\n"+
        "your wrist to see the tile.\n"+
        "Lift a tile to preview your waits\n"+
        "after discarding it. Counts omit\n"+
        "your hand and all visible tiles.\n"+
        "To discard it straight away, drop\n"+
        "it into the river in front of you.\n"+
        "To keep it, set it on the rack\n"+
        "and slide the other tiles aside.\n"+
        "Release any discard in your river.\n"+
        "Declare a win and confirm to see\n"+
        "the score changes.";
    const string JaTable=
        "牌の引き方と切り方\n"+
        "手牌の両端をつまみ、前に押しながら\n"+
        "上に起こします。\n"+
        "金色の目印から牌を引き、手首を\n"+
        "返して牌の表を見ます。\n"+
        "牌を持ち上げると、切った後の\n"+
        "待ちと残り枚数が表示されます。\n"+
        "手牌と場に見える牌は除きます。\n"+
        "そのまま自分の河に放せばツモ切り。\n"+
        "手元に残すなら牌台に置き、\n"+
        "横にずらして間に差し込みます。\n"+
        "捨て牌は自分の正面の河で放します。\n"+
        "アガリを宣言し、確定すると\n"+
        "この局の点数の増減を確認できます。";

    const string EnCalls=
        "Placing a called set\n"+
        "Choose chi, pon or kan first.\n"+
        "For multiple possible runs, tap\n"+
        "the two tiles you want to use.\n"+
        "Set out your own tiles, then take\n"+
        "the discard from its river.\n"+
        "Lay the called tile sideways.\n"+
        "Put it on the left, middle or\n"+
        "right for a discard from the left,\n"+
        "opposite or right player.\n"+
        "For an added kan, stack the fourth\n"+
        "tile on the original pon.\n"+
        "For a closed kan, turn the two\n"+
        "outer tiles face down.";
    const string JaCalls=
        "鳴いた牌の並べ方\n"+
        "チー・ポン・カンを選びます。\n"+
        "チーが複数なら使う2枚をタップ。\n"+
        "先に自分の牌を並べてから、\n"+
        "他家の河の捨て牌を取ります。\n"+
        "取った牌は横向きにします。\n"+
        "上家からなら左、対面なら中央、\n"+
        "下家なら右に置きます。\n"+
        "加槓はポンの横向きの牌に重ねます。\n"+
        "暗槓は両端の牌を伏せます。";

    const string EnNorth=
        "North tiles and kans\n"+
        "On your discard turn you can set\n"+
        "a North aside and draw again.\n"+
        "After riichi you may extract only\n"+
        "a North you just drew.\n"+
        "Each North adds 1 han but gives\n"+
        "no yaku or new dora indicator.\n"+
        "North and kan draws share the\n"+
        "first four dead-wall stacks.\n"+
        "Stack five holds the indicator.\n"+
        "By default, 1 and 9 of Characters\n"+
        "indicate each other as dora.\n"+
        "For pon or kan, place your tiles\n"+
        "before taking the discard.";
    const string JaNorth=
        "抜き北とカン\n"+
        "打牌のときに北を抜くと、\n"+
        "代わりに1枚引けます。\n"+
        "リーチ後は引いたばかりの北だけ\n"+
        "抜くことができます。\n"+
        "抜き北は1枚1翻。役にはならず、\n"+
        "ドラ表示牌も増えません。\n"+
        "抜き北とカンの補充牌は共通で、\n"+
        "王牌の最初の4幢を使います。\n"+
        "ドラ表示牌は5幢目です。\n"+
        "標準では一萬と九萬が互いのドラ。\n"+
        "ポン・カンは手牌を並べてから\n"+
        "河の捨て牌を取ります。";

    const string EnRiichi=
        "Riichi and furiten\n"+
        "With a closed hand and at least\n"+
        "four live tiles left, declare\n"+
        "riichi, bet 1,000 and discard\n"+
        "a tile that leaves you in tenpai.\n"+
        "Then usually discard what you\n"+
        "draw. You can still win by tsumo.\n"+
        "No ron if any winning tile is in\n"+
        "your own river. Passing up ron\n"+
        "blocks it until your next draw.\n"+
        "If you pass after riichi, you can\n"+
        "only win by tsumo for this hand.";
    const string JaRiichi=
        "リーチとフリテン\n"+
        "門前で残りの山が4枚以上なら\n"+
        "リーチを宣言できます。\n"+
        "1000点を出し、テンパイになる牌を\n"+
        "切ります。以後は原則ツモ切りで、\n"+
        "ツモアガリはできます。\n"+
        "待ち牌が1枚でも自分の河にあれば\n"+
        "フリテンでロンできません。\n"+
        "見逃すと次のツモまでロンできず、\n"+
        "リーチ後に見逃した場合は\n"+
        "その局はツモアガリのみです。";

    const string EnDora=
        "Dora and the dead wall\n"+
        "The tile after the indicator is\n"+
        "dora. Each copy adds 1 han.\n"+
        "Each red five adds 1 han. You can\n"+
        "disable them in custom rules.\n"+
        "Numbers wrap from 9 to 1.\n"+
        "Winds cycle East, South, West,\n"+
        "North. Dragons cycle white,\n"+
        "green, red.\n"+
        "A closed kan flips a new indicator\n"+
        "at once. After an open or added\n"+
        "kan, flip it at the discard or\n"+
        "before the next kan.\n"+
        "Only riichi winners count ura-dora\n"+
        "from the indicators underneath.\n"+
        "Dora alone cannot supply a yaku.";
    const string JaDora=
        "ドラと王牌\n"+
        "表示牌の次の牌がドラで、1枚1翻。\n"+
        "赤五は1枚1翻。設定で変更可能。\n"+
        "数牌は九の次が一です。\n"+
        "風牌は東・南・西・北、\n"+
        "三元牌は白・發・中の順に循環。\n"+
        "暗槓はすぐに新しい表示牌をめくり、\n"+
        "大明槓と加槓では打牌時か、\n"+
        "次のカンの直前にめくります。\n"+
        "表示牌の下の裏ドラが有効なのは\n"+
        "リーチしてアガったときだけです。\n"+
        "ドラだけでは役になりません。";

    const string EnRiichiOne=
        "Common one-han yaku\n"+
        "Riichi, ippatsu and closed tsumo\n"+
        "are worth 1 han each.\n"+
        "Pinfu needs four closed sequences,\n"+
        "a two-sided wait and a pair that\n"+
        "is neither a dragon nor a seat\n"+
        "or round wind.\n"+
        "Tanyao uses only numbers 2 to 8.\n"+
        "Each dragon triplet or kan adds 1.\n"+
        "Seat and round wind triplets or\n"+
        "kans add 1 each. A matching wind\n"+
        "counts for both.";
    const string JaRiichiOne=
        "よく出る一翻役\n"+
        "リーチ・一発・門前ツモは各1翻。\n"+
        "平和は門前の4順子で両面待ち。\n"+
        "雀頭は三元牌・自風牌・場風牌\n"+
        "以外にします。\n"+
        "断么九は二から八の数牌だけ。\n"+
        "白・發・中の刻子や槓子は各1翻。\n"+
        "場風と自風の刻子や槓子も各1翻。\n"+
        "両方に当たる風牌は2翻です。";

    const string EnRiichiMore=
        "Timing and triplets\n"+
        "1 han each for robbing a kan,\n"+
        "winning on a replacement draw,\n"+
        "the last draw or last discard.\n"+
        "Riichi on your first discard with\n"+
        "no prior calls earns 2 han.\n"+
        "Seven distinct pairs earn 2 han.\n"+
        "Also worth 2 han each are all\n"+
        "triplets, three closed triplets,\n"+
        "three kans, terminals and honors,\n"+
        "little three dragons, and matching\n"+
        "triplets in all three suits.";
    const string JaRiichiMore=
        "タイミングと刻子の役\n"+
        "槍槓・嶺上開花は各1翻。\n"+
        "海底摸月・河底撈魚も各1翻。\n"+
        "鳴きが入る前の第1打のリーチは\n"+
        "ダブルリーチで2翻です。\n"+
        "七対子は異なる7組の対子で2翻。\n"+
        "対々和・三暗刻・三槓子は各2翻。\n"+
        "混老頭・小三元・三色同刻も各2翻。";

    const string EnRiichiSuits=
        "Sequences and suits\n"+
        "Closed only. One identical pair\n"+
        "of sequences earns 1 han, two\n"+
        "such pairs earn 3 han.\n"+
        "A straight is 123, 456 and 789\n"+
        "in one suit. Mixed triple chow\n"+
        "uses the same run in every suit.\n"+
        "Each earns 2 han closed or 1 open.\n"+
        "Mixed outside earns 2 han, pure\n"+
        "outside 3. Half flush earns 3,\n"+
        "full flush 6. Subtract 1 han from\n"+
        "outside and flush yaku if open.";
    const string JaRiichiSuits=
        "順子と染め手の役\n"+
        "門前のみ。一盃口1翻、二盃口3翻。\n"+
        "一気通貫は同じ色で一から九までを\n"+
        "3組の順子にします。\n"+
        "三色同順は3色で同じ順子を作ります。\n"+
        "どちらも門前2翻、鳴くと1翻。\n"+
        "混全帯么九は2翻、純全帯么九は3翻。\n"+
        "混一色は3翻、清一色は6翻。\n"+
        "全帯么九と染め手は鳴くと1翻減。";

    const string EnRiichiLimit=
        "Yakuman and limits\n"+
        "Thirteen orphans, nine gates,\n"+
        "big three dragons, big or little\n"+
        "four winds, four closed triplets,\n"+
        "four kans, all honors, all green\n"+
        "and all terminals are yakuman.\n"+
        "Each gives 8,000 base points.\n"+
        "A total of 13 han or more also\n"+
        "counts as yakuman. This table\n"+
        "does not stack multiple yakuman.";
    const string JaRiichiLimit=
        "役満と上限\n"+
        "国士無双・九蓮宝燈・大三元、\n"+
        "大四喜・小四喜・四暗刻・四槓子、\n"+
        "字一色・緑一色・清老頭は役満。\n"+
        "いずれも基本点は8000点です。\n"+
        "合計13翻以上も数え役満とします。\n"+
        "この卓では役満が複合しても\n"+
        "シングル役満として計算します。";

    const string EnFu=
        "Counting fu\n"+
        "Start at 20. Closed ron adds 10.\n"+
        "Tsumo adds 2, except pinfu tsumo\n"+
        "which stays at 20.\n"+
        "Pair, inside or edge wait adds 2.\n"+
        "A value pair adds 2 fu,\n"+
        "a double wind pair adds 4.\n"+
        "Value pairs are dragons and your\n"+
        "seat wind or the round wind.\n"+
        "Open triplet 2, closed triplet 4.\n"+
        "A kan is worth four times as much.\n"+
        "Double these set values for\n"+
        "terminals and honors.\n"+
        "Round up to the next 10.\n"+
        "Seven pairs stays at 25 fu.";
    const string JaFu=
        "符の数え方\n"+
        "副底20符。門前ロンは10符追加。\n"+
        "ツモは2符。平和ツモは20符固定。\n"+
        "単騎・嵌張・辺張待ちは2符追加。\n"+
        "役牌の雀頭は2符、連風牌なら4符。\n"+
        "明刻は2符、暗刻は4符。\n"+
        "槓子は対応する刻子の4倍。\n"+
        "一・九・字牌の刻子や槓子は\n"+
        "さらに2倍にします。\n"+
        "合計を10符単位に切り上げます。\n"+
        "七対子は25符固定です。";

    const string EnHan=
        "Base points by han\n"+
        "At 1 to 4 han, start with fu x 4.\n"+
        "Double for each han, up to 2,000.\n"+
        "5 han is mangan, worth 2,000.\n"+
        "6 or 7 is haneman, worth 3,000.\n"+
        "8 to 10 is baiman, worth 4,000.\n"+
        "11-12 is sanbaiman, worth 6,000.";
    const string JaHan=
        "翻数と基本点\n"+
        "1～4翻は符の4倍から始め、\n"+
        "1翻ごとに倍。上限2000点。\n"+
        "5翻は満貫、基本点2000点。\n"+
        "6～7翻は跳満、基本点3000点。\n"+
        "8～10翻は倍満、基本点4000点。\n"+
        "11～12翻は三倍満で6000点。";

    const string EnRiichiPay=
        "Who pays what\n"+
        "For ron, the discarder pays six\n"+
        "times the base to a dealer winner\n"+
        "or four times to a non-dealer.\n"+
        "On dealer tsumo, everyone pays\n"+
        "twice the base. On other tsumo,\n"+
        "the dealer pays twice the base\n"+
        "and everyone else pays the base.\n"+
        "Round each payment up to 100.\n"+
        "If several players call ron, the\n"+
        "first winner in turn order after\n"+
        "the discarder takes the sticks.";
    const string JaRiichiPay=
        "点数の支払い\n"+
        "ロンは放銃者が支払います。\n"+
        "親のロンは基本点の6倍、子は4倍。\n"+
        "親のツモは子が各2倍を支払います。\n"+
        "子のツモは親が2倍、他の子は1倍。\n"+
        "支払いごとに100点単位に切り上げ。\n"+
        "複数人がロンしたときは放銃者の\n"+
        "下家から順に見て、最初の和了者が\n"+
        "供託のリーチ棒を受け取ります。";

    const string EnRiichiPenalty=
        "Before confirming a win\n"+
        "The table warns about false wins,\n"+
        "including furiten and no yaku.\n"+
        "Cancel without penalty.\n"+
        "Confirming an invalid declaration\n"+
        "costs 4,000 points per opponent.\n"+
        "The hand ends and riichi bets\n"+
        "from this hand are returned.";
    const string JaRiichiPenalty=
        "アガリを確定する前に\n"+
        "フリテンや役なしでも\n"+
        "誤ったアガリの警告が出ます。\n"+
        "取り消せば罰点はありません。\n"+
        "誤ったアガリを確定すると、\n"+
        "他の全員に各4000点を支払い、\n"+
        "その局は終了します。\n"+
        "この局に出したリーチ棒は戻ります。";

    const string EnLocalPenalty=
        "False wins and penalties\n"+
        "A warning appears before you\n"+
        "confirm an invalid win.\n"+
        "Cancel without penalty.\n"+
        "If you confirm, pay each opponent\n"+
        "4 points. The hand ends at once.";
    const string JaLocalPenalty=
        "誤ったアガリと罰点\n"+
        "アガリの宣言に誤りがあると\n"+
        "確定する前に警告が出ます。\n"+
        "取り消せば罰点はありません。\n"+
        "確定すると他の全員に各4点を払い、\n"+
        "その局はすぐに終了します。";

    const string EnSichuan=
        "Play until three players win\n"+
        "108 tiles, 36 in each suit.\n"+
        "Start with 13. Aim for four sets\n"+
        "and a pair. The three-tile swap\n"+
        "is on by default. Place 3 of one\n"+
        "suit face down in the dashed slots.\n"+
        "Take them back or tap Reset to\n"+
        "change them before confirming.\n"+
        "The floating tiles show each\n"+
        "player's chosen suit.\n"+
        "Choose a suit to clear. Discard\n"+
        "it first. You cannot win while\n"+
        "holding any tile in that suit.\n"+
        "Pon and kan are allowed. No chi.\n"+
        "One discard can give several wins.\n"+
        "Play until three players win or\n"+
        "the wall runs out.";
    const string JaSichuan=
        "血戦到底\n"+
        "標準は萬子・筒子・索子各36枚。\n"+
        "計108枚、手牌13枚で始めます。\n"+
        "基本形は4面子と1雀頭。\n"+
        "標準では最初に3枚交換します。\n"+
        "同じ色の3枚を点線の枠に伏せ、\n"+
        "確定前なら手牌に戻せます。\n"+
        "次に捨てる色を1つ決めます。\n"+
        "卓上の浮いた牌が各家の指定色です。\n"+
        "その色を先に切り、手に残っている\n"+
        "うちはアガれません。\n"+
        "ポン・カンは可。チーは不可。\n"+
        "1枚の捨て牌に複数人がロンできます。\n"+
        "3人がアガるか山が尽きるまで続行。";

    const string EnSichuanScore=
        "Patterns and doubles\n"+
        "A basic win is 0 fan and 1 point.\n"+
        "Each fan doubles the payment.\n"+
        "Choose one base pattern only.\n"+
        "All triplets earn 1 fan.\n"+
        "Seven pairs or an outside hand\n"+
        "earns 2. All triplets using only\n"+
        "2s, 5s and 8s earn 3 fan.\n"+
        "Add 2 for a full flush and 1 per\n"+
        "root (four identical tiles).\n"+
        "The cap is 5 fan, or 32 points.";
    const string JaSichuanScore=
        "役と倍付け\n"+
        "基本のアガリは0番で1点。\n"+
        "1番ごとに点数が倍になります。\n"+
        "基本役は次のうち1つだけです。\n"+
        "対々和は1番、七対と帯么九は各2番。\n"+
        "二・五・八だけの対々和は3番。\n"+
        "清一色はさらに2番。\n"+
        "同じ牌4枚で根となり、1組につき\n"+
        "1番追加。上限は5番の32点です。";

    const string EnSichuanKan=
        "Kans and the single wait\n"+
        "A kan replacement win, robbing\n"+
        "a kan and a pair wait with four\n"+
        "exposed sets earn 1 fan each.\n"+
        "Open kan earns 2 from the supplier\n"+
        "and 1 from everyone else.\n"+
        "Closed kan earns 2 from each,\n"+
        "added kan earns 1 from each.\n"+
        "To extend a pon, you must have\n"+
        "just drawn its fourth tile.\n"+
        "Deal in right after a kan and\n"+
        "its points go to the winner.";
    const string JaSichuanKan=
        "カンと金鈎釣\n"+
        "嶺上開花・槍槓・金鈎釣は各1番。\n"+
        "金鈎釣は4組を鳴いた後の単騎待ち。\n"+
        "大明槓は牌を出した人から2点、\n"+
        "他の人から各1点を受け取ります。\n"+
        "暗槓は各2点、加槓は各1点。\n"+
        "加槓できるのはポンした牌の\n"+
        "4枚目を引いた直後だけです。\n"+
        "カン直後に放銃した場合は、\n"+
        "カンの収入を和了者に渡します。";

    const string EnSichuanEnd=
        "Scoring and a dead hand\n"+
        "On a self-draw, players who have\n"+
        "yet to win pay. For a discard win,\n"+
        "only the discarder pays.\n"+
        "At a draw, players not ready pay\n"+
        "each ready hand at its best value\n"+
        "and return any kan points earned.\n"+
        "A bad call while ready costs 2\n"+
        "per opponent, otherwise 4 each.\n"+
        "Once confirmed you cannot win,\n"+
        "but must still draw and discard.";
    const string JaSichuanEnd=
        "精算とアガリ放棄\n"+
        "ツモは未和了の人全員が支払い、\n"+
        "ロンは放銃者だけが支払います。\n"+
        "流局時はノーテンの人が各聴牌者に\n"+
        "その手の最高打点を支払い、\n"+
        "受け取ったカンの点も返します。\n"+
        "誤ったアガリは聴牌なら各家に2点、\n"+
        "ノーテンなら各家に4点支払います。\n"+
        "確定後はアガリ放棄となり、\n"+
        "牌を引いて切ることだけ続けます。";

    const string EnMcr=
        "The eight-point minimum\n"+
        "136 tiles without flowers by\n"+
        "default. Start with 13 tiles.\n"+
        "Make four sets and a pair or\n"+
        "a special winning hand.\n"+
        "Patterns must total at least 8.\n"+
        "On a self-draw each opponent pays\n"+
        "8 plus the value of the hand.\n"+
        "On a discard win all pay 8 and\n"+
        "the discarder adds the hand value.\n"+
        "This table simplifies exclusions\n"+
        "and overlapping patterns.";
    const string JaMcr=
        "国際公式ルールの8点縛り\n"+
        "標準は花牌なし136枚、手牌13枚。\n"+
        "4面子と1雀頭か、特殊な和了形を\n"+
        "作ります。役の合計が8点以上で\n"+
        "アガることができます。\n"+
        "ツモは各家が8点と役の点数を払い、\n"+
        "ロンは各家が8点、放銃者はさらに\n"+
        "役の点数を支払います。\n"+
        "この卓では役の複合と重複計算の\n"+
        "制限を簡略化しています。";

    const string EnDeal=
        "Automatic and manual deals\n"+
        "With eight slots your hand rises\n"+
        "onto the rack automatically.\n"+
        "With four slots, the first roll\n"+
        "picks the wall and the sum of both\n"+
        "rolls determines the break.\n"+
        "Take two stacks (four tiles) at\n"+
        "the gold marker and place them\n"+
        "on your rack. After three\n"+
        "rounds, East takes two top tiles,\n"+
        "skipping one stack between them.\n"+
        "The others take one tile each\n"+
        "in turn.";
    const string JaDeal=
        "8口卓と4口卓の配牌\n"+
        "8口卓は手牌が自動でせり上がります。\n"+
        "4口卓は最初の出目で山を決め、\n"+
        "2回の出目の合計で取り始める\n"+
        "位置を決めます。\n"+
        "金色の目印から2幢、合計4枚を\n"+
        "取って牌台に置きます。\n"+
        "3周したら東家が1幢おきに\n"+
        "上段の2枚を取ります。\n"+
        "残りの3人は順に1枚ずつ取ります。";

    const string EnMcrLow=
        "One and two points\n"+
        "1 each for pure or mixed double\n"+
        "chow, short straight, two terminal\n"+
        "chows, terminal or honor pung,\n"+
        "melded kong, one voided suit,\n"+
        "no honors, self-draw, edge wait,\n"+
        "closed wait or single pair wait.\n"+
        "Wait points require a unique wait.\n"+
        "2 each for dragon, round or seat\n"+
        "wind pung, concealed hand, all\n"+
        "chows, tile hog, double pung,\n"+
        "two concealed pungs, concealed\n"+
        "kong and all simples.";
    const string JaMcrLow=
        "1点役と2点役\n"+
        "1点は一般高・喜相逢・連六・\n"+
        "老少副・么九刻・明槓・缺一門・\n"+
        "無字・辺張・嵌張・単調将・自摸。\n"+
        "待ちの役は待ち牌が1種類だけの\n"+
        "場合に限り成立します。\n"+
        "2点は箭刻・圏風刻・門風刻・\n"+
        "門前清・平和・四帰一・双同刻・\n"+
        "双暗刻・暗槓・断么です。";

    const string EnMcrMid=
        "Four and six points\n"+
        "4 each for outside hand, fully\n"+
        "concealed hand (closed self-draw),\n"+
        "two melded kongs or last tile.\n"+
        "Last tile requires the other\n"+
        "three copies to be visible.\n"+
        "6 each for all pungs, half flush,\n"+
        "all types, mixed shifted chows,\n"+
        "melded hand, two dragon pungs\n"+
        "or one melded and one concealed\n"+
        "kong together.";
    const string JaMcrMid=
        "4点役と6点役\n"+
        "4点は全帯么・不求人・双明槓・\n"+
        "和絶張です。不求人は門前ツモ。\n"+
        "和絶張は同じ牌がすでに3枚\n"+
        "見えているときに成立します。\n"+
        "6点は碰碰和・混一色・五門斉・\n"+
        "三色三歩高・全求人・双箭刻。\n"+
        "明槓と暗槓が1組ずつでも6点です。";

    const string EnMcrEight=
        "Eight and twelve points\n"+
        "8 each for mixed straight,\n"+
        "reversible tiles, mixed triple\n"+
        "chow, mixed shifted pungs, two\n"+
        "concealed kongs, chicken hand,\n"+
        "last tile draw, last tile claim,\n"+
        "replacement win or robbing a kong.\n"+
        "12 each for lesser honors and\n"+
        "knitted tiles, knitted straight,\n"+
        "big three winds, upper four or\n"+
        "lower four. A knitted straight\n"+
        "uses 147, 258 and 369 in three\n"+
        "different suits.";
    const string JaMcrEight=
        "8点役と12点役\n"+
        "8点は花龍・推不倒・三色三同順・\n"+
        "三色三節高・双暗槓・無番和・\n"+
        "妙手回春・海底撈月・槓上開花・\n"+
        "搶槓和です。\n"+
        "12点は全不靠・組合龍・三風刻・\n"+
        "大于五・小于五です。\n"+
        "組合龍は147・258・369を\n"+
        "別の色に割り当てて作ります。";

    const string EnMcrHigh=
        "Sixteen and twenty-four points\n"+
        "16 each for pure straight, three\n"+
        "suited terminal chows, pure\n"+
        "shifted chows, all fives, triple\n"+
        "pung or three concealed pungs.\n"+
        "24 each for seven pairs, greater\n"+
        "honors and knitted tiles, all even\n"+
        "pungs, full flush, pure triple\n"+
        "chow, pure shifted pungs, upper\n"+
        "tiles, middle or lower tiles.";
    const string JaMcrHigh=
        "16点役と24点役\n"+
        "16点は清龍・三色双龍会・\n"+
        "一色三歩高・全帯五・三同刻・\n"+
        "三暗刻です。\n"+
        "24点は七対・七星不靠・全双刻・\n"+
        "清一色・一色三同順・一色三節高・\n"+
        "全大・全中・全小です。";

    const string EnMcrTop=
        "Thirty-two to eighty-eight points\n"+
        "32 each for four pure shifted\n"+
        "chows, three kongs or all\n"+
        "terminals and honors.\n"+
        "48 for quadruple chow or four\n"+
        "pure shifted pungs.\n"+
        "64 for all terminals, little four\n"+
        "winds, little three dragons, all\n"+
        "honors, four concealed pungs or\n"+
        "pure terminal chows.\n"+
        "88 for big four winds, big three\n"+
        "dragons, all green, nine gates,\n"+
        "four kongs, seven shifted pairs\n"+
        "or thirteen orphans.";
    const string JaMcrTop=
        "32点から88点の役\n"+
        "32点は一色四歩高・三槓・混么九。\n"+
        "48点は一色四同順・一色四節高。\n"+
        "64点は清么九・小四喜・小三元・\n"+
        "字一色・四暗刻・一色双龍会。\n"+
        "88点は大四喜・大三元・緑一色・\n"+
        "九蓮宝燈・四槓・連七対・十三么。";

    const string EnMcrPenalty=
        "Invalid wins\n"+
        "If you declare an invalid win\n"+
        "while ready, pay each opponent 10.\n"+
        "If not ready, pay each 20.\n"+
        "Cancel on the panel at no cost.\n"+
        "Once confirmed you can no longer\n"+
        "win this hand. Keep drawing and\n"+
        "discarding on your turns.";
    const string JaMcrPenalty=
        "誤ったアガリの扱い\n"+
        "テンパイで誤ってアガリを宣言した\n"+
        "場合は各家に10点を支払います。\n"+
        "ノーテンでの宣言は各家に20点。\n"+
        "パネルで取り消せば罰点はありません。\n"+
        "確定後はその局でアガれませんが、\n"+
        "引いて切る動作は続けてください。";

    const string EnTaiwan=
        "Sixteen-tile mahjong\n"+
        "Standard set of 136 tiles.\n"+
        "Start with 16. Make five sets and\n"+
        "a pair. Chi, pon and kan allowed.\n"+
        "Each payment starts at 1 point.\n"+
        "Add 1 point per tai.\n"+
        "All three opponents pay for a\n"+
        "self-draw. On a discard win,\n"+
        "the discarder alone pays.\n"+
        "Add 1 point to any payment to\n"+
        "or from the dealer.";
    const string JaTaiwan=
        "台湾の十六張麻雀\n"+
        "標準は136枚、手牌16枚で開始。\n"+
        "5面子と1雀頭でアガります。\n"+
        "チー・ポン・カンができます。\n"+
        "基本点は1点、1台ごとに1点追加。\n"+
        "ツモなら他の3人が支払い、\n"+
        "ロンなら放銃者だけが支払います。\n"+
        "親が支払う場合も受け取る場合も\n"+
        "その支払いに1点を加えます。";

    const string EnTaiwanSets=
        "Closed hands and triplets\n"+
        "Closed or self-drawn earns 1 tai.\n"+
        "A closed self-draw earns 3 total.\n"+
        "Three concealed triplets earn 2,\n"+
        "four earn 5 and five earn 8 tai.\n"+
        "All triplets earn 4 tai.\n"+
        "Add 1 each for a replacement win,\n"+
        "last tile win or robbing a kan.";
    const string JaTaiwanSets=
        "門前と暗刻\n"+
        "門前またはツモは各1台。\n"+
        "門前ツモなら合計3台です。\n"+
        "三暗刻は2台、四暗刻は5台、\n"+
        "五暗刻は8台、対々和は4台。\n"+
        "嶺上開花・海底撈月・槍槓は各1台。";

    const string EnTaiwanSuits=
        "Suits and honors\n"+
        "A half flush earns 4 tai.\n"+
        "Full flush and all honors earn 8.\n"+
        "Each dragon triplet earns 1 tai.\n"+
        "Little three dragons earn 4,\n"+
        "big three dragons earn 8.\n"+
        "Seat and round wind triplets\n"+
        "earn 1 each. Little four winds\n"+
        "earn 8 and big four winds earn 16.";
    const string JaTaiwanSuits=
        "染め手と字牌\n"+
        "混一色は4台、清一色と字一色は8台。\n"+
        "三元牌の刻子は1組につき1台。\n"+
        "小三元は4台、大三元は8台。\n"+
        "場風と自風の刻子は各1台。\n"+
        "小四喜は8台、大四喜は16台。";

    const string EnCanton=
        "Cantonese mahjong\n"+
        "Standard set of 136 tiles.\n"+
        "Start with 13. Make four sets and\n"+
        "a pair. Chi, pon and kan allowed.\n"+
        "A plain hand is 0 fan, or 1 point.\n"+
        "Each fan doubles the payment.\n"+
        "All three opponents pay on a\n"+
        "self-draw. Only the discarder\n"+
        "pays on a discard win.\n"+
        "The cap is 10 fan, or 1,024\n"+
        "points per payment.";
    const string JaCanton=
        "広東の鶏平胡\n"+
        "標準は136枚、手牌13枚で開始。\n"+
        "4面子と1雀頭でアガります。\n"+
        "チー・ポン・カンができます。\n"+
        "鶏胡は0番で1点。1番ごとに倍。\n"+
        "ツモは他の3人が支払い、\n"+
        "ロンは放銃者だけが支払います。\n"+
        "上限10番、1人あたり1024点。";

    const string EnCantonFan=
        "Common patterns\n"+
        "1 fan each for all chows (four\n"+
        "runs and a pair), a closed hand,\n"+
        "self-draw or robbing a kan.\n"+
        "Each dragon, round wind or seat\n"+
        "wind triplet earns 1 fan.\n"+
        "3 each for all triplets, half\n"+
        "flush or little three dragons.\n"+
        "Seven pairs earn 4, full flush 7.\n"+
        "10 each for big four winds,\n"+
        "big three dragons, all honors\n"+
        "or thirteen orphans.";
    const string JaCantonFan=
        "主な役\n"+
        "平胡・門前・ツモ・槍槓は各1番。\n"+
        "平胡は4順子と1雀頭で作ります。\n"+
        "三元牌・場風・自風の刻子は各1番。\n"+
        "対々和・混一色・小三元は各3番。\n"+
        "七対は4番、清一色は7番。\n"+
        "大四喜・大三元・字一色・\n"+
        "国士無双は各10番です。";

    const string EnRed=
        "Red dragons as wild tiles\n"+
        "112 tiles by default. All three\n"+
        "suits and four red dragons.\n"+
        "Start with 13. Make four sets\n"+
        "and a pair. Red dragons can fill\n"+
        "gaps in runs, triplets or a pair.\n"+
        "No chi. Pon and kan are allowed\n"+
        "except on red dragons.\n"+
        "Win only by drawing your tile\n"+
        "or robbing an added kan.";
    const string JaRed=
        "中が万能牌の麻雀\n"+
        "標準は数牌3色と中4枚の計112枚。\n"+
        "手牌13枚。4面子と1雀頭でアガリ。\n"+
        "手牌の「中」は順子・刻子・雀頭の\n"+
        "足りない牌の代わりになります。\n"+
        "チーは不可。ポンとカンはできますが、\n"+
        "中をポン・カンすることはできません。\n"+
        "ツモか加槓に対する槍槓のみ有効。";

    const string EnRedPay=
        "Doubles and payments\n"+
        "A normal win is 2 points each.\n"+
        "Double with no red dragons.\n"+
        "Double again for seven pairs.\n"+
        "Seven pairs with no red dragons\n"+
        "earns 8 points per payment.\n"+
        "On a self-draw all opponents pay.\n"+
        "On a robbed kan, the player who\n"+
        "added the fourth tile pays.";
    const string JaRedPay=
        "倍付けと精算\n"+
        "通常のアガリは1人あたり2点。\n"+
        "中がなければ2倍。七対も2倍。\n"+
        "中なしの七対なら1人あたり8点です。\n"+
        "ツモは他の3人が支払い、\n"+
        "槍槓は加槓した人が支払います。";

    const string EnDraft=
        "Choose 13 of 34 tiles\n"+
        "Move tiles from the front row to\n"+
        "your rack one by one. Build a\n"+
        "hand one tile away from winning.\n"+
        "Tap Hints for a suggested set\n"+
        "of 13 tiles. Tap Ready to lock in\n"+
        "your hand. If you lock it before\n"+
        "it is ready you cannot win by ron\n"+
        "for the rest of this hand.";
    const string JaDraft=
        "34枚から13枚選ぶ\n"+
        "手前の候補牌から1枚ずつ牌台に移し、\n"+
        "あと1枚でアガれる手を作ります。\n"+
        "「ヒント」でおすすめの13枚を表示。\n"+
        "「聴牌確定」で手牌を固定します。\n"+
        "ノーテンのまま確定すると、\n"+
        "その局はロンできません。";

    const string EnSeventeen=
        "Play your remaining tiles\n"+
        "Move tiles to your river and tap\n"+
        "Discard. Play up to eight per turn\n"+
        "and 17 per player in total.\n"+
        "After at least one discard you\n"+
        "can end your turn.\n"+
        "Tap Ron on an opponent's discard\n"+
        "that completes your hand.\n"+
        "Passing up a win or discarding a\n"+
        "winning tile puts you in furiten.\n"+
        "You cannot ron again this hand.";
    const string JaSeventeen=
        "残りの牌で対戦\n"+
        "残りの牌を河に移し「打牌」を押すと\n"+
        "牌を切れます。1回の手番で最大8枚、\n"+
        "1人合計17枚までです。\n"+
        "1枚以上切れば手番を終えられます。\n"+
        "相手が待ち牌を切ったら「ロン」。\n"+
        "見逃すか、自分で待ち牌を切ると\n"+
        "フリテンになり、その局では\n"+
        "ロンできなくなります。";

    const string EnDraftFans=
        "Simplified scoring\n"+
        "A normal win starts at 1 fan.\n"+
        "Add 1 for all simples, pinfu or\n"+
        "each dragon triplet.\n"+
        "Identical sequences earn 1 fan\n"+
        "for one pair or 3 for two pairs.\n"+
        "2 each for seven pairs, all\n"+
        "triplets, three closed triplets,\n"+
        "little three dragons, terminals\n"+
        "and honors or a pure straight.\n"+
        "Add 2 for matching sequences or\n"+
        "matching triplets in three suits.";
    const string JaDraftFans=
        "簡易ルールの翻数\n"+
        "通常のアガリは1翻から計算。\n"+
        "断么九・平和・三元牌の刻子は各1翻。\n"+
        "一盃口は1翻、二盃口は3翻。\n"+
        "七対子・対々和・三暗刻は各2翻。\n"+
        "小三元・混老頭・一気通貫は各2翻。\n"+
        "三色同順・三色同刻も各2翻です。";

    const string EnDraftHigh=
        "Suits and special hands\n"+
        "Mixed outside earns 2 fan and\n"+
        "pure outside earns 3. Half flush\n"+
        "earns 3, full flush 6.\n"+
        "These hands count as 13 fan each.\n"+
        "Thirteen orphans, big three\n"+
        "dragons, big or little four winds,\n"+
        "four concealed triplets on a pair\n"+
        "wait, all honors, all green and\n"+
        "all terminals.";
    const string JaDraftHigh=
        "染め手と特殊なアガリ\n"+
        "混全帯么九は2翻、純全帯么九は3翻。\n"+
        "混一色は3翻、清一色は6翻です。\n"+
        "次の役はそれぞれ13翻とします。\n"+
        "国士無双・大三元・大四喜・小四喜・\n"+
        "四暗刻単騎・字一色・緑一色・清老頭。";

    const string EnDraftTiming=
        "Timing bonuses\n"+
        "These apply below 13 fan only.\n"+
        "Ron during your opponent's first\n"+
        "turn adds 1 fan. Using a Swap\n"+
        "charm or Spyglass cancels it.\n"+
        "Ron on the 34th discard between\n"+
        "both players adds 1 fan.";
    const string JaDraftTiming=
        "タイミングによる加点\n"+
        "役の合計が13翻未満のときに加点。\n"+
        "相手の初回手番でロンなら1翻追加。\n"+
        "交換札か透視鏡を使うと無効です。\n"+
        "2人合わせて34枚目の捨て牌で\n"+
        "ロンしても1翻加わります。";

    const string EnDraftWin=
        "Winning a hand\n"+
        "Add 1 fan for ron on the other\n"+
        "player's first turn or 1 for ron\n"+
        "on the 34th discard. These bonuses\n"+
        "apply only to hands under 13 fan.\n"+
        "Win by ron. If both players make\n"+
        "17 discards without a win, the\n"+
        "hand ends in a draw.\n"+
        "Tap Rematch to play again.";
    const string JaDraftWin=
        "一局の勝敗\n"+
        "相手の初回手番でロンなら1翻追加。\n"+
        "34枚目の捨て牌でのロンも1翻追加。\n"+
        "これらは13翻未満の手だけに適用。\n"+
        "ロンした人が勝ちです。\n"+
        "双方が17枚ずつ切っても\n"+
        "アガリがなければ流局となります。\n"+
        "「再戦」でやり直せます。";

    const string EnNight=
        "From ron to the water wheel\n"+
        "Both players have 6 HP.\n"+
        "The ron winner goes first.\n"+
        "Red bubbles cost HP. Blue bubbles\n"+
        "do no damage. Red costs 1 HP for\n"+
        "1-2 fan, 2 HP for 3-5 fan, 3 HP\n"+
        "for 6-12 fan and 4 HP for 13+.\n"+
        "On a draw, whoever discarded 17\n"+
        "tiles first starts. Each red\n"+
        "bubble then costs 1 HP.\n"+
        "At zero HP you lose.";
    const string JaNight=
        "ロンから水輪対決へ\n"+
        "お互いの体力は6。ロンした人が先攻。\n"+
        "赤玉で体力が減り、青玉は無傷です。\n"+
        "赤玉で減る体力は1～2翻なら1、\n"+
        "3～5翻なら2、6～12翻なら3、\n"+
        "13翻以上なら4です。\n"+
        "流局なら先に17枚切った人が先攻。\n"+
        "このとき赤玉で減る体力は1です。\n"+
        "体力が0になった人が負けます。";

    const string EnNightItems=
        "Items for your starting hand\n"+
        "Lock in your hand to earn items.\n"+
        "A triplet gives a Lens. Three\n"+
        "distinct pairs give a Cigarette.\n"+
        "A 123 or 789 run gives a Beer.\n"+
        "Two different winds give a Swap\n"+
        "charm. Collect all three dragons\n"+
        "for a Spyglass.\n"+
        "You can carry eight items. If\n"+
        "full, replace one or pass.";
    const string JaNightItems=
        "配牌でもらえる道具\n"+
        "聴牌確定時に手牌に応じて入手。\n"+
        "刻子があるとルーペ、\n"+
        "対子が3種類あるとタバコ、\n"+
        "123か789の順子があるとビール。\n"+
        "風牌が2種類あれば交換札、\n"+
        "白・發・中が揃うと透視鏡です。\n"+
        "所持上限は8個。満杯のときは\n"+
        "入れ替えるか受け取りを辞退できます。";

    const string EnNightChange=
        "Changing the hand\n"+
        "During setup, use a Wild tile\n"+
        "once per hand to replace a tile\n"+
        "with a joker.\n"+
        "On your discard turn use a Swap\n"+
        "charm to exchange 1 to 3 unused\n"+
        "tiles or a Spyglass to see three\n"+
        "tiles in your opponent's hand.\n"+
        "You can use just one of those\n"+
        "two items once per turn.";
    const string JaNightChange=
        "手牌と残り牌を変える\n"+
        "配牌時に万能牌を使うと1枚を\n"+
        "どの牌にもなる牌に変えられます。\n"+
        "1局につき1回だけです。\n"+
        "打牌時に交換札を使うと残り牌を\n"+
        "1～3枚交換できます。\n"+
        "透視鏡で相手の手牌を3枚見られます。\n"+
        "交換札と透視鏡は1回の手番で\n"+
        "どちらか一方を1回だけ使えます。";

    const string EnNightWheel=
        "Water wheel items\n"+
        "Use up to two items per action.\n"+
        "Lens shows the next bubble.\n"+
        "Beer skips one bubble.\n"+
        "Inverter changes the next color.\n"+
        "Saw adds 1 damage.\n"+
        "Shield blocks 1 damage.\n"+
        "Cigarette restores 1 HP, up to 6.\n"+
        "After a draw, Cuffs make your\n"+
        "opponent miss one turn.";
    const string JaNightWheel=
        "水輪対決の道具\n"+
        "1回の行動で道具は2個まで。\n"+
        "ルーペで次の玉の色を確認できます。\n"+
        "ビールは玉を1個飛ばします。\n"+
        "反転器は次の玉の色を変えます。\n"+
        "ノコギリでダメージが1増え、\n"+
        "お守りで1軽減できます。\n"+
        "タバコは体力を1回復。上限は6です。\n"+
        "流局後は手錠で相手を1回休ませます。";

    const string EnSplash=
        "Splash Duel\n"+
        "Remember the number of red and\n"+
        "blue bubbles at the start.\n"+
        "Pick up the whale and point it\n"+
        "at yourself or your opponent.\n"+
        "Press the controller trigger or\n"+
        "pinch with your free hand.\n"+
        "Red bubbles cost HP. Blue bubbles\n"+
        "do no damage. A blue bubble on\n"+
        "yourself lets you go again.\n"+
        "Use up to two items per turn.";
    const string JaSplash=
        "水輪対決\n"+
        "最初に赤玉と青玉の数を覚えます。\n"+
        "クジラを持ち、自分か相手に向けます。\n"+
        "コントローラーはトリガーを押し、\n"+
        "素手なら空いた手でつまみます。\n"+
        "赤玉は体力が減り、青玉は無傷です。\n"+
        "自分に青玉が出たら続けて遊べます。\n"+
        "道具は1回の手番で2個までです。";

    static readonly string[][] English={
        new[]{EnFour,EnFormat,EnTable,EnCalls,EnRiichi,EnDora,
              EnRiichiOne,EnRiichiMore,EnRiichiSuits,EnRiichiLimit,EnFu,EnHan,
              EnRiichiPay,EnRiichiPenalty},
        new[]{EnThree,EnFormat,EnTable,EnNorth,EnRiichi,EnDora,
              EnRiichiOne,EnRiichiMore,EnRiichiSuits,EnRiichiLimit,EnFu,EnHan,
              EnRiichiPay,EnRiichiPenalty},
        new[]{EnSichuan,EnTable,EnSichuanScore,EnSichuanKan,EnSichuanEnd},
        new[]{EnMcr,EnDeal,EnTable,EnCalls,EnMcrLow,EnMcrMid,
              EnMcrEight,EnMcrHigh,EnMcrTop,EnMcrPenalty},
        new[]{EnTaiwan,EnTable,EnCalls,EnTaiwanSets,EnTaiwanSuits,EnLocalPenalty},
        new[]{EnCanton,EnTable,EnCalls,EnCantonFan,EnLocalPenalty},
        new[]{EnRed,EnTable,EnRedPay,EnLocalPenalty},
        new[]{EnDraft,EnSeventeen,EnDraftFans,EnDraftHigh,EnDraftWin},
        new[]{EnDraft,EnSeventeen,EnDraftFans,EnDraftHigh,EnDraftTiming,EnNight,
              EnNightItems,EnNightChange,EnNightWheel},
        new[]{EnSplash},
    };
    static readonly string[][] Japanese={
        new[]{JaFour,JaFormat,JaTable,JaCalls,JaRiichi,JaDora,
              JaRiichiOne,JaRiichiMore,JaRiichiSuits,JaRiichiLimit,JaFu,JaHan,
              JaRiichiPay,JaRiichiPenalty},
        new[]{JaThree,JaFormat,JaTable,JaNorth,JaRiichi,JaDora,
              JaRiichiOne,JaRiichiMore,JaRiichiSuits,JaRiichiLimit,JaFu,JaHan,
              JaRiichiPay,JaRiichiPenalty},
        new[]{JaSichuan,JaTable,JaSichuanScore,JaSichuanKan,JaSichuanEnd},
        new[]{JaMcr,JaDeal,JaTable,JaCalls,JaMcrLow,JaMcrMid,
              JaMcrEight,JaMcrHigh,JaMcrTop,JaMcrPenalty},
        new[]{JaTaiwan,JaTable,JaCalls,JaTaiwanSets,JaTaiwanSuits,JaLocalPenalty},
        new[]{JaCanton,JaTable,JaCalls,JaCantonFan,JaLocalPenalty},
        new[]{JaRed,JaTable,JaRedPay,JaLocalPenalty},
        new[]{JaDraft,JaSeventeen,JaDraftFans,JaDraftHigh,JaDraftWin},
        new[]{JaDraft,JaSeventeen,JaDraftFans,JaDraftHigh,JaDraftTiming,JaNight,
              JaNightItems,JaNightChange,JaNightWheel},
        new[]{JaSplash},
    };
}
#endif
