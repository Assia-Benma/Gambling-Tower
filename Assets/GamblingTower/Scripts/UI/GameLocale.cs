using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

public static class GameLocale
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern string TowerBrowserLocale();
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("kernel32.dll")] static extern ushort GetUserDefaultUILanguage();
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetUserDefaultLocaleName(System.Text.StringBuilder buffer,int capacity);
#endif
    static readonly Dictionary<string,string> English=new();
    public static bool French {get;}
    public static CultureInfo Region {get;}
    public static string HiddenMoney {get;}

    static GameLocale()
    {
        French=Application.systemLanguage==SystemLanguage.French;
        string region=CultureInfo.CurrentCulture.Name;
#if UNITY_WEBGL && !UNITY_EDITOR
        region=TowerBrowserLocale();
        French=region.Split('-')[0].Equals("fr",StringComparison.OrdinalIgnoreCase);
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        French=(GetUserDefaultUILanguage() & 0x3ff)==0x0c;
        var name=new System.Text.StringBuilder(85);
        if(GetUserDefaultLocaleName(name,name.Capacity)>0)region=name.ToString();
#endif
        Region=ResolveRegion(region,French);
        HiddenMoney=Money(1).Replace("1","???");
        var catalog=Resources.Load<TextAsset>("Tour/English");
        foreach(var row in catalog.text.Split('\n'))
        {
            int tab=row.IndexOf('\t');
            if(tab>0)English.Add(row.Substring(0,tab),row.Substring(tab+1).TrimEnd('\r'));
        }
        Debug.Log($"Tower locale {(French?"fr":"en")} / {Region.Name} / {Money(500)}");
    }

    public static CultureInfo ResolveRegion(string name,bool french)
    {
        if(!string.IsNullOrEmpty(name))
        {
            try
            {
                var culture=CultureInfo.CreateSpecificCulture(name);
                if(culture.NumberFormat.CurrencySymbol!="¤") return culture;
            }
            catch(ArgumentException) { }
        }
        return new CultureInfo(french?"fr-FR":"en-US");
    }

    public static string Money(int value)=>value.ToString("C0",Region);
    public static string L(string text)
    {
        if(text=="$")return Region.NumberFormat.CurrencySymbol;
        return !French && text!=null && English.TryGetValue(text,out var translated)?translated:text;
    }
}
