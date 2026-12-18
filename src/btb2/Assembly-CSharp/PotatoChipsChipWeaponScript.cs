using UnityEngine;

public class PotatoChipsChipWeaponScript : MeleeWeaponScript
{
	public AudioClip potatoChipsSound;

	public static int spikieCount;

	protected override void Start()
	{
		base.Start();
		string iNewSpriteName = "Chips" + Random.Range(1, 3);
		GHTool.ChangeSprite(base.gameObject, iNewSpriteName);
		if (base.rigidbody != null)
		{
			base.rigidbody.angularVelocity = Vector3.forward * Random.Range(-2f, 2f);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (!boss.IsBossDead())
			{
				boss.PlayChewingAction(3);
				boss.addZits();
				PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, PlayScene.instance.GetBoss().head.gameObject.transform.position + Vector3.down * 0.1f + Vector3.back * 0.2f, base.transform.rotation);
				GHTool.PlaySound(potatoChipsSound);
				SendBossDamage(iCollision);
				DestroyWeapon();
			}
		}
		if (iCollision.gameObject.GetComponent<BensWeaponScript>() != null)
		{
			spikieCount++;
			if (spikieCount >= 5 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective72).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective72);
			}
			GHTool.PlaySound(potatoChipsSound);
			DestroyWeapon();
		}
		else
		{
			base.gameObject.rigidbody.AddTorque(new Vector3(0f, 0f, Random.Range(-10, 10)));
		}
	}
}
