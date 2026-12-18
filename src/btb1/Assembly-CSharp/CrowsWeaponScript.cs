using UnityEngine;

public class CrowsWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.4f, 0.35f, 0.3f };

	public Vector2 dragOffset;

	public GameObject crowPS;

	protected override void Start()
	{
		base.Start();
		GHUtility.PlaySound(creationSounds, base.transform.position, 0.333f * (float)(currentLevel + 1));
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
		if (!(attachToObject == null) && attachToObject.tag == "BodyPart" && attachToObject.GetComponent<BodyPart>().bodyPartType == BodyPartType.Head)
		{
			SendBossDamage(attachToObject.GetComponent<BodyPart>());
			Vector3 position = attachToObject.transform.position;
			position.z = -0.7f;
			Object.Instantiate(prefabExplosion, position, Quaternion.identity);
			Sound iSound = Sound.soundCrow1;
			float value = Random.value;
			if (value < 0.33f)
			{
				iSound = Sound.soundCrow2;
			}
			else if (value < 0.66f)
			{
				iSound = Sound.soundCrow3;
			}
			GHUtility.PlaySound(iSound, position, 1f);
		}
	}

	public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		Vector3 worldPos = GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
		worldPos.x += dragOffset.x;
		worldPos.y = -2.1f;
		worldPos.y += dragOffset.y;
		worldPos.z = -0.54f;
		base.transform.position = worldPos;
		BossController currentBossRef = GameController.instance.currentBossRef;
		Vector3 vector = worldPos - currentBossRef.body.transform.position;
		if (vector.x > 0f && vector.x < 0.5f)
		{
			vector.x = 0.5f;
		}
		else if (vector.x < 0f && vector.x > -0.5f)
		{
			vector.x = -0.5f;
		}
		float num = 800f * currentBossRef.body.rigidbody.mass;
		currentBossRef.body.rigidbody.AddForce(vector.x * num, 0f, 0f);
		float num2 = 800f * currentBossRef.head.rigidbody.mass;
		currentBossRef.head.rigidbody.AddForce(0f, Random.Range(0f - num2, 0f), 0f);
		if (iTouchType == TouchType.OnBegan)
		{
			GHUtility.PlaySound(Sound.soundWind1, base.transform.position, 1f);
		}
		else if (Random.value < 0.5f)
		{
			GHUtility.PlaySound(Sound.soundWind1, base.transform.position, 1f);
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}
}
