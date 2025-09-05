using System.Collections;
using Unity.Collections;
using System.Collections.Generic;
using UnityEngine;
using Networking.Protocol;

public class ClientGameStatus : MonoBehaviour
{

    OnlinePlayer me;    // 单纯记录登录信息
    OnlinePlayer[] friendsOnline; // 其他玩家信息

    PlayerRecord meRecord; // Record是玩家信息和所有历史记录。

    PlayerProfile meProfile; // Profile是从历史记录中计算出来的一位率、铳率等数据。

    ClientGameState clientState;
    private PlayerState player;

}