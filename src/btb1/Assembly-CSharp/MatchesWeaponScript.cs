using UnityEngine;

public class MatchesWeaponScript : SlashWeaponScript
{
	public GameObject smokePSPrefab;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnTriggerEnter(Collider collider)
	{
		if ((explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1) || !(explosionCoolDownTimer <= 0f) || !(collider.rigidbody != null))
		{
			return;
		}
		isSlashing = true;
		base.OnTriggerEnter(collider);
		GameController instance = GameController.instance;
		GameObject iGameObject = collider.gameObject;
		Transform transform = collider.gameObject.transform;
		GameObject gameObject = instance.InstantiatePS(smokePSPrefab, transform.position, Quaternion.identity);
		if (gameObject != null)
		{
			gameObject.transform.parent = transform;
			GHUtility.PlaySound(Sound.soundMissleFlying1, transform.position, 0.4f);
		}
		if (willDetonateOtherObjects)
		{
			DetonateObject(iGameObject);
		}
		WeaponScript component = collider.gameObject.GetComponent<WeaponScript>();
		if (component != null && component.weaponType == WeaponType.Pineapple)
		{
			PineappleWeaponScript pineappleWeaponScript = component as PineappleWeaponScript;
			if (pineappleWeaponScript != null)
			{
				pineappleWeaponScript.LightUpPineapple();
			}
		}
		collider.enabled = false;
		collider.enabled = true;
	}
}
