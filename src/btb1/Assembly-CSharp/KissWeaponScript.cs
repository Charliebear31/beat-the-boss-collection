using UnityEngine;

public class KissWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.7f, 0.55f, 0.4f };

	public GameObject kissRemainsPrefab;

	protected override void Start()
	{
		base.Start();
		GHUtility.PlaySound(creationSounds, base.transform.position);
		Collider[] array = Physics.OverlapSphere(base.transform.position, explosionRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (collider.rigidbody != null)
			{
				if (torqueToOthers > 0.1f)
				{
					collider.rigidbody.AddTorque(0f, 0f, torqueToOthers);
				}
				if (explosionForce > 0.1f)
				{
					collider.rigidbody.AddExplosionForce(explosionForce, base.transform.position, explosionRadius, explosionUpwardMult);
				}
			}
			AttackObject(collider.gameObject);
		}
	}

	public void AttackObject(GameObject attachToObject)
	{
		if (attachToObject == null || !(attachToObject.tag == "BodyPart") || attachToObject.GetComponent<BodyPart>().bodyPartType != 0)
		{
			return;
		}
		SendBossDamage(attachToObject.GetComponent<BodyPart>());
		if (GameController.instance.currentBossRef.IsBossDead())
		{
			return;
		}
		float num = 0.5f;
		Vector3 position = attachToObject.transform.position;
		Vector3 iPosition = new Vector3(Random.Range(position.x - num, position.x + num), Random.Range(position.y - num, position.y + num), -1.002f);
		GameController.instance.CreateFruitRemains(kissRemainsPrefab, attachToObject.transform, iPosition, 0.6f);
		if (currentLevel == 2 && Random.value < 0.03f)
		{
			GameController.instance.currentBossRef.MakeBossPuke();
		}
		if (bossHead != null && currentLevel > 0)
		{
			Color color = bossHead.GetComponent<tk2dBaseSprite>().color;
			if (color.r > 0.9f)
			{
				color.r -= 0.01f;
			}
			if (color.b > 0.8f)
			{
				color.b -= 0.02f;
			}
			if (color.g > 0.6f)
			{
				color.g -= 0.03f;
			}
			GameController.instance.ghTool.setNewColor(bossHead.GetComponent<tk2dBaseSprite>(), color);
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}
}
