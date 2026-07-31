using System;
using System.Collections.Generic;

public static class EventBus
{
    private static readonly Dictionary<GameEvent, List<Action<object>>> listeners = new();

    public static void Subscribe(GameEvent evt, Action<object> callback)
    {
        if (!listeners.ContainsKey(evt))
            listeners[evt] = new List<Action<object>>();
        listeners[evt].Add(callback);
    }

    public static void Unsubscribe(GameEvent evt, Action<object> callback)
    {
        if (listeners.TryGetValue(evt, out var list))
            list.Remove(callback);
    }

    public static void Emit(GameEvent evt, object data = null)
    {
        if (!listeners.TryGetValue(evt, out var list))
            return;

        foreach (var cb in list)
            cb(data);
    }

    public static void Clear() => listeners.Clear();
}
