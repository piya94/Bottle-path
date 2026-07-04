using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class EventBus
{
    // Use object to store a list of any Action type.

    private static Dictionary<Type, List<object>> _subscribers = new Dictionary<Type, List<object>>();


    public static void Subscribe<T>(Action<T> callback)
    {
        
        Type eventType = typeof(T);

        
        if (!_subscribers.ContainsKey(eventType))

        {
            
            _subscribers[eventType] = new List<object>();

        }
        
        _subscribers[eventType].Add(callback);

    }

    
    public static void Unsubscribe<T>(Action<T> callback)
    {
        
        Type eventType = typeof(T);


        if (_subscribers.ContainsKey(eventType))
        {
            
            _subscribers[eventType].Remove(callback);

        }
    }

    
    public static void Publish<T>(T e)

    {
        
        Type eventType = typeof(T);


        if (_subscribers.ContainsKey(eventType))
        {            
            // Cast and invoke each callback.

            
            foreach (var subscriber in _subscribers[eventType])
            {
                
                (subscriber as Action<T>)?.Invoke(e);

            }
        }
    }
}
