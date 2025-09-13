namespace Networking.Protocol
{
    public enum ToggleType
    {
        Li,
        Hu,
        Ming,
        Qie
    }

    public sealed class ToggleDto
    {
        public ToggleType Type { get; set; }
        public bool On { get; set; }
    }

    public sealed class EmptyReq
    {
    }
}
