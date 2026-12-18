using UnityEngine;

public class GasTankWeaponScript : FruitWeaponScript
{
	private ForegroundController foregroundController;

	protected override void Start()
	{
		base.Start();
		foregroundController = GameObject.Find("Controllers/PlaySceneController").GetComponent<ForegroundController>();
	}

	protected override void Update()
	{
		base.Update();
		if (Input.GetKeyDown("r"))
		{
			Debug.Log("testing r: explode gas tank");
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
		}
	}

	public override void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		GHUtility.PlaySound(explosionSounds[0]);
		GHUtility.PlaySound(explosionSounds[0]);
		if (GetCurrentExplosionPrefab() != null)
		{
			Object.Instantiate(GetCurrentExplosionPrefab(), position, Quaternion.identity);
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!collider)
			{
				continue;
			}
			if ((bool)collider.rigidbody)
			{
				collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
			}
			DetonateObject(collider.gameObject);
			if (collider.tag == "BodyPart")
			{
				BodyPart component = collider.GetComponent<BodyPart>();
				if (component.bodyPartType == BodyPartType.Body)
				{
					new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel], criticalMultiplier);
					MonoBehaviour.print("seind to body:" + damage[currentLevel]);
				}
			}
		}
		foregroundController.ShowBrightLight(1f, 0.2f, 0.1f, 1f);
	}
}
