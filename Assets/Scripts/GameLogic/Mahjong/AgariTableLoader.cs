
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
public static class AgariTableLoader
{
    private static readonly Lazy<Dictionary<uint, List<Div>>> _agariTable = new(() =>
    {
        var table = new Dictionary<uint, List<Div>>();
        Load("Assets/Data/agari.bin.gz", table);
        return table;
    });
    
    public static Dictionary<uint, List<Div>> AgariTable => _agariTable.Value;
    private const int AGARI_TABLE_SIZE = 9362;

    public static void Load(string gzFilePath, Dictionary<uint, List<Div>> table)
    {
        using var fs = new FileStream(gzFilePath, FileMode.Open);
        using var gz = new GZipStream(fs, CompressionMode.Decompress);
        using var reader = new BinaryReader(gz);

        for (int i = 0; i < AGARI_TABLE_SIZE; i++)
        {
            uint key = reader.ReadUInt32();
            byte size = reader.ReadByte();
            var list = new List<Div>(size);
            for (int j = 0; j < size; j++)
                list.Add(Div.FromUInt32(reader.ReadUInt32()));
            table[key] = list;
        }

        // 测试模式下验证数据完整性
        if (System.Diagnostics.Debugger.IsAttached)
        {
            // 确保没有重复的key
            var keys = table.Keys.ToList();
            keys.Sort();
            var distinctKeys = keys.Distinct().ToList();
            if (distinctKeys.Count != keys.Count)
                throw new InvalidDataException("Agari table contains duplicate keys");

            // 确保没有剩余数据
            try { reader.ReadByte(); }
            catch (EndOfStreamException) { return; }
            throw new InvalidDataException("Extra data found in agari table");
        }
    }
    
    public static void EnsureInit()
    {
        _ = AgariTable; // 触发初始化
        if (AgariTable.Count != AGARI_TABLE_SIZE)
            throw new InvalidDataException("Agari table not loaded correctly");
    }
}