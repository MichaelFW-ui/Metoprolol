using System.Collections.Generic;
public class KawaItem
{
    public ChiPon chiPon; // nullable
    public List<Tile> kan = new List<Tile>();
    public Sutehai sutehai;

    public override string ToString()
    {
        string result = "";
        if (kan.Count > 0)
        {
            result += "{" + string.Join("", kan) + "}";
        }
        if (chiPon != null)
        {
            result += chiPon.ToString();
        }
        result += sutehai.ToString();
        return result;
    }
}
