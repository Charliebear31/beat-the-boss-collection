using UnityEngine;

public class ArabianKnifeCollideScript : MonoBehaviour
{
	public GameObject explosionPS;

	private void Start()
	{
	}

	private void Update()
	{
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (!iCollider.gameObject.name.Contains("ArabianKnife"))
		{
			PlayScene.instance.InstantiateManagedGO(explosionPS, base.transform.position, Quaternion.identity);
			Object.Destroy(base.gameObject);
		}
	}
}
