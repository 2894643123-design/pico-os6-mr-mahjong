#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using System;
using System.Collections.Generic;
using System.Text;

// Game labels are assembled from a mix of fixed captions, tile faces, counts
// and score fragments. Keep the source strings used by the game unchanged.
public static class SoloGameText {
    sealed class Word {
        public Dictionary<char,Word> next;
        public string en,ja;
    }
    static readonly Word root=new Word();
    static void Add(string source,string en,string ja){
        Word word=root;
        foreach(char c in source){
            if(word.next==null)word.next=new Dictionary<char,Word>();
            Word child;
            if(!word.next.TryGetValue(c,out child)){
                child=new Word();
                word.next.Add(c,child);
            }
            word=child;
        }
        word.en=en;word.ja=ja;
    }
    static SoloGameText(){
        foreach(string row in Terms.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries)){
            var cells=row.Split('|');
            Add(cells[0],cells[1],cells[2]);
        }
        for(int i=0;i<4;i++){
            string wind="东南西北"[i].ToString();
            string en=new[]{"East","South","West","North"}[i];
            string jp="東南西北"[i].ToString();
            Add(wind,"ESWN"[i].ToString(),jp);
            Add(wind+"家",en,jp+"家");
            Add(wind+"家抓牌",en+" draws",jp+"家 配牌");
            Add(wind+"家摸牌",en+" draws",jp+"家 ツモ");
            Add(wind+"家出牌",en+" discards",jp+"家 打牌");
            Add(wind+"家打",en+" discards",jp+"家 打");
            Add(wind+"家摸切",en+" discards the draw",jp+"家 ツモ切り");
            Add(wind+"家手切",en+" discards from hand",jp+"家 手出し");
            Add(wind+"家立直",en+" declares riichi",jp+"家 リーチ");
            Add("拿取"+wind+"家","Take "+en+"'s",jp+"家の捨て牌");
            if(i<2)for(int j=0;j<4;j++)
                Add(wind+"一二三四"[j]+"局",en+" "+(j+1),jp+(j+1)+"局");
        }
        // Use standard m/p/s notation for the two different bamboo spellings.
        for(int n=1;n<=9;n++)for(int i=0;i<4;i++)
            Add(n.ToString()+"万筒条索"[i],n.ToString()+"mpss"[i],n.ToString()+"萬筒索索"[i]);
    }
    static bool NeedsGap(char c){
        return char.IsLetterOrDigit(c)||c=='+'||c=='-';
    }
    public static string Translate(string source,int lang){
        if((lang!=1&&lang!=2)||string.IsNullOrEmpty(source))return source;
        StringBuilder output=null;
        bool english=lang==1,afterTerm=false;
        for(int at=0;at<source.Length;){
            Word current=root,best=null;
            int end=at;
            for(int scan=at;scan<source.Length&&current.next!=null;scan++){
                if(!current.next.TryGetValue(source[scan],out current))break;
                if(current.en!=null){best=current;end=scan+1;}
            }
            if(best==null){
                if(output!=null){
                    if(english&&afterTerm&&NeedsGap(source[at]))output.Append(' ');
                    output.Append(source[at]);
                }
                at++;afterTerm=false;
                continue;
            }
            string text=english?best.en:best.ja;
            if(at==0&&end==source.Length)return text;
            if(output==null){
                output=new StringBuilder(source.Length*2);
                output.Append(source,0,at);
            }
            if(text.Length>0){
                if(english&&output.Length>0&&NeedsGap(output[output.Length-1])&&NeedsGap(text[0]))output.Append(' ');
                output.Append(text);
                afterTerm=NeedsGap(text[text.Length-1]);
            }
            at=end;
        }
        return output==null?source:output.ToString();
    }
    // One row per caption or independently meaningful score/turn fragment.
    const string Terms=@"
VR麻将单机试玩版|VR Mahjong Offline Demo|VR麻雀 シングル体験版
MR麻将单机试玩版|MR Mahjong Offline Demo|MR麻雀 シングル体験版
VR麻将|VR Mahjong|VR麻雀
立直四麻|Riichi 4P|四人麻雀
立直三麻|Riichi 3P|三人麻雀
四川麻将|Sichuan|四川麻雀
国标麻将|MCR|中国国標
台湾麻将|Taiwanese|台湾麻雀
广东麻将|Cantonese|広東麻雀
红中麻将|Red Dragon|紅中麻雀
十七步|17 Steps|十七歩
夜局|Night Match|夜局
水轮对决|Splash Duel|水輪対決
日麻|Riichi|リーチ麻雀
三麻|3P Riichi|三麻
川麻|Sichuan|四川
国标|MCR|国標
台麻|Taiwanese|台湾
广东|Cantonese|広東
红中|Red Dragon|紅中
开始人机|Play vs AI|対局開始
人机|AI|CPU
四口机|4-port|四口卓
八口机|8-port|八口卓
配牌|Tiles|配牌
困难|Hard|上級
简单|Easy|初級
定位|Align|位置調整
透视|MR|透過
退出游戏？|Quit game?|終了しますか？
退出游戏|Quit|終了
确认退出|Quit|終了する
离开本局？|Leave this hand?|対局を終了？
确认离桌|Leave now|退席する
离桌|Leave|退席
取消|Cancel|取消
确认|OK|決定
完成|Done|完了
还原|Reset|初期化
返回|Back|戻る
继续|Continue|続ける
再来|Replay|もう一局
再战|Rematch|再戦
再开一场|New match|再対局
下一局|Next hand|次局
本局结束|Hand over|終局
一局战|1 hand|一局戦
东风战|East only|東風戦
半庄战|East/South|半荘戦
东风战结束    你是第|East match over · Rank|東風戦終了　あなたは
半庄战结束    你是第|Match over · Rank|半荘戦終了　あなたは
本场|honba|本場
连庄|Dealer stays|連荘
结束|over|終了
你是第|Your rank|あなたは
名||位
教学|Lessons|練習
设置|Settings|設定
语言|Language|言語
牌桌大小|Table size|卓の大きさ
理牌|Sort|理牌
选择课程|Pick a lesson|講座を選択
课程|Courses|講座
上手操作|Controls|基本操作
基础牌型|Hand shapes|基本の形
听牌练习|Waits|待ち練習
进阶规则|Advanced|応用ルール
顺刻雀头|Sets & pairs|面子と雀頭
场风自风|Wind types|場風と自風
风牌计翻|Wind han|風牌の翻数
两面搭|Two-sided|両面待ち
嵌张搭|Closed wait|嵌張待ち
边张搭|Edge wait|辺張待ち
复合听牌|Split waits|複合待ち
三面五面|3 or 5 ways|三面・五面
国标起和|8 fan rule|8点縛り
国标基础|MCR basics|国標入門
立直进阶|Riichi|リーチ応用
特殊牌型|Special hands|特殊な役
桌面定位|Align table|卓の調整
翻起手牌|Lift tiles|手牌を起こす
摸牌出牌|Draw & play|ツモと打牌
拆分手牌|Tile groups|面子分け
听牌和牌|Tenpai & win|聴牌と和了
门清鸣牌|Open & closed|門前と鳴き
立直宝牌|Riichi & dora|立直とドラ
十三不靠|Knitted hand|十三不搭
双手握住桌边两秒 · 再碰取消|Hold both edges for 2s · Tap again to cancel|卓の両端を2秒握る・再タッチで取消
双手握住桌边两秒 · B 键取消|Hold both edges for 2s · B to cancel|卓の両端を2秒握る・Bで取消
已取消定位|Alignment canceled|位置調整を取消
已松手并重置桌位|Table reset|卓の位置をリセット
牌桌已定位|Table aligned|位置調整完了
洗牌|Shuffling|洗牌
升牌|Raise tiles|配牌開始
首掷定方|Roll for wall|一投目で山を決定
二掷定墩|Roll for break|二投目で取り出し位置を決定
跳牌   拿两张上牌|Skip one stack · Take both top tiles|一山飛ばして上の2枚を取る
抓一张放上牌架|Rack one tile|1枚取って手牌へ
抓四张放上牌架|Rack four tiles|4枚取って手牌へ
双手捏住牌列两端，向前上方翻起|Pinch both ends and roll up and forward|両端をつまんで前上方に起こす
按住两端任意一张，向前拖起整排|Drag either end forward to lift the row|端の牌を前に引き、手牌を起こす
牌数不足，至少|Too few tiles · Minimum|牌が不足・最低
摸金标处的牌|Draw the marked tile|金色の印からツモ
停和 · 陪打|Dead hand · Keep playing|和了放棄・続行
停和|Dead hand|和了放棄
换一组|Other run|別の順子
换三张|Exchange 3|三枚交換
换三张 · 同花色扣入虚线框|Place 3 of one suit in the dashed slots|同じ色の3枚を点線の枠に伏せる
确认换牌 · 可拿回手牌|Confirm or take tiles back|交換を確定するか手牌に戻す
已放三张 · 可拿回手牌|3 placed · Take a tile back to change it|3枚選択済み・手牌に戻して変更
请放同一花色的三张牌|Choose 3 of the same suit|同じ色の3枚を選択
重选|Reset|選び直す
定缺|Choose a void suit|定缺
定缺 · 选择不留的花色|Select the suit to discard first|最初に捨てる色を選択
已交下家|Passed right|下家へ交換
已交对家|Passed across|対面へ交換
已交上家|Passed left|上家へ交換
吃 · 选择要用的两张牌|Chi · Choose two tiles to use|チーに使う2枚を選択
不足八番|< 8 fan|8点未満
仅自摸|Tsumo only|ツモのみ
确认报和？|Declare win?|和了を宣言？
确认荣和|Confirm ron|ロン宣言
确认自摸|Confirm tsumo|ツモ宣言
报和|Win|和了
荣和|Ron|ロン
自摸|Tsumo|ツモ
役种|Yaku|役一覧
符明细|Fu details|符の内訳
下一家|Next seat|次の人
过|Pass|パス
取消立直|Undo riichi|立直取消
立直|Riichi|リーチ
拔北|Kita|抜き北
缺万|Void m|萬子抜き
缺筒|Void p|筒子抜き
缺条|Void s|索子抜き
先打缺门，摸牌已上架|Discard void suit first · Draw racked|指定の色を先に切る・ツモ牌は手牌へ
此牌不能打，已上架|Illegal discard · Tile racked|この牌は切れません・手牌へ
先打缺门|Discard void suit first|指定の色を先に切る
此牌不能打|Illegal discard|この牌は切れません
东家先摸|East draws first|東家からツモ
请先摸牌|Draw first|先にツモ
请摸牌|Draw a tile|ツモしてください
请出牌|Discard a tile|打牌してください
可以自摸|Tsumo available|ツモ和了可能
打出听牌张|Discard into tenpai|聴牌になる牌を切る
摸切|Tsumogiri|ツモ切り
手切|From hand|手出し
摸牌|Draw|ツモ
抓牌|Draw|ツモ
出牌|Discard|打牌
放入右侧虚线框|Place on the dashed marks at right|右の点線枠に置く
拿取|Take from|取る
放到金框|Place in the gold outline|を金枠に置く
先放自己的牌|Place your own tiles first|先に自分の牌を置く
吃|Chi|チー
碰|Pon|ポン
杠|Kan|カン
加杠|Added kan|加槓
暗杠|Closed kan|暗槓
明杠|Open kan|明槓
补牌|Replacement|補充牌
流局|Drawn hand|流局
家听牌|in tenpai|人聴牌
未听罚符|Noten penalty|ノーテン罰符
全员听牌|All tenpai|全員聴牌
全员未听|All noten|全員ノーテン
查叫|Noten charges|未聴罰
退税|Refunds|槓点返還
错和|Invalid win|誤和了
诈和|False win|チョンボ
振听|Furiten|フリテン
无役|No yaku|役なし
各付|Paid to each|各家に支払
每家|Each pays|各家
呼叫转移|Kan transfer|槓点移転
五番封顶|5 fan cap|5番上限
十番封顶|10 fan cap|10番上限
无红中|No Red Dragon|中なし
底符|Base|副底
暗刻|Closed triplet|暗刻
明刻|Open triplet|明刻
连风雀头|Double wind pair|連風牌の対子
三元雀头|Dragon pair|三元牌の対子
自风雀头|Seat wind pair|自風牌の対子
场风雀头|Round wind pair|場風牌の対子
雀头|Pair|雀頭
单骑|Pair wait|単騎待ち
嵌张|Closed wait|嵌張待ち
边张|Edge wait|辺張待ち
门清荣和|Closed ron|門前ロン
平和自摸|Pinfu tsumo|平和ツモ
副露荣和补足|Open ron bonus|副露ロン加符
进位至|rounded to|切上げ
役满不计符|Yakuman · No fu|役満・符計算なし
国士无双|Thirteen Orphans|国士無双
十三幺|Thirteen Orphans|十三幺
九莲宝灯|Nine Gates|九蓮宝燈
大三元|Big Three Dragons|大三元
大四喜|Big Four Winds|大四喜
小四喜|Little Four Winds|小四喜
四暗刻|Four Closed Triplets|四暗刻
四杠子|Four Kans|四槓子
字一色|All Honors|字一色
绿一色|All Green|緑一色
清老头|All Terminals|清老頭
两立直|Double Riichi|ダブル立直
一发|Ippatsu|一発
门清自摸|Closed Tsumo|門前清自摸和
岭上开花|Rinshan|嶺上開花
海底摸月|Last Draw|海底摸月
河底捞鱼|Last Discard|河底撈魚
七对子|Seven Pairs|七対子
平和|Pinfu|平和
平和 2番|All Chows 2 fan|平和 2番
断幺九|All Simples|断么九
役牌|Yakuhai|役牌
场风|Round Wind|場風
自风|Seat Wind|自風
混一色|Half Flush|混一色
清一色|Full Flush|清一色
混老头|Terminals & Honors|混老頭
混全带幺九|Mixed Outside|混全帯么九
纯全带幺九|Pure Outside|純全帯么九
对对和|All Triplets|対々和
三暗刻|Three Closed Triplets|三暗刻
三杠子|Three Kans|三槓子
小三元|Little Three Dragons|小三元
一气通贯|Pure Straight|一気通貫
三色同顺|Mixed Triple Run|三色同順
三色同刻|Triple Pung|三色同刻
一杯口|Twin Runs|一盃口
二杯口|Twice Twin Runs|二盃口
宝牌|Dora|ドラ
里宝牌|Ura Dora|裏ドラ
赤宝牌|Red dora|赤ドラ
累计役满|Counted yakuman|数え役満
役满|Yakuman|役満
七对|Seven Pairs|七対子
将对|2/5/8 Triplets|二五八対々
幺九牌|Outside Hand|帯么九
大对子|All Triplets|対々和
根|Root|根
杠上花|Kan Draw|嶺上開花
抢杠|Robbing a Kan|槍槓
金钩钓|Single Tile Left|金鈎釣
七星不靠|Greater Knitted Honors|七星不靠
全不靠|Lesser Knitted Honors|全不靠
组合龙|Knitted Straight|組合龍
箭刻|Dragon Pung|三元刻
圈风刻|Round Wind Pung|場風刻
门风刻|Seat Wind Pung|自風刻
门前清|Concealed Hand|門前清
不求人|Fully Concealed|不求人
抢杠和|Robbing a Kong|槍槓和
杠上开花|Replacement Win|槓上開花
妙手回春|Last Draw|妙手回春
海底捞月|Last Discard|海底撈月
五门齐|All Types|五門斉
推不倒|Reversible Tiles|推不倒
缺一门|One Voided Suit|缺一門
全双刻|All Even Pungs|全双刻
全小|Lower Tiles|全小
全大|Upper Tiles|全大
全中|Middle Tiles|全中
小于五|Lower Four|小于五
大于五|Upper Four|大于五
断幺|All Simples|断么九
无字|No Honors|無字
碰碰和|All Pungs|碰碰和
和绝张|Last Copy|和絶張
四杠|Four Kongs|四槓
一色双龙会|Pure Terminal Chows|一色双龍会
清幺九|All Terminals|清么九
连七对|Seven Shifted Pairs|連七対
混幺九|Terminals & Honors|混么九
四归一|Tile Hog|四帰一
全带幺|Outside Hand|全帯么
全带五|All Fives|全帯五
三色双龙会|Mixed Terminal Chows|三色双龍会
全求人|Melded Hand|全求人
单钓将|Pair Wait|単釣将
坎张|Closed Wait|嵌張
双暗刻|Two Concealed Pungs|双暗刻
三风刻|Three Wind Pungs|三風刻
双箭刻|Two Dragon Pungs|双箭刻
幺九刻|Terminal/Honor Pung|么九刻
三色三同顺|Mixed Triple Chow|三色三同順
三同刻|Triple Pung|三同刻
清龙|Pure Straight|清龍
三杠|Three Kongs|三槓
双暗杠|Two Closed Kongs|双暗槓
明暗杠|Open & Closed Kongs|明暗槓
双明杠|Two Open Kongs|双明槓
一色四同顺|Quadruple Chow|一色四同順
一色三同顺|Pure Triple Chow|一色三同順
一般高|Pure Double Chow|一般高
一色四步高|Four Shifted Chows|一色四歩高
一色三步高|Pure Shifted Chows|一色三歩高
花龙|Mixed Straight|花龍
三色三步高|Mixed Shifted Chows|三色三歩高
一色四节高|Four Shifted Pungs|一色四節高
一色三节高|Pure Shifted Pungs|一色三節高
三色三节高|Mixed Shifted Pungs|三色三節高
连六|Short Straight|連六
老少副|Two Terminal Chows|老少副
喜相逢|Mixed Double Chow|喜相逢
双同刻|Double Pung|双同刻
无番和|Chicken Hand|無番和
门清一摸三|Closed Tsumo|門清一摸三
门清|Closed Hand|門前
碰碰胡|All Pungs|対々和
三元刻|Dragon Pung|三元刻
风刻|Wind Pung|風刻
五暗刻|Five Closed Pungs|五暗刻
平胡|All Chows|平胡
对对胡|All Pungs|対々和
番子|Value Honors|役牌
鸡胡|Chicken Hand|鶏胡
底胡|Base Win|基本和
当前不能这样操作|Not available now|今はできません
查看下一泡颜色|See the next bubble|次の玉の色を見る
瓶底敲桌沿，跳过本次|Tap bottle base on edge to skip|瓶の底で卓の縁を叩いてスキップ
本次伤害加一|+1 damage this turn|今回のダメージ+1
流局时让对家停一回合|On draw, rival skips one turn|流局時に相手を1回休ませる
另一手拿火机，靠近烟头点燃|Bring the lighter to the tip|反対の手でライターを先端に近づける
互换下一泡颜色|Flip the next color|次の玉の色を反転
选一至三张余牌换牌|Swap 1–3 spare tiles|余り牌を1～3枚交換
选一张配牌变万能牌|Turn one tile wild|手牌1枚を万能牌にする
查看对家三张手牌|Reveal 3 rival tiles|相手の手牌を3枚見る
抵消一点伤害|Block 1 damage|ダメージを1軽減
按住使用键，火焰靠近烟头|Hold Use · Bring flame to tip|使用を押しながら火を先端に近づける
窥镜|Lens|ルーペ
啤酒|Beer|ビール
断口锯|Saw|ノコギリ
双环手铐|Cuffs|手錠
止痛烟|Cigarette|タバコ
逆转器|Inverter|反転器
换牌符|Swap charm|交換札
白鬼牌|Wild tile|万能牌
照牌镜|Spyglass|透視鏡
护命牌|Shield|お守り
打火机|Lighter|ライター
跳过红泡|Red skipped|赤玉をスキップ
跳过蓝泡|Blue skipped|青玉をスキップ
向右滑开|Slide right|右にスライド
已生效|active|発動
白鬼|Wild|万能牌
记住红蓝数量|Remember red and blue counts|赤玉と青玉の数を覚える
弃牌|Discards|捨て牌
手牌|Hand|手牌
等待对家|Waiting for rival|相手待ち
等候对家|Waiting for rival|相手待ち
确认未听|Not ready|ノーテン確定
确认听牌|Ready|聴牌確定
关提示|Hide hints|ヒント切
提示|Hints|ヒント
把牌放入架内|Place tiles on the rack|牌を手牌台に置く
你的回合|Your turn|あなたの番
已选|Selected|選択済
本轮|This turn|今回
等候对家弃牌|Rival is discarding|相手の打牌待ち
确认振听|Furiten OK|振聴で続行
打出|Discard|打牌
结束本轮|End turn|手番終了
清空|Clear|クリア
振听 · 本局不能荣和|Furiten · No ron this hand|フリテン・今局はロン不可
未听牌|Not ready|ノーテン
可荣和|Ron available|ロン可能
对家正在决断|Rival is deciding|相手の判断待ち
确认见逃|Pass now|見逃し確定
见逃|Pass|見逃し
你先手|You go first|あなたが先手
对家先手|Rival goes first|相手が先手
你荣和了|You won by ron|あなたがロン
你荣和|Your ron|あなたがロン
对家荣和|Rival's ron|相手がロン
你赢了|You win|あなたの勝ち
对家获胜|Rival wins|相手の勝ち
等待对家确认|Waiting for confirmation|相手の確認待ち
对家回合|Rival's turn|相手の番
对家|Rival|相手
自己|Self|自分
换道具|Next item|道具変更
背包已满    新得|Bag full · New item|持ち物が満杯・入手
替换|Replace|交換
或放弃新道具|or skip the new item|または新しい道具を捨てる
换一件|Next item|次の道具
放弃新件|Skip item|捨てる
等对家整理背包|Rival is sorting items|相手が持ち物を整理中
再按一次离桌，结束本场|Press Leave again to end the match|もう一度退席で対局終了
请先放好牌|Place the tile first|先に牌を置いてください
需要正好 13 张牌|Exactly 13 tiles needed|13枚そろえてください
先清空选择或打出|Clear or discard first|選択解除か打牌を先に
把余牌放到牌河|Move spare tiles to the river|余り牌を河に置く
见逃后本局不能荣和|Passing blocks ron this hand|見逃すと今局はロン不可
含听张，继续将振听|A winning tile is selected · Furiten if played|待ち牌を切るとフリテン
未听牌，确认后本局不能荣和|Not ready · Confirming blocks ron|ノーテン・確定後はロン不可
移到牌河再松手|Release over the river|河の上で離す
牌架已满|Rack full|手牌台が満杯
在牌架上方松手|Release over the rack|手牌台の上で離す
已到本轮选择上限|Turn limit reached|今回の選択上限です
镜面对准匣印|Align the lens with the mark|レンズを印に合わせる
当前不可用|Unavailable now|今は使用不可
拿起匣子，再对准圆印|Lift the case and line up the circle|箱を持ち、丸印に合わせる
生命已满或本局已经恢复|At full health or already healed|体力満タンか今局回復済み
仅限自己的轮盘回合，每次最多两件|Your duel turn only · Max 2 items|自分の対決手番のみ・2個まで
当前阶段不能使用|Cannot use now ·|今は使用不可・
退格|Delete|削除
听|Waits|待ち
张|tiles|枚
家|seat|家
余|Left|残り
局||局
第|Hand|第
和|Win on|和了
红|Red|赤
蓝|Blue|青
万|m|萬
筒|p|筒
条|s|索
索|s|索
白|White|白
发|Green|發
中|Red|中
明|Shown|明
暗|Closed|暗
刻|Triplet|刻
缺|Void|抜き
打|Discard|打
翻|han|翻
番|fan|番
台|tai|台
符|fu|符
连风|Double wind|連風
三元|Dragons|三元
你|You|あなた
先手|go first|先手
";
}
#endif
