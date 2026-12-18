using UnityEngine;

public class BoxingGloveBulletWeaponScript : WeaponScript
{
	public string boxingGloveImageName = "BoxingGlove";

	public int minBoxingGloveImage;

	public int maxBoxingGloveImage = 3;

	public GameObject bossSpitPSPrefab;

	public GameObject altPSExplosion;

	public float chanceBossSpit = 0.2f;

	protected override void Start()
	{
		base.Start();
		GetComponent<tk2dSprite>().spriteId = GetComponent<tk2dSprite>().GetSpriteIdByName(boxingGloveImageName + Random.Range(minBoxingGloveImage, maxBoxingGloveImage + 1));
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		GameObject gameObject = base.gameObject;
		zero = aimPosition - gameObject.transform.position;
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
		aimPosition.z = -0.54f;
		GHUtility.MoveTo(base.gameObject, aimPosition, timeToDestroy);
	}

	private void OnTriggerEnter(Collider iCollider)
	{
		MonoBehaviour.print("Boxing glove bulelt trigger");
		if (!(iCollider.gameObject.tag == "BodyPart") || !(iCollider.gameObject.name == "head"))
		{
			return;
		}
		DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, GetComponent<Collider>().transform.position);
		if (randomImageCriticalMultiplier.Length > 0 && (double)Random.value < 0.45 && randomImageCriticalMultiplier[0] > 0f)
		{
			if (Random.value < 0.2f)
			{
				if (GameController.instance.currentBossRef != null)
				{
					GameController.instance.currentBossRef.MakeBossPuke();
				}
			}
			else
			{
				new MessageMakeBossDizzy();
			}
		}
		SendBossDamage(iCollider);
		MakeBossSpit();
		Object.Destroy(base.gameObject);
	}

	public override void DoExplosion(Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (altPSExplosion != null && Random.value < 0.25f)
		{
			GameController.instance.InstantiatePS(altPSExplosion, iPosition2, Quaternion.identity);
		}
		else if (prefabExplosion != null)
		{
			GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddWallRemains(iPosition);
	}

	private void MakeBossSpit()
	{
		if (bossSpitPSPrefab != null && Random.value < chanceBossSpit && bossHead != null)
		{
			bossHead.bossController.DoQuickSurprise();
			GameController.instance.InstantiatePS(bossSpitPSPrefab, bossHead.transform.position + Vector3.down * 0.4f + Vector3.back * 0.1f, Quaternion.identity);
		}
	}
}
