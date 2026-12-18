using System.Collections;
using UnityEngine;

public class CandleWeaponScript : SlashWeaponScript
{
	public GameObject drop;

	public float[] dropRate;

	public Transform dropTran;

	private bool isBeingDragged;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(Drop());
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == "BodyPart")
		{
			SendBossDamage(iCollision);
		}
		if (!GameModel.IsRatedR())
		{
		}
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (!isBeingDragged)
		{
			isBeingDragged = true;
		}
		Vector3 b = iEndedPos;
		b.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, b, 0.5f);
	}

	public override void DoneSlash()
	{
		isBeingDragged = false;
	}

	private IEnumerator Drop()
	{
		while (true)
		{
			yield return new WaitForSeconds(dropRate[base.weaponLevelInInt]);
			GameObject theDrop = Object.Instantiate(drop, dropTran.position, Quaternion.identity);
		}
	}
}
