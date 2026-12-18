using System;
using UnityEngine;

public static class Catenary
{
	private static float minimumA = 1.5f;

	private static float maximumA = 3f;

	public static Vector2[] CalculateCatenaryCurve(Vector2 start, Vector2 end, float length, int precision)
	{
		Vector2[] array = new Vector2[precision];
		float num = Mathf.Abs(start.x - end.x) / (float)precision;
		float num2 = (start - end).magnitude / length * (maximumA - minimumA) + minimumA;
		ref Vector2 reference = ref array[0];
		reference = new Vector2(0f, num2);
		for (int i = 1; i < precision; i++)
		{
			float num3 = num * (float)i;
			ref Vector2 reference2 = ref array[i];
			reference2 = new Vector2(num3, num2 * (float)Math.Cosh(num3 / num2));
		}
		return null;
	}
}
