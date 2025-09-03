
public class PlayerProfile
{
    public string PlayerId { get; private set; }
    public string Nickname { get; private set; }
    public string AvatarUrl { get; private set; }


    public double FirstRate { get; private set; }
    public double SecondRate { get; private set; }
    public double ThirdRate { get; private set; }
    public double ForthRate { get; private set; }

    public PlayerProfile(PlayerRecord record)
    {
        //TODO create from record。
    }
}