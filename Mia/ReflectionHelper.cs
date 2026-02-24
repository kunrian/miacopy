using System;
using System.Reflection;
using HarmonyLib;
using Verse;
namespace Mia
{
    public static class ReflectionHelper
    {
        public static FieldInfo GetField(Type type, string fieldName, bool logError = true)
        {
            FieldInfo field = AccessTools.Field(type, fieldName);
            if (field == null && logError)
            {
                Log.Error($"[Mia] Failed to find field '{fieldName}' in type '{type.FullName}'. This might be due to a RimWorld update.");
            }
            return field;
        }
        public static MethodInfo GetMethod(Type type, string methodName, Type[] parameters = null, bool logError = true)
        {
            MethodInfo method = AccessTools.Method(type, methodName, parameters);
            if (method == null && logError)
            {
                string paramString = parameters != null ? string.Join(", ", (object[])parameters) : "any";
                Log.Error($"[Mia] Failed to find method '{methodName}' with params ({paramString}) in type '{type.FullName}'. This might be due to a RimWorld update.");
            }
            return method;
        }
        public static Type GetTypeByName(string typeName, bool logError = true)
        {
            Type type = AccessTools.TypeByName(typeName);
            if (type == null && logError)
            {
                Log.Error($"[Mia] Failed to find type '{typeName}'. This might be due to a missing DLC or a RimWorld update.");
            }
            return type;
        }
        public static void SetFieldValue(object obj, string fieldName, object value)
        {
            if (obj == null) return;
            FieldInfo field = GetField(obj.GetType(), fieldName);
            if (field != null)
            {
                field.SetValue(obj, value);
            }
        }
        public static T GetFieldValue<T>(object obj, string fieldName)
        {
            if (obj == null) return default;
            FieldInfo field = GetField(obj.GetType(), fieldName);
            if (field != null)
            {
                return (T)field.GetValue(obj);
            }
            return default;
        }
    }
}
