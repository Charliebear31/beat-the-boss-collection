using System.Collections;
using UnityEngine;

public class RainArrowsWeaponManager : WeaponManager
{
	private GameObject touchedGO;

	private Vector3 touchedPosition;

	private TouchType touchtype;

	private int numOfArrows = 1;

	private bool canFire;

	protected override void Start()
	{
		base.Start();
		coolDownTimer = 0f;
		initialAutoFireTimer = coolDownInitialAutoFire;
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		touchedGO = iTouchedGO;
		touchedPosition = iEndedPos;
		touchtype = iTouchType;
		canFire = false;
		if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
		{
			canFire = true;
			initialAutoFireTimer = coolDownInitialAutoFire;
			coolDownTimer = coolDownClick[GetWeaponLevel()];
		}
		else if (iTouchType == TouchType.OnMoved && (double)initialAutoFireTimer <= 0.0 && coolDownTimer <= 0f)
		{
			canFire = true;
			coolDownTimer = coolDownAutoFire[GetWeaponLevel()];
		}
		if (canFire)
		{
			if (PlayScene.instance.GetCurrentBoss().currentHP < 30f && PlayScene.instance.GetCurrentBoss().currentHP > 0f)
			{
				numOfArrows = maximumCount[GetWeaponLevel()];
				StartCoroutine(ShootArrows(center: true));
			}
			else
			{
				numOfArrows = maximumCount[GetWeaponLevel()] / 10;
				StartCoroutine(ShootArrows(center: false));
			}
		}
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
	}

	public override void DeselectWeaponManager()
	{
		base.DeselectWeaponManager();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return base.CreateWeapon(iTouchedGO, iEndedPos, iEndedPos, iLaunchForce, iTouchType);
	}

	protected IEnumerator ShootArrows(bool center)
	{
		float step = 0.05f;
		if (numOfArrows > 20)
		{
			step = 1.5f / (float)numOfArrows;
		}
		for (int i = 0; i <= numOfArrows; i++)
		{
			Vector3 centerPosition;
			if (center)
			{
				centerPosition = PlayScene.instance.mainCamera.transform.position;
				centerPosition.z = touchedPosition.z;
				if (i % 2 == 0)
				{
					centerPosition.x += (float)i * step * -1f;
				}
				else
				{
					centerPosition.x += (float)i * step;
				}
			}
			else
			{
				centerPosition = touchedPosition;
			}
			CreateWeapon(touchedGO, centerPosition, centerPosition, 0f, touchtype);
			yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));
		}
	}
}
