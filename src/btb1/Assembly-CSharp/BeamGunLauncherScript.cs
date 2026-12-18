using System.Collections;
using UnityEngine;

public class BeamGunLauncherScript : LauncherScript
{
	public GunWeaponScript beamGunWeaponScript;

	public GameObject chargingPS;

	private GameObject addOnCircle;

	private GameObject addOnLine;

	private AudioRepeat chargingAudio;

	public GameObject[] ammoPS;

	public float[] ammoMultiple;

	public float xWidth;

	public float yWidth;

	public float zWidth;

	public float xWidthOffset;

	public float yWidthOffset;

	public float zWidthOffset;

	public float xRotMax;

	public float yRotMax;

	public float zRotMax;

	public bool allUseSameRotation;

	public bool detachToWorld;

	private float thisManyTimes = 150f;

	private float overThisTime = 5f;

	private float x_cur;

	private float y_cur;

	private float z_cur;

	private float xRotCur;

	private float yRotCur;

	private float zRotCur;

	private float timeCounter;

	private int effectCounter;

	private float trigger;

	private bool allRotationDecided;

	protected override void Start()
	{
		base.Start();
		if (beamGunWeaponScript != null)
		{
			int currentLevel = base.CurrentLevel;
			thisManyTimes = (float)AMMO[currentLevel] * ammoMultiple[currentLevel];
			overThisTime = (float)AMMO[currentLevel] * beamGunWeaponScript.COOL_DOWN_AUTO_FIRE[currentLevel];
			timeCounter = 0f - beamGunWeaponScript.AUTO_FIRE_WAIT;
		}
		trigger = overThisTime / thisManyTimes;
		Transform transform = base.gameObject.transform.FindChild("AddOnCircle");
		if (transform != null)
		{
			addOnCircle = transform.gameObject;
		}
		Transform transform2 = base.gameObject.transform.FindChild("AddOnLine");
		if (transform2 != null)
		{
			addOnLine = transform2.gameObject;
		}
		ResetAddOnSprites();
		chargingAudio = base.gameObject.GetComponent<AudioRepeat>();
		StartCoroutine(ShowChargingAnimation());
	}

	protected override void Update()
	{
		base.Update();
		timeCounter += Time.deltaTime;
		if (timeCounter > trigger && (float)effectCounter <= thisManyTimes)
		{
			if (chargingAudio != null && chargingAudio.isEnabled)
			{
				chargingAudio.isEnabled = false;
			}
			x_cur = base.transform.position.x + Random.value * xWidth - xWidth * 0.5f;
			y_cur = base.transform.position.y + Random.value * yWidth - yWidth * 0.5f;
			z_cur = base.transform.position.z + Random.value * zWidth - zWidth * 0.5f;
			if (!allUseSameRotation || !allRotationDecided)
			{
				xRotCur = base.transform.rotation.x + Random.value * xRotMax * 2f - xRotMax;
				yRotCur = base.transform.rotation.y + Random.value * yRotMax * 2f - yRotMax;
				zRotCur = base.transform.rotation.z + Random.value * zRotMax * 2f - zRotMax;
				allRotationDecided = true;
			}
			GameObject gameObject = Object.Instantiate(ammoPS[base.CurrentLevel], new Vector3(x_cur, y_cur, z_cur), base.transform.rotation) as GameObject;
			gameObject.transform.Rotate(xRotCur, yRotCur, zRotCur);
			if (!detachToWorld)
			{
				gameObject.transform.parent = base.transform;
				gameObject.transform.localPosition += new Vector3(xWidthOffset, yWidthOffset, zWidthOffset);
			}
			timeCounter -= trigger;
			effectCounter++;
		}
	}

	public override bool DecrementAmmoAndReload()
	{
		bool flag = base.DecrementAmmoAndReload();
		if (flag)
		{
			timeCounter = 0f - AMMO_RELOAD_TIME[base.CurrentLevel];
			effectCounter = 0;
			ResetAddOnSprites();
			StartCoroutine(ShowChargingAnimation());
			if (chargingAudio != null && !chargingAudio.isEnabled)
			{
				chargingAudio.isEnabled = true;
			}
		}
		return flag;
	}

	private void ResetAddOnSprites()
	{
		if (addOnCircle != null)
		{
			tk2dSprite component = addOnCircle.GetComponent<tk2dSprite>();
			component.color = new Color(component.color.r, component.color.g, component.color.b, 0f);
		}
		if (addOnLine != null)
		{
			tk2dSprite component2 = addOnLine.GetComponent<tk2dSprite>();
			component2.color = new Color(component2.color.r, component2.color.g, component2.color.b, 0f);
		}
	}

	private IEnumerator ShowChargingAnimation()
	{
		yield return new WaitForSeconds(0.6f);
		GameController.instance.ghTool.FadeTo(addOnCircle, 1f, 0.5f);
		GameController.instance.ghTool.FadeTo(addOnLine, 1f, 0.5f);
	}
}
