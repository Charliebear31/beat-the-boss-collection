using System.IO;

namespace LWF;

public class Matrix
{
	public float scaleX;

	public float scaleY;

	public float skew0;

	public float skew1;

	public float translateX;

	public float translateY;

	public Matrix(BinaryReader br)
	{
		scaleX = br.ReadSingle();
		scaleY = br.ReadSingle();
		skew0 = br.ReadSingle();
		skew1 = br.ReadSingle();
		translateX = br.ReadSingle();
		translateY = br.ReadSingle();
	}

	public Matrix()
	{
		Clear();
	}

	public Matrix(Matrix m)
	{
		Set(m);
	}

	public Matrix(float scX, float scY, float sk0, float sk1, float tX, float tY)
	{
		scaleX = scX;
		scaleY = scY;
		skew0 = sk0;
		skew1 = sk1;
		translateX = tX;
		translateY = tY;
	}

	public void Clear()
	{
		scaleX = 1f;
		scaleY = 1f;
		skew0 = 0f;
		skew1 = 0f;
		translateX = 0f;
		translateY = 0f;
	}

	public Matrix Set(Matrix m)
	{
		scaleX = m.scaleX;
		scaleY = m.scaleY;
		skew0 = m.skew0;
		skew1 = m.skew1;
		translateX = m.translateX;
		translateY = m.translateY;
		return this;
	}

	public bool SetWithComparing(Matrix m)
	{
		if (m == null)
		{
			return false;
		}
		float num = m.scaleX;
		float num2 = m.scaleY;
		float num3 = m.skew0;
		float num4 = m.skew1;
		float num5 = m.translateX;
		float num6 = m.translateY;
		bool result = false;
		if (scaleX != num)
		{
			scaleX = num;
			result = true;
		}
		if (scaleY != num2)
		{
			scaleY = num2;
			result = true;
		}
		if (skew0 != num3)
		{
			skew0 = num3;
			result = true;
		}
		if (skew1 != num4)
		{
			skew1 = num4;
			result = true;
		}
		if (translateX != num5)
		{
			translateX = num5;
			result = true;
		}
		if (translateY != num6)
		{
			translateY = num6;
			result = true;
		}
		return result;
	}
}
