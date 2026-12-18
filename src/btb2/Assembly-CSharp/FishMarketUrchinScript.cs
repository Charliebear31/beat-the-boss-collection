using UnityEngine;

public class FishMarketUrchinScript : MonoBehaviour
{
	protected bool attached;

	protected BossScript boss;

	protected float differenceX;

	protected float differenceY;

	protected float timeToThrowBack = 0.3f;

	protected float extraScale = 1f;

	protected virtual void Start()
	{
		boss = PlayScene.instance.GetBoss();
		base.transform.position = new Vector3(Random.Range(-1f, 1f), -1f, -0.54f);
		base.transform.localScale += Vector3.one * extraScale;
		differenceX = (boss.head.transform.position.x - base.transform.position.x) * Random.Range(0.8f, 1.2f) / timeToThrowBack;
		differenceY = (boss.head.transform.position.y - base.transform.position.y) * Random.Range(0.8f, 1.2f) / timeToThrowBack;
	}

	protected virtual void Update()
	{
		float deltaTime = Time.deltaTime;
		if (!attached && boss != null)
		{
			base.transform.Rotate(Vector3.forward * 360f * deltaTime);
			base.transform.position += new Vector3(differenceX * deltaTime, differenceY * deltaTime, 0f);
			base.transform.localScale -= new Vector3(extraScale / timeToThrowBack * deltaTime, extraScale / timeToThrowBack * deltaTime, 0f);
		}
	}

	protected virtual void OnTriggerEnter(Collider _collider)
	{
		if (boss != null && _collider.gameObject == boss.head.gameObject)
		{
			attached = true;
			base.transform.localScale = Vector3.one;
			base.transform.parent = boss.head.transform;
			base.gameObject.AddComponent<destroyThisTimed>().destroyTime = 8f;
		}
	}
}
