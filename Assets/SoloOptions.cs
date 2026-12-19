#define TABLE_PICO
#define TABLE_SOLO
#define TRIAL_SPACEPRO
#if TABLE_SOLO
using UnityEngine;
public partial class NightTable {
    readonly int[] soloOptions={255,255,255,255,255,255,255};
    int presetScreen,presetSlot,ruleBit,ruleDraft,ruleStyle,editDigit;
    string presetDigits="",presetStatus="";
    readonly int[] localRuleSlots=new int[3];
    const string RuleStore="mahjong.v2.preset.";
    string PresetWord(string zh,string en,string ja){return language==0?zh:language==1?en:ja;}
    static string PresetCode(int id){
        if(id<0||id>=7*2048)return "";
        var s=id.ToString("D5");int sum=7;
        for(int i=0;i<5;i++)sum+=(s[i]-'0')*(i%2==0?3:1);
        return s+(sum%10);
    }
    static int PresetValue(string s){
        if(string.IsNullOrEmpty(s)||s.Length!=6)return -1;
        int n=0;
        for(int i=0;i<5;i++){if(s[i]<'0'||s[i]>'9')return -1;n=n*10+s[i]-'0';}
        return PresetCode(n)==s?n:-1;
    }
    bool ValidRuleBit(int bit){
        if(bit<6||bit==8)return ruleStyle<2&&(bit!=0||ruleStyle!=1);
        if(bit==6)return ruleStyle==2;
        if(bit==7)return ruleStyle>=3&&ruleStyle<=5;
        return true;
    }
    void StepBit(int step){
        do ruleBit=(ruleBit+11+step)%11;while(!ValidRuleBit(ruleBit));
    }
    string BitName(){
        switch(ruleBit){
            case 0:return PresetWord("赤五万","Red 5 Man","赤五萬");
            case 1:return PresetWord("赤五筒","Red 5 Pin","赤五筒");
            case 2:return PresetWord("赤五索","Red 5 Sou","赤五索");
            case 3:return PresetWord("食断","Open tanyao","喰いタン");
            case 4:return PresetWord("里宝牌","Ura dora","裏ドラ");
            case 5:return PresetWord("杠宝牌","Kan dora","槓ドラ");
            case 6:return PresetWord("换三张","Exchange 3","三枚交換");
            case 7:return PresetWord("允许吃牌","Allow chi","チーあり");
            case 8:return PresetWord("一发","Ippatsu","一発");
            case 9:return PresetWord("听牌提示","Wait hints","待ち表示");
            default:return PresetWord("快速人机","Fast bots","高速 CPU");
        }
    }
    void OpenPreset(){
        ruleStyle=selectedStyle;ruleDraft=soloOptions[ruleStyle];presetScreen=1;
        presetStatus="";ruleBit=-1;StepBit(1);
        for(int i=0;i<3;i++)if(Application.isPlaying)localRuleSlots[i]=PlayerPrefs.GetInt(RuleStore+i,0);
        Draw();
    }
    void PresetMenu(){
        ResetSoloKeys();startLabel.text=other.text=tip.text="";
        heading.text=choiceLabels[ruleStyle].text+"   /   "+PresetCode(ruleStyle*2048+ruleDraft);
        if(presetScreen==3){
            heading.text=PresetWord("导入代码","Import code","コード入力");status.text=presetStatus;
            for(int i=0;i<6;i++)MenuButton(i,(i-2.5f)*.09f,(i==editDigit?"[ ":"")+presetDigits[i]+(i==editDigit?" ]":""),-.204f);
            MenuButton(6,-.066f,PresetWord("返回","Back","戻る"));MenuButton(7,.066f,PresetWord("导入","Import","読込"));
            return;
        }
        if(presetScreen==2){
            int id=localRuleSlots[presetSlot]-1;
            status.text=presetStatus!=""?presetStatus:id<0?"—":PresetCode(id);
            for(int i=0;i<3;i++)MenuButton(i,(i-1)*.099f,PresetWord("预设","Slot ","保存先 ")+(i+1)+(i==presetSlot?" *":""),-.20f);
            MenuButton(3,-.18f,PresetWord("保存","Save","保存"));MenuButton(4,-.09f,PresetWord("读取","Load","読込"));
            MenuButton(5,0,PresetWord("返回","Back","戻る"));MenuButton(6,.09f,PresetWord("导入代码","Enter code","コード入力"));
            MenuButton(7,.18f,PresetWord("还原","Reset","初期値"));return;
        }
        bool on=((ruleDraft&(1<<ruleBit))!=0)^(ruleBit==8||ruleBit==9);
        status.text=BitName()+"    "+(on?"ON":"OFF");
        MenuButton(1,-.13f,"<",-.21f);MenuButton(2,0,on?"ON":"OFF",-.21f);MenuButton(3,.13f,">",-.21f);
        MenuButton(0,-.15f,"配牌");MenuButton(4,-.05f,PresetWord("预设","Presets","保存先"));
        MenuButton(5,.05f,"取消");MenuButton(6,.15f,PresetWord("应用","Apply","適用"));
    }
    void PresetAction(int k){
        presetStatus="";
        if(presetScreen==3){
            if(k<6){
                var chars=presetDigits.ToCharArray();editDigit=k;
                chars[k]=(char)('0'+(chars[k]-'0'+1)%10);presetDigits=new string(chars);
            }else if(k==6)presetScreen=2;
            else{
                int value=PresetValue(presetDigits);
                if(value<0)presetStatus=PresetWord("代码无效","Invalid code","無効なコード");
                else ReadRule(value);
            }
        }else if(presetScreen==2){
            if(k<3)presetSlot=k;
            else if(k==3){
                int n=localRuleSlots[presetSlot]=1+ruleStyle*2048+ruleDraft;
                if(Application.isPlaying){PlayerPrefs.SetInt(RuleStore+presetSlot,n);PlayerPrefs.Save();}
                presetStatus=PresetWord("已保存","Saved","保存済み")+"  "+PresetCode(n-1);
            }else if(k==4)ReadRule(localRuleSlots[presetSlot]-1);
            else if(k==5)presetScreen=1;
            else if(k==6){presetScreen=3;presetDigits="000000";editDigit=0;}
            else if(k==7){ruleDraft=255;presetScreen=1;}
        }else if(k==1||k==3)StepBit(k==1?-1:1);
        else if(k==2)ruleDraft^=1<<ruleBit;
        else if(k==4)presetScreen=2;
        else if(k==5||k==6||k==0){
            presetScreen=0;ResetSoloKeys();
            if(k!=5){selectedStyle=ruleStyle;soloOptions[selectedStyle]=ruleDraft;}
            if(k==0){EditDeck();return;}
        }
        Draw();
    }
    void ReadRule(int id){
        if(id<0||id>=7*2048)return;
        ruleStyle=id/2048;ruleDraft=id%2048;ruleBit=-1;StepBit(1);presetScreen=1;
    }

    readonly AudioClip[] felt=new AudioClip[3];
    AudioClip callCue;
    int cueAt=-1;
    SalonRules cueMatch;
    void LoadTableAudio(){
        for(int i=0;i<3;i++)felt[i]=Resources.Load<AudioClip>("ViaAudio/Felt"+i);
        callCue=Resources.Load<AudioClip>("ViaAudio/Chime");
    }
    void DealerTap(Vector3 at,int seatIndex){
        var clip=felt[(seatIndex+match.Left)%3];
        if(!clip){Tap(at,11,.60f);return;}
        if(!Application.isPlaying)return;
        var src=taps[soundIndex];soundIndex=(soundIndex+1)%taps.Length;
        src.transform.position=at;src.pitch=Random.Range(.97f,1.03f);src.PlayOneShot(clip,.88f);
    }
    void LocalCallCue(){
        if(match.Phase!=SalonRules.ResponsePhase||match.Turn!=Me||(match.Options&(SalonRules.Chi|SalonRules.Pon|SalonRules.Kan))==0){
            cueAt=-1;return;
        }
        int token=(match.Left*4+match.From)*64+match.Last;
        if(cueMatch==match&&cueAt==token)return;
        cueMatch=match;cueAt=token;
        if(Application.isPlaying&&sound&&callCue)sound.PlayOneShot(callCue,.56f);
    }
}
#endif
