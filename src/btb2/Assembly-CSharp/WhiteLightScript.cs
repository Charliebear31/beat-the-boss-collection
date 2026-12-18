using UnityEngine;

public class WhiteLightScript : MonoBehaviour
{
	private Camera fpsCamera;

	protected Material mat;

	protected Color color;

	protected float alpha;

	private float desiredAlpha;

	private float startingAlpha;

	private float startAnimTime = -1f;

	private float animTime;

	private Color TimesColor = Color.white;

	protected Transform theTransform;

	private float startZ = -2f;

	private void Start()
	{
		theTransform = base.transform;
		fpsCamera = PlayScene.instance.FPSCamera;
		base.transform.parent = PlayScene.instance.mainCamera.transform;
		mat = base.renderer.material;
		color = mat.color;
		doAlpha(alpha);
	}

	private float clampAlpha(float ialpha)
	{
		if (ialpha < 0f)
		{
			return 0f;
		}
		if (ialpha > 1f)
		{
			return 1f;
		}
		return ialpha;
	}

	public void SetPositionFront()
	{
		startZ = -2f;
	}

	public void SetPositionBack()
	{
		startZ = -0.475f;
	}

	public void SetAlpha(float ialpha)
	{
		SetAlpha(ialpha, Color.white);
	}

	public void SetAlpha(float ialpha, float ianimTime)
	{
		SetAlpha(ialpha, ianimTime, Color.white);
	}

	public void SetAlpha(float ialpha, float ianimTime, float idelay)
	{
		SetAlpha(ialpha, ianimTime, idelay, Color.white);
	}

	public void SetAlpha(float ialpha, Color iColor)
	{
		if (PlayScene.instance.GetCurrentStageID() != StageID.Spaceship)
		{
			TimesColor = iColor;
			ialpha = clampAlpha(ialpha);
			startingAlpha = alpha;
			alpha = ialpha;
			doAlpha(alpha);
			if (alpha > 0f && !fpsCamera.enabled)
			{
				fpsCamera.enabled = true;
			}
		}
	}

	public void SetAlpha(float ialpha, float ianimTime, Color iColor)
	{
		if (PlayScene.instance.GetCurrentStageID() != StageID.Spaceship)
		{
			TimesColor = iColor;
			ialpha = clampAlpha(ialpha);
			startingAlpha = alpha;
			desiredAlpha = ialpha;
			startAnimTime = Time.time;
			animTime = ianimTime;
		}
	}

	public void SetAlpha(float ialpha, float ianimTime, float idelay, Color iColor)
	{
		if (PlayScene.instance.GetCurrentStageID() != StageID.Spaceship)
		{
			TimesColor = iColor;
			ialpha = clampAlpha(ialpha);
			startingAlpha = alpha;
			desiredAlpha = ialpha;
			startAnimTime = Time.time + idelay;
			animTime = ianimTime;
		}
	}

	private void Update()
	{
		if (alpha > 0f)
		{
			theTransform.position = new Vector3(theTransform.position.x, theTransform.position.y, startZ);
		}
		else
		{
			theTransform.position = new Vector3(theTransform.position.x, theTransform.position.y, 100f);
		}
		if (alpha > 0f && !fpsCamera.enabled)
		{
			fpsCamera.enabled = true;
		}
		if (startAnimTime >= 0f && Time.time >= startAnimTime)
		{
			if (Time.time < startAnimTime + animTime)
			{
				alpha = startingAlpha + (desiredAlpha - startingAlpha) * ((Time.time - startAnimTime) / animTime);
				doAlpha(alpha);
			}
			else
			{
				alpha = desiredAlpha;
				doAlpha(alpha);
				startAnimTime = -1f;
			}
		}
	}

	private void doAlpha(float ialpha)
	{
		base.renderer.material.color = new Color(1f * TimesColor.r, 1f * TimesColor.b, 1f * TimesColor.g, ialpha);
	}
}
