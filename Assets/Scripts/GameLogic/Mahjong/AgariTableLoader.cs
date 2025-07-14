using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;

public static class AgariTableLoader
{
    private const int AGARI_TABLE_SIZE = 9362;

    private static readonly Lazy<Dictionary<uint, List<Div>>> _agariTable = new(() =>
    {
        TextAsset bin = Resources.Load<TextAsset>("agari"); // 不要加后缀
        if (bin == null)
            throw new FileNotFoundException("找不到 Resources/agari.bytes");

        var table = new Dictionary<uint, List<Div>>();
        LoadFromBytes(bin.bytes, table);
        return table;
    });

    public static Dictionary<uint, List<Div>> AgariTable => _agariTable.Value;

    private static void LoadFromBytes(byte[] bytes, Dictionary<uint, List<Div>> table)
    {
        using var ms = new MemoryStream(bytes);
        using var gz = new GZipStream(ms, CompressionMode.Decompress);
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

#if UNITY_EDITOR
        if (UnityEditor.EditorApplication.isPlaying)
        {
            var keys = table.Keys.ToList();
            keys.Sort();
            if (keys.Distinct().Count() != keys.Count)
                throw new InvalidDataException("Agari table contains duplicate keys");

            try { reader.ReadByte(); }
            catch (EndOfStreamException) { return; }
            throw new InvalidDataException("Extra data found in agari table");
        }
#endif
    }

    public static void EnsureInit()
    {
        _ = AgariTable;
        if (AgariTable.Count != AGARI_TABLE_SIZE)
            throw new InvalidDataException("Agari table not loaded correctly");
    }
}
