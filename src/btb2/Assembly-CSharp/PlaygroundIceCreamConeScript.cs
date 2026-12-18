using System.Collections;
using UnityEngine;

public class PlaygroundIceCreamConeScript : StageObjectScript
{
	public AudioClip creationSound;

	public int SCALE_REPEAT = 3;

	private static float SCALE_BIG_DURATION = 0.2f;

	private static float SCALE_SMALL_DURATION = 0.2f;

	private static Vector3 SCALE_BIG = new Vector3(1.1f, 1.1f, 1f);

	private static Vector3 SCALE_SMALL = new Vector3(0.95f, 0.95f, 1f);

	private static Vector3 POS_ICE_CREAM_CONE = new Vector3(0.13f, -0.04f, -0.06f);

	public int maxIceCreamAmount;

	protected int currentIceCreamAmount;

	public GameObject iceCreamWeaponManagerPrefab;

	protected BananaWeaponManager iceCreamWeaponManager;

	protected bool isIceCreamWeaponManagerDeselected;

	protected override void Start()
	{
	}

	public override void TouchAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		if (!(iceCreamWeaponManager == null))
		{
			base.TouchAction(iTouchedGO, iBeganPos, iCurrentPos, iTouchType);
			iceCreamWeaponManager.WeaponManagerAction(null, iBeganPos, iCurrentPos, iTouchType);
			MonoBehaviour.print("currentIceCreamAmount: " + currentIceCreamAmount);
			if (currentIceCreamAmount >= maxIceCreamAmount)
			{
				iceCreamWeaponManager.DeselectWeaponManager();
			}
			switch (iTouchType)
			{
			case TouchType.OnBegan:
				base.gameObject.transform.localPosition = GHConst.POS_OFF_SCREEN;
				break;
			case TouchType.OnEnded:
				currentIceCreamAmount++;
				base.gameObject.transform.localPosition = POS_ICE_CREAM_CONE;
				break;
			}
			MonoBehaviour.print("currentIceCreamAmount: " + currentIceCreamAmount);
			if (currentIceCreamAmount >= maxIceCreamAmount && !isIceCreamWeaponManagerDeselected)
			{
				base.gameObject.transform.localPosition = GHConst.POS_OFF_SCREEN;
				iceCreamWeaponManager.DeselectWeaponManager();
				isIceCreamWeaponManagerDeselected = true;
			}
			else
			{
				iceCreamWeaponManager.WeaponManagerAction(null, iBeganPos, iCurrentPos, iTouchType);
			}
		}
	}

	public void Animate()
	{
		StartCoroutine(DoScaleBigAndSmall(SCALE_REPEAT));
		GHTool.PlaySound(creationSound, base.gameObject.transform.position);
		if (iceCreamWeaponManager == null)
		{
			GameObject gameObject = Object.Instantiate(iceCreamWeaponManagerPrefab) as GameObject;
			iceCreamWeaponManager = gameObject.GetComponent<BananaWeaponManager>();
		}
		else
		{
			iceCreamWeaponManager.ReselectWeaponManager();
		}
		currentIceCreamAmount = 0;
		isIceCreamWeaponManagerDeselected = false;
	}

	protected IEnumerator DoScaleBigAndSmall(float iRepeat)
	{
		for (int i = 0; (float)i < iRepeat; i++)
		{
			GHTool.ScaleTo(base.gameObject, SCALE_BIG, SCALE_BIG_DURATION);
			yield return new WaitForSeconds(SCALE_BIG_DURATION);
			GHTool.ScaleTo(base.gameObject, SCALE_SMALL, SCALE_SMALL_DURATION);
			yield return new WaitForSeconds(SCALE_SMALL_DURATION);
		}
	}
}
