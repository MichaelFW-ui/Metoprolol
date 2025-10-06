using System;

public struct AgariYakuAndDoraResultCompressed
{
    public YakuResultCompressed Base;
    public byte Dora;
    public byte AkaDora;
    public byte UraDora;
    public short Han;
    public short Fu;
    public uint DefinitionHash;

    public AgariYakuAndDoraResult Decompress()
    {
        if (DefinitionHash != AgariYakuAndDoraResult.DefinitionHash)
            throw new InvalidOperationException("AgariYakuAndDoraResult 定义与压缩数据不匹配，请同步客户端与服务端的役种表。");

        var baseResult = Base.Decompress();
        var result = new AgariYakuAndDoraResult();
        result.ImportFromBase(baseResult);
        result.Dora = Dora;
        result.AkaDora = AkaDora;
        result.UraDora = UraDora;
        result.Han = Han;
        result.Fu = Fu;
        return result;
    }

    public static AgariYakuAndDoraResultCompressed Compress(AgariYakuAndDoraResult source)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        return source.Compress();
    }
}
