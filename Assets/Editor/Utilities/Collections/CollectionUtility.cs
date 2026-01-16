using System.Collections.Generic;
using Soulpace.Dialogues.Data;

namespace Soulpace.Dialogues.Editor.Utilities.Collections
{
    public static class CollectionUtility
    {
	    public static void AddItem<K, V>(this SerializableDictionary<K, List<V>> serializedDictionary, K key, V value)
	    {
		    if (serializedDictionary.ContainsKey(key))
		    {
			    serializedDictionary[key].Add(value);

			    return;
		    }
		    
		    serializedDictionary.Add(key, new List<V>() { value });
	    }
    }
}
