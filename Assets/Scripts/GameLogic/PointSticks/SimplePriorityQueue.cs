using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 简易优先队列，适合小规模搜索（A* / BFS）
/// 内部用 List，每次 Enqueue 后排序
/// </summary>
public class SimplePriorityQueue<T>
{
    private readonly List<(T item, (int, int) priority)> _items = new();

    public int Count => _items.Count;

    public void Enqueue(T item, (int, int) priority)
    {
        _items.Add((item, priority));
        _items.Sort((a, b) =>
        {
            int c = a.priority.Item1.CompareTo(b.priority.Item1);
            return c != 0 ? c : a.priority.Item2.CompareTo(b.priority.Item2);
        });
    }

    public T Dequeue()
    {
        var it = _items[0];
        _items.RemoveAt(0);
        return it.item;
    }
}
