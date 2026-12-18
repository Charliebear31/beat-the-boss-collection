using UnityEngine;

public class GiantPumpkinPukeScript : MonoBehaviour
{
	public GameObject pukePSPrefab;

	public float pukeChance;

	protected GameObject bossHead;

	private void Start()
	{
		if (bossHead == null)
		{
			bossHead = GameController.instance.currentBossRef.head.gameObject;
		}
	}

	private void Update()
	{
	}

	protected void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = iCollision.rigidbody.velocity.sqrMagnitude;
		if (sqrMagnitude > 40f)
		{
			WeaponScript component = iCollision.gameObject.GetComponent<WeaponScript>();
			if (component != null && Random.value < pukeChance)
			{
				MakeBossPuke();
			}
		}
	}

	protected void MakeBossPuke()
	{
		if (bossHead == null)
		{
			Debug.LogError("Boss head ref is null.");
			return;
		}
		Vector3 zero = Vector3.zero;
		zero.y -= 0.5f;
		zero.z -= 0.59f;
		GameObject gameObject = Object.Instantiate(pukePSPrefab, Vector3.zero, Quaternion.identity) as GameObject;
		gameObject.transform.parent = bossHead.transform;
		gameObject.transform.localPosition = zero;
		GHUtility.PlaySound(Sound.soundPuke);
	}
}
