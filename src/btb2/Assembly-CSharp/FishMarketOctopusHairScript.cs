using UnityEngine;

public class FishMarketOctopusHairScript : MonoBehaviour
{
	public float destroyTime = 10f;

	protected bool destroying;

	public GameObject octoFire;

	protected FishMarketStageScript stage;

	public Color cooked;

	protected virtual void Start()
	{
		stage = GameObject.Find("StageFishMarket").GetComponent<FishMarketStageScript>();
		if (stage.addFlames)
		{
			OnFire();
		}
	}

	protected virtual void Update()
	{
		if (destroyTime > 0f)
		{
			destroyTime -= Time.deltaTime;
		}
		if (destroyTime <= 0f && !destroying)
		{
			destroying = true;
			PlayScene.instance.GetBossHeadTransform().Find("hairGO").GetComponent<tk2dSprite>()
				.color = new Color(1f, 1f, 1f, 1f);
			base.transform.parent = null;
			base.gameObject.AddComponent<destroyThisTimed>().destroyTime = 5f;
			base.gameObject.AddComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
			base.rigidbody.AddForce(Random.Range(-200f, 200f), 200f, 0f, ForceMode.Acceleration);
		}
	}

	protected void OnFire()
	{
		base.gameObject.GetComponent<tk2dSprite>().color = cooked;
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(octoFire, componentsInChildren[i].position, Quaternion.identity);
			gameObject.transform.parent = componentsInChildren[i];
		}
	}
}
