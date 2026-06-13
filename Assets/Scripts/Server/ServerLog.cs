using System;
using System.Collections.Generic;
using System.Linq;
using Networking.Protocol;
using UnityEngine;

public static class ServerLog
{
    public static void Room(string message)
    {
        Debug.Log($"[房间] {message}");
    }

    public static void Mjai(string message)
    {
        Debug.Log($"[牌局] {message}");
    }

    public static void Warn(string category, string message)
    {
        Debug.LogWarning($"[{category}] {message}");
    }

    public static void Error(string category, string message)
    {
        Debug.LogError($"[{category}] {message}");
    }

    public static string Players(IEnumerable<string> players)
    {
        if (players == null)
        {
            return "-";
        }

        var list = players.Where(player => !string.IsNullOrEmpty(player)).ToList();
        return list.Count == 0 ? "-" : string.Join(",", list);
    }

    public static string EventTypes(IEnumerable<MjaiEvent> events)
    {
        if (events == null)
        {
            return "-";
        }

        var types = events
            .Where(ev => ev != null)
            .Select(ev => ev.Type)
            .ToList();
        return types.Count == 0 ? "-" : string.Join(",", types);
    }

    public static string Seats(IReadOnlyDictionary<string, int> seats)
    {
        if (seats == null || seats.Count == 0)
        {
            return "-";
        }

        return string.Join(",", seats
            .OrderBy(kvp => kvp.Value)
            .Select(kvp => $"{kvp.Key}:{kvp.Value}"));
    }

    public static string ExceptionSummary(Exception ex)
    {
        return ex == null ? "未知异常" : $"{ex.GetType().Name}: {ex.Message}";
    }
}
