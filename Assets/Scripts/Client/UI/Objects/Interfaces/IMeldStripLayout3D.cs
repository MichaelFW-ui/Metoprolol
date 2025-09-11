using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public interface IMeldStripLayout3D
{
    void ClearAll();
    MeldView3D AddFuuro(FuuroType type, string fuuro);

    bool AddKan(string tile);
}