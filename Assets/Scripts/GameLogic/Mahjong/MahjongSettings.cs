
using Mono.Cecil.Cil;
using UnityEditor;

public class MahjongSettings
{
    static int startingPoint = 25000;
    static int TopRequiredPoint = 30000;
    static bool Tobu = true;
    static bool akaDora = true;
    static bool use3Aka = true;
    static bool use4Aka = false;

    static bool kuitann = true;// 食断
    static int hanhu = 1; //番缚，不知道日语是什么。
    static bool easyTip = true; // 提示，同牌提示、听牌提示、dora提示
    static bool openHandsAll = false; //全部公开手牌。

    static bool has四风连打 = true;
    static bool has四家立直 = true;
    static bool has四杠散了 = true;
    static bool has三家和了 = false;
    static bool hasPao_Daisangen = true;
    static bool hasPao_Daisushi = true;
    static bool hasPao_Daiminkan = false;
    static bool hasDoubleYakuman = true;


}