#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if !TABLE_VRC
using UnityEngine;
public static partial class BakeNight {
    static void SalonFurniture(){
        var rack=game.rack;
        game.trim=colors["brass"];game.highlight=colors["enamel"];game.inset=colors["carbon"];
        game.splash=Part(rack,"Splash",0,.06f,0,true);
        game.dropLabel=Letter(rack,"",0,.013f,0,.022f,78,true);
        game.splash.gameObject.SetActive(false);
        var hub=game.hub=Part(rack,"SalonHub");
        game.winds=new TextMesh[3];
        game.startLabel=Letter(hub,"升牌",0,.0115f,-.057f,.014f,90,true);
        for(int p=1;p<4;p++){
            Transform arm=Node(hub,"Seat",0,0,0);arm.localRotation=Quaternion.Euler(0,-90*p,0);
            game.winds[p-1]=Letter(arm,"东南西北"[p].ToString(),0,.0115f,-.057f,.013f);
        }
        game.dice=new Transform[2];
        for(int i=0;i<2;i++){
            Transform d=game.dice[i]=Node(hub,"Pips",(i-.5f)*.030f,.020f,0);
            Shape(d,"Shell",colors["pearl"],0,0,0,.023f,.023f,.023f);
            int[][] dots={new[]{4},new[]{0,8},new[]{0,4,8},new[]{0,2,6,8},new[]{0,2,4,6,8},new[]{0,1,2,6,7,8}};
            for(int j=0;j<6;j++){
                var face=Node(d,"Face",0,0,0);
                face.localRotation=Quaternion.Euler(j==0?0:j==1?90:j==2?-90:j==5?180:0,0,j==3?90:j==4?-90:0);
                foreach(int dot in dots[j])Disc(face,j==0||j==3?colors["red"]:colors["ink"],(dot%3-1)*.006f,.0116f,(dot/3-1)*.006f,j==0?.008f:.0039f,.00045f);
            }
        }
        game.selector=Node(rack,"House rules",0,0,0);
        game.choices=new Transform[10];game.choiceLabels=new TextMesh[10];
        string[] options={"立直四麻","立直三麻","四川麻将","国标麻将","台湾麻将","广东麻将","红中麻将","十七步","夜局","水轮对决"};
        for(int k=0;k<10;k++){
            int i=k%5;
            var b=game.choices[k]=Part(game.selector,"Panel",(i-2)*.094f,.011f,k<5?-.176f:-.249f,true);
            b.localScale=new Vector3(.83f,1,1.10f);
            game.choiceLabels[k]=Letter(b,options[k],0,.005f,0,.020f,90,true);
        }
        game.readout=Node(rack,"Stand",0,.018f,-.29f);
        var strip=Part(game.readout,"Plate");strip.localScale=new Vector3(.94f,.8f,.37f);
        game.callout=Letter(game.readout,"",0,.006f,0,.0178f,90,true);
        game.readout.gameObject.SetActive(false);
        game.sheet=Node(rack,"Scoring",0,.104f,-.085f);
        game.sheet.localEulerAngles=new Vector3(-24,0,0);
        var card=Part(game.sheet,"Plate");card.localScale=new Vector3(.95f,1,1.74f);
        game.sheetTitle=Letter(game.sheet,"",0,.007f,.052f,.025f,90,true);
        game.sheetNote=Letter(game.sheet,"",0,.007f,.004f,.016f);
        game.sheetScore=Letter(game.sheet,"",0,.007f,-.053f,.017f,90,true);
        game.sheet.gameObject.SetActive(false);
        var gold=new Material(game.trim);
        gold.name="Golden guide";gold.color=new Color(1f,.65f,.13f);
        gold.EnableKeyword("_EMISSION");gold.SetColor("_EmissionColor",new Color(.9f,.43f,.055f));
        UnityEditor.AssetDatabase.CreateAsset(gold,dir+"DrawGold.mat");
        game.marker=Node(rack,"Draw",0,0,0);
        for(int i=-1;i<=1;i+=2){
            var arrow=Shape(game.marker,"Wing",gold,.006f*i,0,0,.017f,.0038f,.0038f);
            arrow.localRotation=Quaternion.Euler(0,0,i*39);
        }
        Shape(game.marker,"Jewel",gold,0,.011f,0,.007f,.007f,.007f).localRotation=Quaternion.Euler(27,30,45);
        game.jumpMark=UnityEngine.Object.Instantiate(game.marker,rack,false);
        game.jumpMark.gameObject.SetActive(false);
        game.pointsBar=Node(rack,"Points",0,0,0);
        game.stakes=new Transform[4];game.balances=new TextMesh[4];
#if TABLE_SOLO
        game.northTrays=new Transform[4];
        game.cutInks=new[]{Paint("Drawn cut","00D887"),Paint("Hand cut","FFBD17")};
#endif
        for(int seat=0;seat<4;seat++){
            var arm=Node(game.pointsBar,"Account",0,0,0);
            arm.localRotation=Quaternion.Euler(0,-90*seat,0);
#if TABLE_SOLO
            var tray=game.northTrays[seat]=Node(arm,"Kita",-.295f,.00135f,-.337f);
            Shape(tray,"Lacquer",game.inset,0,0,0,.098f,.00125f,.037f);
            Shape(tray,"Inlay",game.trim,0,.0007f,.017f,.092f,.0003f,.0012f);
            tray.gameObject.SetActive(false);
#endif
            var stick=game.stakes[seat]=Node(arm,"Riichi",0,.014f,-.073f);
            Shape(stick,"Ivory",colors["pearl"],0,0,0,.061f,.003f,.007f);
            Disc(stick,colors["red"],0,.0016f,0,.0056f,.00045f);
            float accountX=0;
#if TABLE_SOLO
            if(seat==0)accountX=.286f;
#endif
            var socket=Part(arm,"Plate",accountX,.020f,-.383f);
            socket.localScale=new Vector3(.221f,.8f,.19f);
            game.balances[seat]=Letter(arm,"",accountX,.026f,-.383f,.014f,90,true);
        }
        game.pointsBar.gameObject.SetActive(false);
#if !TABLE_SOLO
        game.roomPanel=Node(rack,"Rooms",0,0,0);
        game.roomRow=new Transform[5];game.roomText=new TextMesh[5];
        for(int i=0;i<5;i++){
            var row=game.roomRow[i]=Node(game.roomPanel,"Room",0,.013f,-.076f-.063f*i);
            var bg=Part(row,"Plate");bg.localScale=new Vector3(1,1,.49f);
            game.roomText[i]=Letter(row,"",0,.007f,0,.020f,90,true);
        }
        game.pad=Node(game.roomPanel,"Direct",0,0,0);
        game.digits=new Transform[12];
        for(int i=0;i<12;i++){
            var key=game.digits[i]=Part(game.pad,"Panel",(i%3-1)*.101f,.011f,-.109f-i/3*.069f,true);
            key.localScale=new Vector3(.84f,1,1.04f);
            Letter(key,i==11?"退格":"123456789.0"[i].ToString(),0,.005f,0,.023f,90,true);
        }
        game.pad.gameObject.SetActive(false);
        game.roomPanel.gameObject.SetActive(false);
#endif
        game.marker.gameObject.SetActive(false);
        game.edges=new Transform[2];
        for(int i=0;i<2;i++){
            game.edges[i]=Shape(rack,"Flip",colors["led"],0,0,0,.027f,.002f,.004f);
            game.edges[i].gameObject.SetActive(false);
        }
        game.dome.gameObject.SetActive(false);
    }
}
#endif
