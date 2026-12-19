#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;

public partial class NightTable {
    TextMesh lessonAlign;
    static readonly int[] secondHand={15,16,17, 1,2,3, 7,7,7, 27,27,27, 20,20};

    // Translate the complete cue once. Names in a sentence may differ from
    // the short forms on the game controls. Unknown strings pass through.
    string CueText(string chinese){
        if(language!=1&&language!=2)return chinese;
        bool en=language==1;
        switch(chinese){
            case "点一下「定位」":return en?"Tap Align":"「位置調整」をタップ";
            case "双手沿桌边分开超过 32 厘米":return en?"Hands over 32 cm apart at the edge":"卓の縁で両手を32cmより広く離す";
            case "同时捏住，保持 2 秒":return en?"Pinch with both hands for 2 seconds":"両手で同時につまんで2秒キープ";
            case "松开双手，定位完成":return en?"Release both hands to finish":"両手を離せば位置調整完了";

            case "同时捏住手牌两端":return en?"Pinch both ends of the row":"手牌の両端を同時につまむ";
            case "向前、向上翻起整排":return en?"Roll the row forward and up":"前に押しながら一列ごと起こす";
            case "立稳后松手":return en?"Let go once the tiles stand up":"牌が立ったら手を離す";
            case "捏住金标下的牌":return en?"Pinch the tile under the gold mark":"金色の目印の下の牌をつまむ";
            case "抬手转腕，看清牌面":return en?"Lift and turn your wrist to peek":"持ち上げて手首を返し、牌を見る";
            case "移到牌河上方，松手":return en?"Let go above your discard area":"自分の河の上で手を離す";
            case "直接打出，无需上架":return en?"Discard straight from the draw":"牌台に置かずにそのままツモ切り";

            case "同花色连三张，组成顺子":return en?"A run is 3 in a row in one suit":"同じ色の連続した3枚が順子";
            case "三张相同，组成刻子":return en?"Three identical tiles form a triplet":"同じ牌を3枚集めると刻子";
            case "相同的两张做雀头":return en?"Two matching tiles make the pair":"同じ牌2枚を雀頭にする";
            case "四组面子，加一对雀头":return en?"Four sets and a pair":"4面子と1雀頭で完成";
            case "七八九筒，连成一个顺子":return en?"7, 8 and 9 of Dots form a run":"七筒・八筒・九筒で順子";
            case "三张东风也是刻子":return en?"Three East tiles form a triplet":"東も3枚揃えば刻子";
            case "一对三条，留作雀头":return en?"Keep two 3s of Bamboo as the pair":"三索2枚を雀頭にする";
            case "两顺两刻，再加一对雀头":return en?"Two runs, two triplets and a pair":"順子が2組、刻子が2組、雀頭が1組";

            case "还缺一张五筒做雀头":return en?"One more 5 of Dots makes a pair":"雀頭にあと五筒が1枚";
            case "单钓五筒，已经听牌":return en?"Ready, waiting only on 5 of Dots":"五筒の単騎待ちでテンパイ";
            case "摸到五筒，组成一对":return en?"Draw 5 of Dots to complete the pair":"五筒を引いて雀頭が完成";
            case "三色三同顺，单项 8 分":return en?"Mixed Triple Chow alone is 8 points":"三色三同順だけで8点";
            case "国标至少 8 分，可以和牌":return en?"You meet the MCR minimum of 8":"国標の8点縛りを満たしてアガリ";

            case "没吃、碰、明杠，保持门清":return en?"Stay closed. No chi, pon or open kan":"チー・ポン・明槓をせず門前を保つ";
            case "碰红中，先摆自己的两张":return en?"Pon Red. Lay out your two first":"中をポン。自分の2枚を先に並べる";
            case "拿对家的红中，横放中间":return en?"Lay their Red sideways in the middle":"対面の中を中央に横向きに置く";
            case "副露后不能立直":return en?"Open hands cannot declare riichi":"鳴くとリーチはできない";
            case "红中刻是役牌，仍有 1 翻":return en?"Red dragon triplet still earns 1 han":"中の刻子は鳴いても役牌で1翻";

            case "门清，余牌至少 4 张":return en?"Closed hand, 4 or more draws left":"門前で山に残り4枚以上";
            case "点立直，打出东风听牌":return en?"Tap Riichi, then discard East":"リーチを押し、東を切ってテンパイ";
            case "押 1000 点，单钓五筒":return en?"Bet 1,000 and wait on 5 of Dots":"1000点を出し、五筒の単騎待ち";
            case "指示牌是二条":return en?"The indicator is 2 of Bamboo":"ドラ表示牌は二索";
            case "三条是宝牌，每张加 1 翻":return en?"3 of Bamboo is dora, 1 han each":"三索がドラ。1枚につき1翻追加";
            case "宝牌不算役，立直本身是役":return en?"Riichi is a yaku. Dora adds han":"リーチは役。ドラだけでは役なし";

            case "六对加一张红中":return en?"Six pairs and a lone red dragon":"6組の対子と中が1枚";
            case "再等一张红中":return en?"Wait for one more red dragon":"あと1枚の中を待つ";
            case "七种对子，日麻 2 翻 25 符":return en?"Riichi Seven Pairs earns 2 han, 25 fu":"日本麻雀の七対子は2翻25符";
            case "国标七对，单项 24 分":return en?"MCR Seven Pairs alone is 24 points":"国標の七対は単独で24点";
            case "国标四张相同可作两对":return en?"MCR counts four alike as two pairs":"国標では同じ牌4枚を2対子にできる";
            case "日麻必须有七种不同的对子":return en?"Riichi requires 7 distinct pairs":"日本麻雀の七対子は7種類が必要";

            case "万子用一、四、七":return en?"Use 1, 4 and 7 of Characters":"萬子は一・四・七";
            case "筒子用二、五、八":return en?"Use 2, 5 and 8 of Dots":"筒子は二・五・八";
            case "条子从三、六、九中选":return en?"Pick from 3, 6 and 9 of Bamboo":"索子は三・六・九から選ぶ";
            case "八数牌、六字牌，全不靠 12 分":return en?"6 honors, 8 knitted tiles. 12 pts":"数牌8枚と字牌6枚。全不靠で12点";
            case "换个例子，六条换红中":return en?"Now replace 6 of Bamboo with Red":"別の例で六索を中に入れ替える";
            case "七张数牌加七种字牌":return en?"Seven suited tiles and all 7 honors":"数牌7枚と字牌全7種";
            case "七星不靠 24 分，十四张不重样":return en?"Greater Honors, no repeats. 24 pts":"14枚すべて別の牌。七星不靠で24点";
            default:return chinese;
        }
    }
}
#endif
