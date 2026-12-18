using System;

namespace LWF;

public class Utility
{
	public static void CalcMatrixToPoint(out float dx, out float dy, float sx, float sy, Matrix m)
	{
		dx = m.scaleX * sx + m.skew0 * sy + m.translateX;
		dy = m.skew1 * sx + m.scaleY * sy + m.translateY;
	}

	public static bool GetMatrixDeterminant(Matrix matrix)
	{
		return matrix.scaleX * matrix.scaleY - matrix.skew0 * matrix.skew1 < 0f;
	}

	public static void SyncMatrix(Movie movie)
	{
		int matrixId = movie.matrixId;
		float num = 1f;
		float num2 = 1f;
		float r = 0f;
		Matrix matrix;
		if ((matrixId & int.MinValue) == 0)
		{
			Translate translate = movie.lwf.data.translates[matrixId];
			matrix = new Matrix(num, num2, 0f, 0f, translate.translateX, translate.translateY);
		}
		else
		{
			matrixId &= 0x7FFFFFFF;
			matrix = movie.lwf.data.matrices[matrixId];
			bool matrixDeterminant = GetMatrixDeterminant(matrix);
			num = (float)Math.Sqrt(matrix.scaleX * matrix.scaleX + matrix.skew1 * matrix.skew1);
			if (matrixDeterminant)
			{
				num = 0f - num;
			}
			num2 = (float)Math.Sqrt(matrix.scaleY * matrix.scaleY + matrix.skew0 * matrix.skew0);
			r = ((!matrixDeterminant) ? ((float)Math.Atan2(matrix.skew1, matrix.scaleX)) : ((float)Math.Atan2(matrix.skew1, 0f - matrix.scaleX)));
			r = r / (float)Math.PI * 180f;
		}
		movie.SetMatrix(matrix, num, num2, r);
	}

	public static float GetX(Movie movie)
	{
		int matrixId = movie.matrixId;
		if ((matrixId & int.MinValue) == 0)
		{
			Translate translate = movie.lwf.data.translates[matrixId];
			return translate.translateX;
		}
		matrixId &= 0x7FFFFFFF;
		Matrix matrix = movie.lwf.data.matrices[matrixId];
		return matrix.translateX;
	}

	public static float GetY(Movie movie)
	{
		int matrixId = movie.matrixId;
		if ((matrixId & int.MinValue) == 0)
		{
			Translate translate = movie.lwf.data.translates[matrixId];
			return translate.translateY;
		}
		matrixId &= 0x7FFFFFFF;
		Matrix matrix = movie.lwf.data.matrices[matrixId];
		return matrix.translateY;
	}

	public static float GetScaleX(Movie movie)
	{
		int matrixId = movie.matrixId;
		if ((matrixId & int.MinValue) == 0)
		{
			return 1f;
		}
		matrixId &= 0x7FFFFFFF;
		Matrix matrix = movie.lwf.data.matrices[matrixId];
		bool matrixDeterminant = GetMatrixDeterminant(matrix);
		float num = (float)Math.Sqrt(matrix.scaleX * matrix.scaleX + matrix.skew1 * matrix.skew1);
		if (matrixDeterminant)
		{
			num = 0f - num;
		}
		return num;
	}

	public static float GetScaleY(Movie movie)
	{
		int matrixId = movie.matrixId;
		if ((matrixId & int.MinValue) == 0)
		{
			return 1f;
		}
		matrixId &= 0x7FFFFFFF;
		Matrix matrix = movie.lwf.data.matrices[matrixId];
		return (float)Math.Sqrt(matrix.scaleY * matrix.scaleY + matrix.skew0 * matrix.skew0);
	}

	public static float GetRotation(Movie movie)
	{
		int matrixId = movie.matrixId;
		if ((matrixId & int.MinValue) == 0)
		{
			return 0f;
		}
		matrixId &= 0x7FFFFFFF;
		Matrix matrix = movie.lwf.data.matrices[matrixId];
		float num = ((!GetMatrixDeterminant(matrix)) ? ((float)Math.Atan2(matrix.skew1, matrix.scaleX)) : ((float)Math.Atan2(matrix.skew1, 0f - matrix.scaleX)));
		return num / (float)Math.PI * 180f;
	}

	public static void SyncColorTransform(Movie movie)
	{
		int colorTransformId = movie.colorTransformId;
		ColorTransform colorTransform;
		if ((colorTransformId & int.MinValue) == 0)
		{
			AlphaTransform alphaTransform = movie.lwf.data.alphaTransforms[colorTransformId];
			colorTransform = new ColorTransform(1f, 1f, 1f, alphaTransform.alpha);
		}
		else
		{
			colorTransformId &= 0x7FFFFFFF;
			colorTransform = movie.lwf.data.colorTransforms[colorTransformId];
		}
		movie.SetColorTransform(colorTransform);
	}

	public static float GetAlpha(Movie movie)
	{
		int colorTransformId = movie.colorTransformId;
		if ((colorTransformId & int.MinValue) == 0)
		{
			AlphaTransform alphaTransform = movie.lwf.data.alphaTransforms[colorTransformId];
			return alphaTransform.alpha;
		}
		colorTransformId &= 0x7FFFFFFF;
		ColorTransform colorTransform = movie.lwf.data.colorTransforms[colorTransformId];
		return colorTransform.multi.alpha;
	}

	public static float GetRed(Movie movie)
	{
		int colorTransformId = movie.colorTransformId;
		if ((colorTransformId & int.MinValue) == 0)
		{
			return 1f;
		}
		colorTransformId &= 0x7FFFFFFF;
		ColorTransform colorTransform = movie.lwf.data.colorTransforms[colorTransformId];
		return colorTransform.multi.red;
	}

	public static float GetGreen(Movie movie)
	{
		int colorTransformId = movie.colorTransformId;
		if ((colorTransformId & int.MinValue) == 0)
		{
			return 1f;
		}
		colorTransformId &= 0x7FFFFFFF;
		ColorTransform colorTransform = movie.lwf.data.colorTransforms[colorTransformId];
		return colorTransform.multi.green;
	}

	public static float GetBlue(Movie movie)
	{
		int colorTransformId = movie.colorTransformId;
		if ((colorTransformId & int.MinValue) == 0)
		{
			return 1f;
		}
		colorTransformId &= 0x7FFFFFFF;
		ColorTransform colorTransform = movie.lwf.data.colorTransforms[colorTransformId];
		return colorTransform.multi.blue;
	}

	public static Matrix CalcMatrix(LWF lwf, Matrix dst, Matrix src0, int src1Id)
	{
		if (src1Id == 0)
		{
			dst.Set(src0);
		}
		else if ((src1Id & int.MinValue) == 0)
		{
			Translate translate = lwf.data.translates[src1Id];
			dst.scaleX = src0.scaleX;
			dst.skew0 = src0.skew0;
			dst.translateX = src0.scaleX * translate.translateX + src0.skew0 * translate.translateY + src0.translateX;
			dst.skew1 = src0.skew1;
			dst.scaleY = src0.scaleY;
			dst.translateY = src0.skew1 * translate.translateX + src0.scaleY * translate.translateY + src0.translateY;
		}
		else
		{
			int num = src1Id & 0x7FFFFFFF;
			Matrix src = lwf.data.matrices[num];
			CalcMatrix(dst, src0, src);
		}
		return dst;
	}

	public static Matrix CalcMatrix(Matrix dst, Matrix src0, Matrix src1)
	{
		dst.scaleX = src0.scaleX * src1.scaleX + src0.skew0 * src1.skew1;
		dst.skew0 = src0.scaleX * src1.skew0 + src0.skew0 * src1.scaleY;
		dst.translateX = src0.scaleX * src1.translateX + src0.skew0 * src1.translateY + src0.translateX;
		dst.skew1 = src0.skew1 * src1.scaleX + src0.scaleY * src1.skew1;
		dst.scaleY = src0.skew1 * src1.skew0 + src0.scaleY * src1.scaleY;
		dst.translateY = src0.skew1 * src1.translateX + src0.scaleY * src1.translateY + src0.translateY;
		return dst;
	}

	public static void FitForHeight(LWF lwf, float stageHeight)
	{
		float num = stageHeight / lwf.height;
		float x = (0f - lwf.width) / 2f * num;
		float y = (0f - lwf.height) / 2f * num;
		lwf.property.Scale(num, num);
		lwf.property.Move(x, y);
	}

	public static void FitForWidth(LWF lwf, float stageWidth)
	{
		float num = stageWidth / lwf.width;
		float x = (0f - lwf.width) / 2f * num;
		float y = (0f - lwf.height) / 2f * num;
		lwf.property.Scale(num, num);
		lwf.property.Move(x, y);
	}

	public static void ScaleForHeight(LWF lwf, float stageHeight)
	{
		float num = stageHeight / lwf.height;
		lwf.property.Scale(num, num);
	}

	public static void ScaleForWidth(LWF lwf, float stageWidth)
	{
		float num = stageWidth / lwf.width;
		lwf.property.Scale(num, num);
	}

	public static Matrix CopyMatrix(Matrix dst, Matrix src)
	{
		if (src == null)
		{
			dst.Clear();
		}
		else
		{
			dst.Set(src);
		}
		return dst;
	}

	public static void InvertMatrix(Matrix dst, Matrix src)
	{
		float num = src.scaleX * src.scaleY - src.skew0 * src.skew1;
		if (num != 0f)
		{
			dst.scaleX = src.scaleY / num;
			dst.skew0 = (0f - src.skew0) / num;
			dst.translateX = (src.skew0 * src.translateY - src.translateX * src.scaleY) / num;
			dst.skew1 = (0f - src.skew1) / num;
			dst.scaleY = src.scaleX / num;
			dst.translateY = (src.translateX * src.skew1 - src.scaleX * src.translateY) / num;
		}
		else
		{
			dst.Clear();
		}
	}

	public static ColorTransform CalcColorTransform(LWF lwf, ColorTransform dst, ColorTransform src0, int src1Id)
	{
		if (src1Id == 0)
		{
			dst.Set(src0);
		}
		else if ((src1Id & int.MinValue) == 0)
		{
			AlphaTransform alphaTransform = lwf.data.alphaTransforms[src1Id];
			dst.multi.red = src0.multi.red;
			dst.multi.green = src0.multi.green;
			dst.multi.blue = src0.multi.blue;
			dst.multi.alpha = src0.multi.alpha * alphaTransform.alpha;
		}
		else
		{
			int num = src1Id & 0x7FFFFFFF;
			ColorTransform src = lwf.data.colorTransforms[num];
			CalcColorTransform(dst, src0, src);
		}
		return dst;
	}

	public static ColorTransform CalcColorTransform(ColorTransform dst, ColorTransform src0, ColorTransform src1)
	{
		dst.multi.red = src0.multi.red * src1.multi.red;
		dst.multi.green = src0.multi.green * src1.multi.green;
		dst.multi.blue = src0.multi.blue * src1.multi.blue;
		dst.multi.alpha = src0.multi.alpha * src1.multi.alpha;
		return dst;
	}

	public static ColorTransform CopyColorTransform(ColorTransform dst, ColorTransform src)
	{
		if (src == null)
		{
			dst.Clear();
		}
		else
		{
			dst.Set(src);
		}
		return dst;
	}

	public static void CalcColor(Color dst, Color c, ColorTransform t)
	{
		dst.red = c.red * t.multi.red;
		dst.green = c.green * t.multi.green;
		dst.blue = c.blue * t.multi.blue;
		dst.alpha = c.alpha * t.multi.alpha;
	}
}
