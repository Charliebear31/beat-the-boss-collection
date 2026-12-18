using System.Collections;
using UnityEngine;

public class AugerWeaponScript : PointTowardsBossActionMeleeWeapon
{
	public GameObject drillBitPrefab;

	public GameObject drillBitRotatedPrefab;

	public float drillBitRotateDelay = 0.2f;

	private bool bitRotated;

	private bool doRotate;

	private float rotateDelay;

	protected override void Start()
	{
		base.Start();
		hasCollidedBoss = true;
	}

	protected override void Update()
	{
		base.Update();
		if (rotateDelay > 0f)
		{
			rotateDelay -= Time.deltaTime;
		}
		if (doRotate && !bitRotated)
		{
			drillBitPrefab.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f - rotateDelay / drillBitRotateDelay);
			drillBitRotatedPrefab.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f * (rotateDelay / drillBitRotateDelay));
		}
		else if (doRotate)
		{
			drillBitPrefab.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f * (rotateDelay / drillBitRotateDelay));
			drillBitRotatedPrefab.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f - rotateDelay / drillBitRotateDelay);
		}
		if (doRotate && rotateDelay <= 0f)
		{
			doRotate = false;
			bitRotated = !bitRotated;
		}
	}

	protected virtual void OnCollisionStay(Collision iCollision)
	{
		OnCollisionEnter(iCollision);
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		hasCollidedBoss = false;
		StartCoroutine("RotateDrillBit");
	}

	protected override void OnDragEnd()
	{
		base.OnDragEnd();
		StopCoroutine("RunHitCoolDownTimer");
		hasCollidedBoss = true;
	}

	private IEnumerator RotateDrillBit()
	{
		while (IsBeingDragged)
		{
			doRotate = true;
			rotateDelay = drillBitRotateDelay;
			yield return new WaitForSeconds(drillBitRotateDelay);
		}
	}
}
