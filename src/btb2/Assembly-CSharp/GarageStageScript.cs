using System.Collections;
using UnityEngine;

public class GarageStageScript : StageScript
{
	public GameObject carPrefab;

	public GarageLiftSwitchStageObjectScript liftScript;

	public AudioClip liftSound;

	public GameObject carDropPS;

	public AudioClip carDropSound;

	public GameObject carShadow;

	private Vector3 STAGE_POS = new Vector3(0f, -0.128f, 0f);

	private Vector3 CAR_POS = new Vector3(0.178f, -0.28f, 0f);

	private GameObject carGO;

	private bool droppingCar;

	private Vector3 carPOS = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
		}
		if (carPrefab != null)
		{
			carGO = Object.Instantiate(carPrefab, GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
			if (carGO != null)
			{
				carGO.transform.parent = base.transform;
				carGO.transform.localPosition = CAR_POS;
			}
		}
	}

	protected override void Update()
	{
		base.Update();
		if (droppingCar && carGO.transform.position.y <= carPOS.y + 0.1f)
		{
			carGO.GetComponent<GarageCarScript>().canFlattenBoss = false;
			if (carDropPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(carDropPS, carPOS + new Vector3(0f, -0.3f, -1f), Quaternion.identity);
			}
			if (carDropSound != null)
			{
				GHTool.PlaySound(carDropSound, carPOS);
			}
			droppingCar = false;
		}
	}

	public void SwapNewCar()
	{
		if (carGO != null)
		{
			StartCoroutine(moveCar());
		}
	}

	protected IEnumerator moveCar()
	{
		if (liftSound != null)
		{
			GHTool.PlaySound(liftSound);
		}
		carPOS = carGO.transform.position;
		GHTool.MoveBy(carGO, new Vector3(0f, 2f, 0f), 2f);
		if (carShadow != null)
		{
			GHTool.FadeTo(carShadow, 0f, 1.5f);
		}
		yield return new WaitForSeconds(3f);
		Vector3 tempPOS = carGO.transform.position;
		Object.Destroy(carGO);
		carGO = Object.Instantiate(carPrefab, GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
		if (carGO != null)
		{
			carGO.transform.position = tempPOS;
			carGO.transform.parent = base.transform;
			carGO.GetComponent<GarageCarScript>().canFlattenBoss = true;
			GHTool.MoveBy(carGO, new Vector3(0f, -2f, 0f), 1f, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
			if (carShadow != null)
			{
				GHTool.FadeTo(carShadow, 1f, 0.5f);
			}
			droppingCar = true;
			yield return new WaitForSeconds(1f);
			droppingCar = false;
			carGO.GetComponent<GarageCarScript>().canFlattenBoss = false;
		}
		if (liftScript != null)
		{
			liftScript.resetSwitch();
		}
	}
}
