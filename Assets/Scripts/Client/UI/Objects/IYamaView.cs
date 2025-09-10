using System.Collections.Generic;
using UnityEngine;

public interface IYamaView
{
    void SimulateDiceAt(int num);

    void SetDoraIndicator(int idx, Tile tile);

    void DrawFromRinnshan();

    void DrawNormal();


}
