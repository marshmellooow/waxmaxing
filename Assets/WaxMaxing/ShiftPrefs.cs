using System.Collections.Generic;
using UnityEngine;

namespace WaxMaxing
{
    // Test profiles already use a separate save directory. Preferences live in
    // the Windows registry instead, so redirect them explicitly for these runs.
    // A real player keeps the original keys, including all pre-update bindings.
    internal static class ShiftPrefs
    {
        static Dictionary<string,object> scratch;
        public static void Begin(bool temporary)
        {
            scratch=temporary?new Dictionary<string,object>():null;
        }
        public static bool HasKey(string key) =>
            scratch==null?PlayerPrefs.HasKey(key):scratch.ContainsKey(key);
        public static int GetInt(string key,int fallback=0) =>
            scratch==null?PlayerPrefs.GetInt(key,fallback):
            scratch.TryGetValue(key,out var v) && v is int i?i:fallback;
        public static float GetFloat(string key,float fallback=0) =>
            scratch==null?PlayerPrefs.GetFloat(key,fallback):
            scratch.TryGetValue(key,out var v) && v is float f?f:fallback;
        public static void SetFloat(string key,float value)
        {
            if(scratch!=null) scratch[key]=value;
            else PlayerPrefs.SetFloat(key,value);
        }
        public static void SetInt(string key,int value)
        {
            if(scratch!=null) scratch[key]=value;
            else PlayerPrefs.SetInt(key,value);
        }
        public static void DeleteKey(string key)
        {
            if(scratch!=null) scratch.Remove(key);
            else PlayerPrefs.DeleteKey(key);
        }
        public static void Save()
        {
            if(scratch==null) PlayerPrefs.Save();
        }
    }
}
