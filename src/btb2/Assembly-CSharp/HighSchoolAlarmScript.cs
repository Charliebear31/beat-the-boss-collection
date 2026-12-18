using System.Collections;
using UnityEngine;

public class HighSchoolAlarmScript : StageObjectScript
{
	public float alarmTime = 10f;

	public string alarmOnImageName;

	public string alarmOffImageName;

	public AudioClip alarmRingSound;

	public AudioClip alarmWaterSound;

	public Transform waterPos1;

	public Transform waterPos2;

	public Transform waterPos3;

	public GameObject ChalkStickPrefab;

	public GameObject WaterPrefab;

	public GameObject alarmWaterPrefab;

	protected GameObject alarmWaterGO;

	protected ParticleSystem alarmWaterPS;

	protected bool isAlarmOn;

	protected override void Start()
	{
		base.Start();
		isAlarmOn = false;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		component.color = new Color(0f, 0f, 0f, 0f);
		SetupWaterPS();
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (!isAlarmOn)
		{
			SwitchImage();
			GetComponent<AudioRepeatScript>().StartLoop();
			GHTool.PlaySound(alarmWaterSound);
			GHTool.PlaySound(alarmRingSound, 0.2f);
			alarmWaterPS.enableEmission = true;
			StartCoroutine(DelayStopAlarm(alarmTime));
			isAlarmOn = true;
			if (ChalkStickPrefab != null && (bool)ChalkStickPrefab.GetComponent<HighSchoolChalkStickScript>())
			{
				ChalkStickPrefab.GetComponent<HighSchoolChalkStickScript>().FadeOutPS();
			}
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective5).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective5);
			}
			StartCoroutine(CreateWater());
		}
	}

	protected IEnumerator DelayStopAlarm(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		alarmWaterPS.enableEmission = false;
		GetComponent<AudioRepeatScript>().StopLoop();
		SwitchImage();
		isAlarmOn = false;
	}

	protected void SetupWaterPS()
	{
		if (alarmWaterPrefab != null)
		{
			alarmWaterGO = Object.Instantiate(alarmWaterPrefab) as GameObject;
			if (alarmWaterGO != null)
			{
				Vector3 position = new Vector3(0.0407f, 0.8f, -0.7f);
				alarmWaterGO.transform.position = position;
				alarmWaterGO.transform.parent = base.gameObject.transform;
				alarmWaterPS = alarmWaterGO.GetComponent<ParticleSystem>();
			}
			if (alarmWaterPS != null)
			{
				alarmWaterPS.enableEmission = false;
			}
		}
	}

	protected void SwitchImage()
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if (component != null)
		{
			if (isAlarmOn)
			{
				component.color = new Color(0f, 0f, 0f, 0f);
			}
			else
			{
				component.color = new Color(1f, 1f, 1f, 1f);
			}
		}
	}

	protected IEnumerator CreateWater()
	{
		for (int i = 0; i < 3; i++)
		{
			yield return new WaitForSeconds(Random.value + 1f);
			GameObject scube = WeaponManagerHandler.InstantiateWeapon(WaterPrefab);
			Vector3 scubePos = i switch
			{
				0 => waterPos1.position, 
				1 => waterPos2.position, 
				_ => waterPos3.position, 
			};
			scube.transform.position = scubePos;
		}
	}

	public bool IsAlarmOn()
	{
		return isAlarmOn;
	}
}
