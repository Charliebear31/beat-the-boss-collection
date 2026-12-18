using System.Collections;
using System.Collections.Generic;

public static class MiniJsonExtensions
{
	public static string toJson(this Hashtable obj)
	{
		return MiniJSONOld.jsonEncode(obj);
	}

	public static string toJson(this Dictionary<string, string> obj)
	{
		return MiniJSONOld.jsonEncode(obj);
	}

	public static ArrayList arrayListFromJson(this string json)
	{
		return MiniJSONOld.jsonDecode(json) as ArrayList;
	}

	public static Hashtable hashtableFromJson(this string json)
	{
		return MiniJSONOld.jsonDecode(json) as Hashtable;
	}
}
