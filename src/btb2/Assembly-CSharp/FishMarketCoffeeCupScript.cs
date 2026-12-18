using UnityEngine;

public class FishMarketCoffeeCupScript : MonoBehaviour
{
	public GameObject[] shards;

	public AudioClip breakSound;

	protected bool collided;

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (collided)
		{
			return;
		}
		collided = true;
		GameObject[] array = shards;
		foreach (GameObject gameObject in array)
		{
			if (gameObject != null)
			{
				GameObject gameObject2 = Object.Instantiate(gameObject, base.transform.position, Quaternion.identity) as GameObject;
				if (gameObject2 != null)
				{
					gameObject2.transform.parent = PlayScene.instance.GetCurrentStage().transform;
					gameObject2.rigidbody.AddExplosionForce(300f, base.transform.position, 1f);
				}
			}
		}
		if (breakSound != null)
		{
			GHTool.PlaySound(breakSound);
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !PlayScene.instance.GetBoss().IsBossDead())
		{
			PlayScene.instance.GetBoss().AttackBoss(20f, 5f, WoundID.Cut, WeaponID.None, iCollision.gameObject.GetComponent<BodyPart>());
		}
		Object.Destroy(base.gameObject);
	}
}
