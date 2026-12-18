using System.Collections;
using UnityEngine;

public class KeyboardWeaponScript : MeleeWeaponScript
{
	private float velToCreateFlyOutKeys = 400f;

	private float velToCreateSwearKeys = 6000f;

	private float currentVelMag;

	private string[] allSwearWords = new string[10] { "CRAP", "DUMB", "PIG", "LAME", "@$S", "WTF", "F<UK", "$H!T", "FAG", "TARD" };

	public GameObject swearKeyPrefab;

	private bool canCreateKeys = true;

	private bool canCreateSwearKeys = true;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	private IEnumerator CanCreateKeysAgain()
	{
		yield return new WaitForSeconds(1f);
		canCreateKeys = true;
	}

	private IEnumerator CanCreateSwearKeysAgain()
	{
		yield return new WaitForSeconds(15f);
		canCreateSwearKeys = true;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (canCreateKeys && sqrMagnitude > velToCreateFlyOutKeys)
		{
			SendBossDamage(collision);
			GHUtility.PlaySound(Sound.soundImpact20);
			canCreateKeys = false;
			StartCoroutine(CanCreateKeysAgain());
			CreateRandomKeys();
			if (canCreateSwearKeys)
			{
				currentVelMag += sqrMagnitude;
			}
			if (currentVelMag > velToCreateSwearKeys)
			{
				canCreateSwearKeys = false;
				CreateSwearKeys();
				currentVelMag = 0f;
				StartCoroutine(CanCreateSwearKeysAgain());
				new MessageCreateCoins((currentLevel + 1) * 4);
			}
		}
	}

	private void CreateRandomKeys()
	{
		Vector3 position = base.transform.position;
		for (int i = 0; i <= Random.Range(0, 3); i++)
		{
			GameObject gameObject = Object.Instantiate(swearKeyPrefab) as GameObject;
			KeyboardKeyWeaponScript component = gameObject.GetComponent<KeyboardKeyWeaponScript>();
			component.SetText(((char)Random.Range(65, 91)).ToString());
			AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
			component2.ResetDestroyTimer(Random.Range(2f, 3f));
			Vector3 position2 = position;
			float num = 1f;
			position2.x += (Random.value - 0.5f) * num;
			position2.y += Random.value * num;
			position2.z = -0.54f;
			gameObject.transform.position = position2;
			gameObject.rigidbody.AddExplosionForce(1000f * (Random.value * 0.5f + 0.5f), position, 2.5f);
		}
	}

	private void CreateSwearKeys()
	{
		int num = Random.Range(0, allSwearWords.Length);
		while ((currentLevel == 0 && num > 3) || (currentLevel == 1 && num > 5))
		{
			num = Random.Range(0, allSwearWords.Length);
		}
		string text = allSwearWords[num];
		MonoBehaviour.print("creating swera word:" + text);
		Vector3 position = base.transform.position;
		for (int i = 0; i < text.Length; i++)
		{
			GameObject gameObject = Object.Instantiate(swearKeyPrefab) as GameObject;
			gameObject.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
			KeyboardKeyWeaponScript component = gameObject.GetComponent<KeyboardKeyWeaponScript>();
			component.SetText(text[i].ToString());
			Vector3 position2 = position;
			float num2 = 1f;
			position2.x += (Random.value - 0.5f) * num2;
			position2.y += Random.value * num2;
			position2.z = -0.54f;
			gameObject.transform.position = position2;
			gameObject.rigidbody.AddExplosionForce(1000f * (Random.value * 0.5f + 0.5f), position, 2.5f);
		}
	}
}
