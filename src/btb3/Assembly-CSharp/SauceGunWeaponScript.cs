using UnityEngine;

public class SauceGunWeaponScript : GunWeaponScript
{
	public GameObject[] prefabRemainsOnHead;

	public GameObject[] prefabRemainsOnBody;

	public int WeaponNumber;

	public int weaponColour;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		float randomScale = 1f;
		float randomPos = 0.1f;
		if (iCollision.gameObject.name == "head" && prefabRemainsOnHead != null)
		{
			ShowFruitRemains(prefabRemainsOnHead, iCollision.gameObject.transform.position, iCollision.gameObject, randomScale, randomPos);
			PlayScene.instance.GetBoss().PlayBossCryAction();
		}
		else if (prefabRemainsOnBody != null)
		{
			randomScale = 0.2f;
			randomPos = 0.02f;
			ShowFruitRemains(prefabRemainsOnBody, iCollision.gameObject.transform.position, iCollision.gameObject, randomScale, randomPos);
		}
		base.OnCollisionEnter(iCollision);
	}

	protected virtual void ShowFruitRemains(GameObject[] iRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iRemains != null && iRemains.Length != 0)
		{
			GameObject gameObject = Object.Instantiate(position: new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.5f), original: iRemains[WeaponNumber], rotation: Quaternion.identity);
			float angle = Random.value * 360f;
			gameObject.transform.Rotate(Vector3.forward, angle);
			gameObject.transform.parent = iObjectToAttach.transform;
		}
	}
}
