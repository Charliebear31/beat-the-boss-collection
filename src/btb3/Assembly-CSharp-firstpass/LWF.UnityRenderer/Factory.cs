using System;
using UnityEngine;

namespace LWF.UnityRenderer;

public class Factory : IRendererFactory
{
	public GameObject gameObject;

	public Camera camera;

	public string texturePrefix;

	public string fontPrefix;

	public float zOffset;

	public float zRate;

	public int renderQueueOffset;

	public Func<string, Texture2D> textureLoader;

	public Action<Texture2D> textureUnloader;

	private Matrix4x4 matrix;

	protected Factory(GameObject gObj, float zOff, float zR, int rQOff, Camera cam, string texturePrfx = "", string fontPrfx = "", Func<string, Texture2D> textureLdr = null, Action<Texture2D> textureUnldr = null)
	{
		gameObject = gObj;
		zOffset = zOff;
		zRate = zR;
		renderQueueOffset = rQOff;
		camera = cam;
		texturePrefix = texturePrfx;
		fontPrefix = fontPrfx;
		textureLoader = textureLdr;
		textureUnloader = textureUnldr;
		matrix = Matrix4x4.identity;
	}

	public virtual void Init(LWF lwf)
	{
		lwf.scaleByStage = (float)Screen.height / lwf.height;
	}

	public virtual void BeginRender(LWF lwf)
	{
	}

	public virtual void EndRender(LWF lwf)
	{
	}

	public virtual void Destruct()
	{
	}

	public virtual Renderer ConstructBitmap(LWF lwf, int objectId, Bitmap bitmap)
	{
		return null;
	}

	public virtual Renderer ConstructBitmapEx(LWF lwf, int objectId, BitmapEx bitmapEx)
	{
		return null;
	}

	public virtual TextRenderer ConstructText(LWF lwf, int objectId, Text text)
	{
		return null;
	}

	public virtual Renderer ConstructParticle(LWF lwf, int objectId, Particle particle)
	{
		return null;
	}

	public static void ConvertMatrix(ref Matrix4x4 m, Matrix lm, float scale, float z, float zO, float zR, float height)
	{
		m.m00 = lm.scaleX * scale;
		m.m01 = (0f - lm.skew0) * scale;
		m.m02 = 0f;
		m.m03 = lm.skew0 * scale * height + lm.translateX;
		m.m10 = (0f - lm.skew1) * scale;
		m.m11 = lm.scaleY * scale;
		m.m12 = 0f;
		m.m13 = (0f - lm.scaleY) * scale * height + (0f - lm.translateY);
		m.m20 = 0f;
		m.m21 = 0f;
		m.m22 = 1f;
		m.m23 = zO + z * zR;
		m.m30 = 0f;
		m.m31 = 0f;
		m.m32 = 0f;
		m.m33 = 1f;
	}

	public void ConvertMatrix(ref Matrix4x4 m, Matrix lm, float scale = 1f, float z = 0f, float height = 0f)
	{
		ConvertMatrix(ref m, lm, scale, z, zOffset, zRate, height);
	}

	public static void MultiplyMatrix(ref Matrix4x4 m, Matrix4x4 l, Matrix4x4 r)
	{
		m.m00 = l.m00 * r.m00 + l.m01 * r.m10;
		m.m01 = l.m00 * r.m01 + l.m01 * r.m11;
		m.m02 = l.m02;
		m.m03 = l.m00 * r.m03 + l.m01 * r.m13 + l.m02 * r.m23 + l.m03;
		m.m10 = l.m10 * r.m00 + l.m11 * r.m10;
		m.m11 = l.m10 * r.m01 + l.m11 * r.m11;
		m.m12 = l.m12;
		m.m13 = l.m10 * r.m03 + l.m11 * r.m13 + l.m12 * r.m23 + l.m13;
		m.m20 = l.m20 * r.m00 + l.m21 * r.m10;
		m.m21 = l.m20 * r.m01 + l.m21 * r.m11;
		m.m22 = l.m22;
		m.m23 = l.m20 * r.m03 + l.m21 * r.m13 + l.m22 * r.m23 + l.m23;
		m.m30 = l.m30 * r.m00 + l.m31 * r.m10;
		m.m31 = l.m30 * r.m01 + l.m31 * r.m11;
		m.m32 = l.m32;
		m.m33 = l.m30 * r.m03 + l.m31 * r.m13 + l.m32 * r.m23 + l.m33;
	}

	public void ConvertColorTransform(ref UnityEngine.Color mc, ColorTransform c)
	{
		mc.r = c.multi.red;
		mc.g = c.multi.green;
		mc.b = c.multi.blue;
		mc.a = c.multi.alpha;
	}

	public UnityEngine.Color ConvertColor(Color c)
	{
		return new UnityEngine.Color(c.red, c.green, c.blue, c.alpha);
	}

	public UnityEngine.Color ConvertColor(Color c, ColorTransform t)
	{
		Color color = new Color();
		Utility.CalcColor(color, c, t);
		return new UnityEngine.Color(color.red, color.green, color.blue, color.alpha);
	}

	public Vector3 WorldToLWFPoint(LWF lwf, Vector3 p)
	{
		Matrix4x4 worldToLocalMatrix = gameObject.transform.worldToLocalMatrix;
		Matrix matrix = lwf.rootMovie.matrix;
		this.matrix.m00 = matrix.scaleX;
		this.matrix.m01 = matrix.skew0;
		this.matrix.m03 = matrix.translateX;
		this.matrix.m10 = matrix.skew1;
		this.matrix.m11 = matrix.scaleY;
		this.matrix.m13 = matrix.translateY;
		return this.matrix.inverse.MultiplyPoint(worldToLocalMatrix.MultiplyPoint(p));
	}
}
