using UnityEngine;

public class MiniBombWeaponScript : GrenadeWeaponScript
{
	public int miniBombDetonationLevel = 2;

	public int[] grenadesOnFirstExplosion = new int[3] { 2, 3, 4 };

	public int[] grenadesOnSecondExplosion = new int[3] { 2, 3, 4 };

	public float secondaryExplosionTime = 2f;

	public float tertiaryExplosionTime = 1f;

	public GameObject minibombsPrefab;

	public float miniBombsExplodeAngle = 5f;

	public GameObject destroyedMinibombsPrefab;

	public float scaleOfFirstRound = 0.85f;

	public float scaleOfSecondRound = 0.5f;

	public GameObject[] surpriseGrenades;

	public float[] chanceOfGrenadesByLevel = new float[3] { 0.04f, 0.04f, 0.04f };

	protected override void Start()
	{
		base.Start();
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		MonoBehaviour.print("Mini bomb explosion level: " + miniBombDetonationLevel);
		if (miniBombDetonationLevel > 0)
		{
			Vector3 vector = new Vector3(0f, 1f, 0f);
			float num = (0f - miniBombsExplodeAngle) * (((float)((miniBombDetonationLevel != 2) ? grenadesOnSecondExplosion[currentLevel] : grenadesOnFirstExplosion[currentLevel]) - 1f) / 2f);
			for (int i = 0; i < ((miniBombDetonationLevel != 2) ? grenadesOnSecondExplosion[currentLevel] : grenadesOnFirstExplosion[currentLevel]); i++)
			{
				Vector3 vector2 = vector;
				Quaternion quaternion = Quaternion.AngleAxis(num, Vector3.forward);
				vector2 = quaternion * vector2;
				GameObject gameObject;
				if (miniBombDetonationLevel == 1 && surpriseGrenades != null && surpriseGrenades.Length >= 1 && chanceOfGrenadesByLevel[currentLevel] >= Random.value)
				{
					gameObject = Object.Instantiate(surpriseGrenades[Random.Range(0, surpriseGrenades.Length)], base.transform.position + vector2 * 1.5f, base.transform.rotation) as GameObject;
				}
				else
				{
					gameObject = Object.Instantiate(minibombsPrefab, base.transform.position + vector2 * 0.5f, base.transform.rotation) as GameObject;
					gameObject.GetComponent<MiniBombWeaponScript>().miniBombDetonationLevel = miniBombDetonationLevel - 1;
					gameObject.GetComponent<MiniBombWeaponScript>().explosionTime = Random.value + ((miniBombDetonationLevel != 2) ? tertiaryExplosionTime : secondaryExplosionTime);
					gameObject.transform.localScale = gameObject.transform.localScale * ((miniBombDetonationLevel != 2) ? scaleOfSecondRound : scaleOfFirstRound);
				}
				gameObject.rigidbody.AddForce(base.transform.position + vector2 * 2000f - base.transform.position);
				new MessageAddWeaponToArray(WeaponArray.Melee, gameObject);
				num += miniBombsExplodeAngle;
			}
			if (destroyedMinibombsPrefab != null && miniBombDetonationLevel == 2)
			{
				GameObject gameObject = Object.Instantiate(destroyedMinibombsPrefab, base.transform.position, Quaternion.identity) as GameObject;
				gameObject.transform.localScale = base.transform.lossyScale;
				new MessageAddWeaponToArray(WeaponArray.Projectile, gameObject);
			}
		}
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.54f;
		}
		GameObject currentExplosionPrefab = GetCurrentExplosionPrefab();
		if (currentExplosionPrefab != null)
		{
			GameController.instance.InstantiatePS(currentExplosionPrefab, iPosition2, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				GHUtility.PlaySound(explosionSounds, base.transform.position);
			}
			if (explosionForce > 1f)
			{
				Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if ((bool)collider)
					{
						BodyPart component = collider.gameObject.GetComponent<BodyPart>();
						if ((bool)component && component.bodyPartType == BodyPartType.Body)
						{
							SendBossDamage(component);
						}
						if ((bool)collider.rigidbody)
						{
							collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
						}
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		if (miniBombDetonationLevel == 2)
		{
			base.renderer.enabled = false;
			base.transform.position = GHConst.OFF_SCREEN_VECTOR3;
			Object.Destroy(base.collider);
		}
		else
		{
			DestroyWeapon();
		}
	}
}
