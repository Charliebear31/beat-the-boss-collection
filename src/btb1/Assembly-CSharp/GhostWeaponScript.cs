using System.Collections;
using UnityEngine;

public class GhostWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.4f, 0.35f, 0.3f };

	public tk2dSprite ghostSprite;

	private float FADE_DUR = 1f;

	private float WAIT_DUR = 0.4f;

	private float STAY_DUR = 1f;

	public AudioClip femaleScream;

	public AudioClip maleScream;

	private bool bossSoundMade;

	private bool alreadyFlyUpBoss;

	protected override void Start()
	{
		base.Start();
		Color color = ghostSprite.color;
		color.a = 0f;
		ghostSprite.color = color;
		StartCoroutine(GhostBegin());
		StartCoroutine(ScaleGhost());
	}

	private IEnumerator GhostBegin()
	{
		GameController.instance.ghTool.FadeTo(ghostSprite.gameObject, 1f, FADE_DUR);
		yield return new WaitForSeconds(FADE_DUR);
		yield return new WaitForSeconds(WAIT_DUR);
		string imageName = "ghost" + (randomImageIndex + 2) + "_2";
		ghostSprite.spriteId = ghostSprite.GetSpriteIdByName(imageName);
		GHUtility.PlaySound(creationSounds, base.transform.position, 1f);
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, 1.5f);
		Collider[] array = colliders;
		foreach (Collider oneCollider in array)
		{
			AttackObject(oneCollider.gameObject);
		}
		yield return new WaitForSeconds(STAY_DUR);
		GameController.instance.ghTool.FadeTo(ghostSprite.gameObject, 0f, FADE_DUR);
	}

	public void AttackObject(GameObject attachToObject)
	{
		if (!(attachToObject == null) && attachToObject.tag == "BodyPart")
		{
			StartCoroutine(MakeBossCrySoon(attachToObject));
		}
	}

	private IEnumerator MakeBossCrySoon(GameObject iGO)
	{
		yield return new WaitForSeconds(0.2f);
		if (!bossSoundMade)
		{
			bossSoundMade = true;
			SendBossDamage(iGO.GetComponent<BodyPart>());
		}
		if (!alreadyFlyUpBoss && iGO.rigidbody != null)
		{
			alreadyFlyUpBoss = true;
			if (!iGO.rigidbody.isKinematic)
			{
				float randX = Random.Range(-20, 20);
				iGO.rigidbody.velocity = new Vector3(randX, 60f, 0f);
			}
			if (torqueToOthers > 0.1f)
			{
				iGO.rigidbody.AddTorque(0f, 0f, torqueToOthers);
			}
			if (explosionForce > 0.1f)
			{
				iGO.rigidbody.AddExplosionForce(explosionForce, base.transform.position, explosionRadius, explosionUpwardMult);
			}
		}
	}

	protected override void SetRandomImage()
	{
		float num = Random.value;
		int num2 = randomImagePercentage.Length;
		if (randomImageRestrictedByLevel && currentLevel < 2 && num2 > currentLevel)
		{
			num2 = currentLevel;
		}
		for (int i = 0; i < num2; i++)
		{
			if (num > randomImagePercentage[i])
			{
				num -= randomImagePercentage[i];
				continue;
			}
			tk2dSprite tk2dSprite2 = ghostSprite;
			if (tk2dSprite2 != null && i < randomImageNames.Length && randomImageNames[i] != null && randomImageNames[i].Trim() != string.Empty)
			{
				MonoBehaviour.print("randomImageNames[i]:" + randomImageNames[i]);
				int spriteIdByName = tk2dSprite2.GetSpriteIdByName(randomImageNames[i]);
				if (spriteIdByName > 0)
				{
					tk2dSprite2.spriteId = spriteIdByName;
					base.gameObject.name = base.gameObject.name + "_" + randomImageNames[i];
					randomImageIndex = i;
				}
			}
			if (i < randomImageCriticalMultiplier.Length)
			{
				criticalMultiplier = randomImageCriticalMultiplier[i];
			}
			break;
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}

	private IEnumerator ScaleGhost()
	{
		while (true)
		{
			float scaleDuration = 0.3f;
			float MAX_SCALE_CHANGE = 0.1f;
			float newX = Random.Range(1f - MAX_SCALE_CHANGE, 1f + MAX_SCALE_CHANGE);
			GHUtility.ScaleBy(iPosition: new Vector3(newX, Random.Range(1f - MAX_SCALE_CHANGE, 1f + MAX_SCALE_CHANGE), 1f), iGameObject: ghostSprite.gameObject, iDuration: scaleDuration);
			yield return new WaitForSeconds(scaleDuration + 0.01f);
		}
	}
}
