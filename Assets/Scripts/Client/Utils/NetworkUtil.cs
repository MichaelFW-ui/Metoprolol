using System.Net;
using System.Net.Sockets;

public static class NetworkUtil
{
    public static string GetLocalIPAddress()
    {
        string localIP = "0.0.0.0";
        foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
                return ip.ToString();
        }
        return localIP;
    }
}
